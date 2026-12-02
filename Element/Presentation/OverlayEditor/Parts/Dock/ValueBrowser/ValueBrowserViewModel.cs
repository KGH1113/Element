using System;
using System.Collections.Generic;
using System.Text;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Formula;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>
/// The dock's values, under three tabs by where they come from: the game's
/// (a section per built-in category, then one per mod), fixed values written
/// or picked in place, and functions. Only values that fit where the dock
/// puts values now are listed, and each tab says how many of its own fit;
/// where none can go, the list is clear. The game's values show what they
/// read now, a few times a second. A value clicked goes up as the dock's
/// <see cref="IInputDockActions"/>; the pointer resting on a function goes
/// up too, so the dock can show its input method.
/// <see cref="ValueBrowserView"/> draws it.
/// </summary>
internal sealed class ValueBrowserViewModel : ViewModel
{
  private const float FollowSeconds = .25f;

  private readonly OverlayValues _values;
  private readonly FormulaEditing _editing;
  private readonly bool _caret;
  private readonly Action<OverlayValueDefinition> _hover;
  private readonly List<ValueFolderViewModel> _folders = new();
  private readonly List<ValueFolderViewModel> _game = new();
  private readonly List<ValueChipViewModel> _fixed = new();
  private readonly List<ValueChipViewModel> _functions = new();
  private readonly List<ValueChipViewModel> _listed = new();
  private readonly ValueTabViewModel[] _tabs;
  private readonly StringBuilder _scratch = new(64);
  private long _seen;

  // The tab the player last pressed; until then, the first with anything that fits.
  private ValueTab? _chosen;

  /// <param name="values">What the overlay shows now; null shows names only.</param>
  /// <param name="actions">Where a clicked value goes.</param>
  /// <param name="editing">What the dock has open: where values go.</param>
  /// <param name="caret">With nothing open, values go in at a text's caret.</param>
  /// <param name="hover">The pointer came onto a value, or left it (null).</param>
  public ValueBrowserViewModel(
    OverlayValues values,
    IInputDockActions actions,
    FormulaEditing editing,
    bool caret,
    Action<OverlayValueDefinition> hover = null
  )
  {
    _values = values;
    _editing = editing;
    _caret = caret;
    _hover = hover;
    // The built-in categories in order, then each mod that adds values.
    foreach (OverlayValueFolder folder in OverlayValueCatalog.Folders())
      if (!folder.IsMod)
        Add(Own(new ValueFolderViewModel(folder, actions.Pick)));
    foreach (OverlayValueFolder folder in OverlayValueCatalog.Folders())
      if (folder.IsMod)
        Add(Own(new ValueFolderViewModel(folder, actions.Pick)));
    _tabs = new[]
    {
      Own(new ValueTabViewModel(ValueTab.Game, L("게임 값", "Game values"), Choose)),
      Own(new ValueTabViewModel(ValueTab.Fixed, L("고정 값", "Fixed values"), Choose)),
      Own(new ValueTabViewModel(ValueTab.Functions, L("함수", "Functions"), Choose)),
    };
    // What the dock has open tells the place when it changes.
    Place = Computed(() => ValuePlace.Of(_editing, _caret, Closed.Value));
    Refit(ValuePlace.Of(editing, caret, false));
  }

  private void Add(ValueFolderViewModel folder)
  {
    _folders.Add(folder);
    switch (folder.Tab)
    {
      case ValueTab.Fixed:
        _fixed.AddRange(folder.Chips);
        break;
      case ValueTab.Functions:
        _functions.AddRange(folder.Chips);
        break;
      default:
        _game.Add(folder);
        break;
    }
  }

  /// <summary>A field picked from a list of its own (a font) is open: no values are listed for it.</summary>
  public readonly State<bool> Closed = new(false);

  /// <summary>Where the dock puts values now; it changes only as what the dock has open, or picked, changes.</summary>
  public readonly Computed<ValuePlace> Place;

  /// <summary>The place takes values from the list; while it doesn't, the list is clear.</summary>
  public readonly State<bool> Listing = new(false);

  /// <summary>What goes where the dock puts values: what a function's answers and a condition give there.</summary>
  public readonly State<OverlayValueType> Type = new(OverlayValueType.Any);

  /// <summary>The tab shown.</summary>
  public readonly State<ValueTab> Tab = new(ValueTab.Game);

  /// <summary>The three tabs, in order: the game's values, fixed values, functions.</summary>
  public IReadOnlyList<ValueTabViewModel> Tabs => _tabs;

  /// <summary>The game's values: a section per built-in category, then one per mod.</summary>
  public IReadOnlyList<ValueFolderViewModel> GameSections => _game;

  /// <summary>The fixed values, in order: number, words, true, false, a color by hand…</summary>
  public IReadOnlyList<ValueChipViewModel> Fixed => _fixed;

  /// <summary>The functions, in the order the functions have.</summary>
  public IReadOnlyList<ValueChipViewModel> Functions => _functions;

  /// <summary>Every section of every tab, in order.</summary>
  public IReadOnlyList<ValueFolderViewModel> Sections => _folders;

  /// <summary>Ticks a few times a second while the chips are shown: when they look at what their values read.</summary>
  public readonly Timeline Live = Timeline.Periodic(FollowSeconds);

  /// <summary>A tab pressed: its values show, and it opens again while it has any that fit.</summary>
  public void Choose(ValueTab tab)
  {
    _chosen = tab;
    ShowTab();
  }

  /// <summary>The pointer came onto <paramref name="value"/>'s row (<paramref name="on"/>) or left it.</summary>
  public void Hover(OverlayValueDefinition value, bool on) => _hover?.Invoke(on ? value : null);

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
    foreach (ValueFolderViewModel folder in _game)
      game += Fitting(folder.Chips);
    _tabs[(int)ValueTab.Game].SetCount(game);
    _tabs[(int)ValueTab.Fixed].SetCount(Fitting(_fixed));
    _tabs[(int)ValueTab.Functions].SetCount(Fitting(_functions));
    ShowTab();
    // A function previewed may have gone from the list.
    _hover?.Invoke(null);
    // The game's chips now listed show their values at once.
    _listed.Clear();
    foreach (ValueFolderViewModel folder in _game)
    foreach (ValueChipViewModel chip in folder.Chips)
      if (chip.Fits.Value)
        _listed.Add(chip);
    foreach (ValueChipViewModel chip in _listed)
      chip.Follow(_values, _scratch);
    _seen = _values?.Stamp ?? 0;
  }

  // The tab last pressed while it has anything that fits, else the first that has.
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

  protected override void OnDisposed() => Live.Dispose();
}
