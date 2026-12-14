using System;
using System.Collections.Generic;
using System.Text;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Formula;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>
/// The dock's values, under a sidebar by where they come from: the game's (a
/// section per built-in category, then one per mod, each a jump away in the
/// sidebar) and functions, each a card of its own input method filled with
/// the example it comes in with. Fixed values aren't listed: the input method
/// of the place's type writes them. Values that can't go where the dock puts
/// values now are dimmed and can't be pressed; each entry says how many of
/// its own fit; where nothing can go at all, the list is clear. The game's values show what they read
/// now, a few times a second. A value clicked goes up as the dock's
/// <see cref="IInputDockActions"/>. <see cref="ValueBrowserView"/> draws it.
/// </summary>
internal sealed class ValueBrowserViewModel : ViewModel
{
  private const float FollowSeconds = .25f;

  private readonly OverlayValues _values;
  private readonly FormulaEditing _editing;
  private readonly bool _caret;
  private readonly IOverlayNumberSource _samples;
  private readonly List<ValueFolderViewModel> _folders = new();
  private readonly List<ValueFolderViewModel> _game = new();
  private readonly List<ValueChipViewModel> _functions = new();
  private readonly List<FunctionCardViewModel> _cards = new();
  private readonly List<ValueChipViewModel> _listed = new();
  private readonly ValueTabViewModel[] _tabs;
  private readonly StringBuilder _scratch = new(64);
  private long _seen;

  // The tab the player last pressed; until then, the first with anything that fits.
  private ValueTab? _chosen;
  private readonly bool _reduceMotion;

  /// <param name="values">What the overlay shows now; null shows names only.</param>
  /// <param name="actions">Where a clicked value goes.</param>
  /// <param name="editing">What the dock has open: where values go.</param>
  /// <param name="caret">With nothing open, values go in at a text's caret.</param>
  /// <param name="reduceMotion">The sidebar's categories open and the list glides at once.</param>
  public ValueBrowserViewModel(
    OverlayValues values,
    IInputDockActions actions,
    FormulaEditing editing,
    bool caret,
    bool reduceMotion = false
  )
  {
    _reduceMotion = reduceMotion;
    _values = values;
    _editing = editing;
    _caret = caret;
    _samples = values?.WithSamples;
    // The built-in categories in order, then each mod that adds values.
    foreach (OverlayValueFolder folder in OverlayValueCatalog.Folders())
      if (!folder.IsMod)
        Add(Own(new ValueFolderViewModel(folder, actions.Pick, Jump)));
    foreach (OverlayValueFolder folder in OverlayValueCatalog.Folders())
      if (folder.IsMod)
        Add(Own(new ValueFolderViewModel(folder, actions.Pick, Jump)));
    _tabs = new[]
    {
      Own(new ValueTabViewModel(ValueTab.Game, L("값", "Values"), Choose)),
      Own(new ValueTabViewModel(ValueTab.Functions, L("함수", "Functions"), Choose)),
    };
    // What the dock has open tells the place when it changes.
    Place = Computed(() => ValuePlace.Of(_editing, _caret, Closed.Value));
    Refit(ValuePlace.Of(editing, caret, false));
  }

  private void Add(ValueFolderViewModel folder)
  {
    _folders.Add(folder);
    if (folder.IsFixed)
      return;
    if (folder.Tab == ValueTab.Game)
    {
      _game.Add(folder);
      return;
    }
    _functions.AddRange(folder.Chips);
    foreach (ValueChipViewModel chip in folder.Chips)
      _cards.Add(Own(new FunctionCardViewModel(chip, _samples, () => StorageGroup.Others(_editing?.ElementId, _values), _reduceMotion)));
  }

  /// <summary>A field picked from a list of its own (a font) is open: no values are listed for it.</summary>
  public readonly State<bool> Closed = new(false);

  /// <summary>Where the dock puts values now; it changes only as what the dock has open, or picked, changes.</summary>
  public readonly Computed<ValuePlace> Place;

  /// <summary>The place takes values from the list; while it doesn't, the list is clear.</summary>
  public readonly State<bool> Listing = new(false);

  /// <summary>What goes where the dock puts values: what a function's answers and a condition give there.</summary>
  public readonly State<OverlayValueType> Type = new(OverlayValueType.Any);

  /// <summary>The sidebar entry shown.</summary>
  public readonly State<ValueTab> Tab = new(ValueTab.Game);

  /// <summary>The sidebar's entries, in order: the game's values, functions.</summary>
  public IReadOnlyList<ValueTabViewModel> Tabs => _tabs;

  /// <summary>The game's values: a section per built-in category, then one per mod.</summary>
  public IReadOnlyList<ValueFolderViewModel> GameSections => _game;

  /// <summary>The functions, in the order the functions have.</summary>
  public IReadOnlyList<ValueChipViewModel> Functions => _functions;

  /// <summary>The functions as cards of their input methods, in the same order.</summary>
  public IReadOnlyList<FunctionCardViewModel> Cards => _cards;

  /// <summary>The section of the game's values at the top of the list now: its sidebar entry is lit.</summary>
  public readonly State<string> At = new("");

  /// <summary>Goes up each time a section's sidebar entry is pressed: the list goes to <see cref="JumpTo"/>.</summary>
  public readonly State<int> JumpAsked = new(0);

  /// <summary>The section the list goes to when <see cref="JumpAsked"/> goes up.</summary>
  public string JumpTo { get; private set; } = "";

  /// <summary>The list gliding to <see cref="JumpTo"/>: easing in and out, it is at rest at once with reduced motion.</summary>
  public readonly EditorArrival Glide = new();

  /// <summary>How long the list glides to a section.</summary>
  public const float GlideSeconds = .36f;

  /// <summary>The categories under the values' entry open or close: what follows them slides along.</summary>
  public readonly EditorArrival Fold = new();

  private float _foldSign = 1;

  /// <summary>Which way the categories went last: 1 opening, −1 closing. Read with <see cref="Fold"/>'s progress.</summary>
  public float FoldSign
  {
    [Pure]
    get => _foldSign;
  }


  /// <summary>Every section of every tab, in order.</summary>
  public IReadOnlyList<ValueFolderViewModel> Sections => _folders;

  /// <summary>Ticks a few times a second while the chips are shown: when they look at what their values read.</summary>
  public readonly Timeline Live = Timeline.Periodic(FollowSeconds);

  /// <summary>A sidebar entry pressed: its values show, and it opens again while it has any that fit.</summary>
  public void Choose(ValueTab tab)
  {
    _chosen = tab;
    ShowTab();
  }

  /// <summary>A section's sidebar entry pressed: the list goes to that section, lit at once.</summary>
  public void Jump(ValueFolderViewModel folder)
  {
    JumpTo = folder.Key;
    At.Value = folder.Key;
    Glide.Play(GlideSeconds, _reduceMotion);
    JumpAsked.Value++;
  }

  /// <summary>
  /// The values' list glides to the section lit: as it is shown again, and
  /// when what can go where values go is no longer in the section it shows.
  /// </summary>
  public void Reveal()
  {
    if (At.Value.Length == 0)
      return;
    JumpTo = At.Value;
    Glide.Play(GlideSeconds, _reduceMotion);
    JumpAsked.Value++;
  }

  /// <summary>The list was scrolled: <paramref name="key"/>'s section is at its top now.</summary>
  public void Seen(string key)
  {
    if (At.Value != key)
      At.Value = key;
  }

  /// <summary>
  /// The listed chips take what their values read now. With nothing new it
  /// compares one number and makes nothing.
  /// </summary>
  public void Follow()
  {
    if (_values == null || _values.Stamp == _seen)
      return;
    OverlayValueMask changed = _values.ChangedSince(_seen);
    _seen = _values.Stamp;
    for (int i = 0; i < _listed.Count; i++)
      if (_listed[i].Shows(changed))
        _listed[i].Follow(_values, _scratch);
  }

  /// <summary>
  /// Where the dock puts values is now <paramref name="place"/>: only the
  /// values that fit there stay listed, and each tab counts its own. Runs
  /// when the place changes, never each frame; chips whose fit didn't change
  /// are left as they are.
  /// </summary>
  public void Refit(ValuePlace place)
  {
    foreach (ValueFolderViewModel folder in _folders)
      folder.Fit(place);
    Listing.Value = place.Lists;
    Type.Value = place.Type;
    int game = 0;
    string first = "";
    foreach (ValueFolderViewModel folder in _game)
    {
      int fits = Fitting(folder.Chips);
      game += fits;
      if (fits > 0 && first.Length == 0)
        first = folder.Key;
    }
    _tabs[(int)ValueTab.Game].SetCount(game);
    _tabs[(int)ValueTab.Functions].SetCount(Fitting(_functions));
    ShowTab();
    // The section lit stays while something in it can go here; otherwise the list goes to the first that has.
    ValueFolderViewModel lit = null;
    foreach (ValueFolderViewModel folder in _game)
      if (folder.Key == At.Value)
        lit = folder;
    if ((lit == null || Fitting(lit.Chips) == 0) && first.Length > 0 && first != At.Value)
    {
      At.Value = first;
      Reveal();
    }
    // Every card shows the example it comes in with here; one that can't go here is dimmed, not hidden.
    foreach (FunctionCardViewModel card in _cards)
      card.Refit(place.Type);
    // Every value shows what it reads now, whether it can go here or not.
    _listed.Clear();
    foreach (ValueFolderViewModel folder in _game)
      _listed.AddRange(folder.Chips);
    foreach (ValueChipViewModel chip in _listed)
      chip.Follow(_values, _scratch);
    _seen = _values?.Stamp ?? 0;
  }

  // The entry last pressed while it has anything that fits, else the first that has.
  private void ShowTab()
  {
    ValueTab shown = ValueTab.Game;
    if (_chosen is ValueTab chosen && _tabs[(int)chosen].Count.Value > 0)
      shown = chosen;
    else
      foreach (ValueTabViewModel tab in _tabs)
        if (tab.Count.Value > 0)
        {
          shown = tab.Tab;
          break;
        }
    if (Tab.Value != shown)
    {
      // The values' categories open under its entry, or close, and the functions' entry slides along.
      _foldSign = shown == ValueTab.Game ? 1 : -1;
      Fold.Play(.26f, _reduceMotion);
    }
    Tab.Value = shown;
    foreach (ValueTabViewModel tab in _tabs)
      tab.On.Value = tab.Tab == shown;
  }

  private static int Fitting(IReadOnlyList<ValueChipViewModel> chips)
  {
    int count = 0;
    foreach (ValueChipViewModel chip in chips)
      if (chip.Fits.Value)
        count++;
    return count;
  }

  protected override void OnDisposed()
  {
    Live.Dispose();
    Glide.Dispose();
    Fold.Dispose();
  }
}
