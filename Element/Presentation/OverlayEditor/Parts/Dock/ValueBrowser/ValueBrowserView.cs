using System.Collections.Generic;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Dock.Line;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using UnityEngine;
using UnityEngine.UI;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>
/// The dock's values, under the line: only those that fit where values go
/// now. A sidebar on the left: the game's values and functions, each saying
/// how many of its own fit (one with none is dimmed), and while the game's
/// show, their categories, each a jump away and lit while it is at the top
/// of the list. The game's values are one-line rows, as many to a line as
/// fit: their type's mark, their name and what they read now. A function is
/// a card of its own input method, small, filled with the example it comes
/// in with. Where no value can go, the place is clear. Only the list
/// scrolls, a slim bar and a fading edge saying more lies beyond.
/// </summary>
internal sealed class ValueBrowserView : View<ValueBrowserViewModel>
{
  public const float SideWidth = 132,
    SideGap = 10,
    // With the hairline and the line over it, as tall as the input method beside it.
    // Under the line between the rows (one unit) and the dock's line.
    Height = InputDockView.Height - 1 - FormulaLineView.Height,
    ListHeight = Height,
    EntryHeight = 32,
    JumpHeight = 26,
    // Between one entry or category of the sidebar and the next.
    SideSpacing = 2,
    RowHeight = 32,
    RowGap = 5,
    RowMinWidth = 184,
    CardGap = 6,
    CardPadding = 7,
    CardScale = .36f,
    CardNameHeight = 22,
    SectionGap = 10,
    HeadingHeight = 20,
    HeadingGap = 4,
    GroupGap = 5,
    Radius = 8,
    // A value or a function that can't go where values go now: there, but dimmed and not pressable.
    Dimmed = .32f;

  // Room the list keeps on its right for its slim scroll bar.
  private const float BarRoom = 6;

  // The rail the categories hang on, under the values' entry's name; its lit part is the accent.
  private const float RailWidth = 2,
    RailIndent = 12;

  private static readonly UiColor Rail = UiPalette.Wash(UiPalette.EditorDim, .14f),
    RailOn = UiPalette.SoftAccent;

  private static readonly UiColor RowFill = FieldLook.Chip,
    EntryOn = UiPalette.Wash(UiPalette.EditorDim, .16f),
    Divider = UiPalette.Wash(UiPalette.EditorDim, .1f),
    Clear = FieldLook.Clear;

  private readonly float _rowWidth;
  private readonly UiColor _ink = Colors.Foreground;
  private readonly UiColor _muted = Colors.Muted;
  private readonly Dictionary<string, RectTransform> _sections = new();
  private ScrollRect _scroll;

  /// <param name="width">The dock's width: the sidebar, then the list in the rest.</param>
  public ValueBrowserView(ValueBrowserViewModel vm, float width)
    : base(vm)
  {
    float list = width - SideWidth - SideGap - BarRoom;
    int columns = Mathf.Clamp(Mathf.FloorToInt((list + RowGap) / (RowMinWidth + RowGap)), 2, 5);
    _rowWidth = Mathf.Floor((list - (columns - 1) * RowGap) / columns);
  }

  /// <summary>How wide a function's card is: its input method, small, and room around it.</summary>
  public static float CardWidth => Mathf.Round(KeypadView.Width * CardScale) + CardPadding * 2;

  public override View Body =>
    If(() => VM.Listing.Value, Listed, () => Spacer())
      .Frame(maxWidth: float.PositiveInfinity, height: Height, alignment: Alignment.TopLeading)
      // A few times a second while shown, the rows take what their values read now.
      .OnChange(() => VM.Live.Tick, _ => VM.Follow())
      // Only when where values go changes, the list keeps what fits there.
      .OnChange(() => VM.Place.Value, VM.Refit)
      // A category pressed in the sidebar: the list glides to it, easing in and out.
      .OnChange(() => VM.JumpAsked.Value, _ => GoTo(VM.JumpTo))
      .OnChange(() => VM.Glide.Progress, _ => Glide());

  // Each entry has a list of its own, starting at its top: the values' scroll stays the values'.
  private View Listed() =>
    HStack(
      spacing: SideGap,
      Sidebar(),
      Switch(
        () => VM.Tab.Value,
        tab => tab == ValueTab.Functions ? List(Cards(), "Functions list") : List(GameValues(), "Values").Configure<ScrollRect>(Follow)
      )
    );

  // A list that scrolls, a slim bar and a fading edge saying more lies beyond.
  private View List(View content, string name) =>
    Scroller(
        content
          .Padding(new Insets(0, 0, 8, BarRoom))
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
      )
      .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
      .Named(name)
      .Frame(maxWidth: float.PositiveInfinity, height: ListHeight);

  // ---- The sidebar ----

  // The values' entry, its categories under it while it is open, then the functions' entry. Opening, the
  // categories fade in from above and the functions' entry slides down to its place; closing, it slides back up.
  private View Sidebar()
  {
    // The categories take what room the two entries leave, scrolling when there are more (mods add theirs).
    float block = Mathf.Min(VM.GameSections.Count * JumpHeight, Height - 2 * EntryHeight - 2 * SideSpacing);
    View[] jumps = new View[VM.GameSections.Count];
    for (int i = 0; i < jumps.Length; i++)
      jumps[i] = JumpEntry(VM.GameSections[i]);
    return VStack(
        spacing: SideSpacing,
        HAlignment.Leading,
        Entry(VM.Tabs[(int)ValueTab.Game]),
        If(
          () => VM.Tab.Value == ValueTab.Game,
          () =>
            ScrollView(VStack(spacing: 0, HAlignment.Leading, jumps))
              .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
              .Named("Jumps")
              .Frame(width: SideWidth, height: block)
              .Transition(Transition.Opacity.CombinedWith(Transition.Offset(y: -8)), ElementUI.Motion.EaseOut(.22f))
        ),
        Entry(VM.Tabs[(int)ValueTab.Functions])
          .Offset(y: () => -VM.FoldSign * (block + SideSpacing) * (1 - VM.Fold.Progress))
      )
      .Frame(width: SideWidth, height: Height, alignment: Alignment.TopLeading);
  }

  // An entry: its name and, quieter, how many of its values fit where values go now.
  private View Entry(ValueTabViewModel tab) =>
    Button(
        HStack(
            spacing: 4,
            UI.Text(tab.Label)
              .Font(Font.Caption.Sized(15).Bolded())
              .Foreground(() => tab.On.Value ? _ink : _muted)
              .LineLimit(1)
              .LayoutPriority(1)
              .Named("Tab name"),
            Spacer(),
            UI.Text(() => tab.CountText.Value).Font(Font.Caption.Sized(13)).Foreground(_muted).LineLimit(1)
          )
          .Padding(new Insets(0, 10, 0, 10))
          .Frame(width: SideWidth, height: EntryHeight),
        () => tab.Choose,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => tab.On.Value ? EntryOn : Clear, Radius))
      .Named(tab.Name);

  // A category of the values, as a line of the list's contents: on a thin rail that hangs from the values'
  // entry, the part of the list on screen lit on the rail in the accent. Pressed, the list glides to it.
  private View JumpEntry(ValueFolderViewModel folder) =>
    Button(
        HStack(
            spacing: 0,
            Spacer()
              .Frame(width: RailWidth, height: JumpHeight)
              .Background(() => VM.At.Value == folder.Key ? RailOn : Rail),
            UI.Text(folder.Name)
              .Font(Font.Caption.Sized(13))
              .Foreground(() => VM.At.Value == folder.Key ? _ink : _muted)
              .LineLimit(1)
              .Padding(new Insets(0, 10, 0, 6))
              .Frame(maxWidth: float.PositiveInfinity, height: JumpHeight, alignment: Alignment.Leading)
          )
          .Padding(new Insets(0, RailIndent, 0, 0))
          .Frame(width: SideWidth, height: JumpHeight, alignment: Alignment.Leading),
        () => folder.Jump,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Clear, 0, hovered: Clear, pressed: Clear))
      .Named("Jump " + folder.Key);

  // ---- The game's values ----

  // Every section is made once and always shown: what can't go here is dimmed in it.
  private View GameValues()
  {
    View[] sections = new View[VM.GameSections.Count];
    for (int i = 0; i < sections.Length; i++)
      sections[i] = Section(VM.GameSections[i]);
    return VStack(spacing: SectionGap, HAlignment.Leading, sections);
  }

  // A heading over its rows. The heading's place is kept, so the sidebar can go to it and light it.
  private View Section(ValueFolderViewModel folder) =>
    VStack(
        spacing: HeadingGap,
        HAlignment.Leading,
        Heading(folder.Name)
          .Named("Section " + folder.Key)
          .Configure<RectTransform>(rect => _sections[folder.Key] = rect),
        Rows(folder.Groups)
      )
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);

  private View Rows(IReadOnlyList<ValueChipRow> groups)
  {
    if (groups.Count == 1 && groups[0].Heading == null)
      return Flowed(groups[0].Chips);
    View[] rows = new View[groups.Count];
    for (int i = 0; i < rows.Length; i++)
    {
      ValueChipRow group = groups[i];
      rows[i] = VStack(spacing: 3, HAlignment.Leading, Heading(group.Heading ?? ""), Flowed(group.Chips));
    }
    return VStack(spacing: GroupGap, HAlignment.Leading, rows);
  }

  private static View Heading(string words) =>
    UI.Text(words)
      .Font(Font.Caption.Sized(13))
      .Foreground(Colors.Muted)
      .LineLimit(1)
      .Padding(new Insets(0, 2, 0, 0))
      .Frame(height: HeadingHeight, alignment: Alignment.BottomLeading);

  private View Flowed(IReadOnlyList<ValueChipViewModel> chips)
  {
    View[] views = new View[chips.Count];
    for (int i = 0; i < views.Length; i++)
    {
      views[i] = Row(chips[i]);
    }
    return Flow(RowGap, views).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);
  }

  // A value on one line: its mark and name, what it reads now at the end (its example while the game reads nothing).
  private View Row(ValueChipViewModel chip)
  {
    string example = chip.Value.Sample ?? "";
    return Button(
        HStack(
            spacing: 5,
            Lead(chip.Value, 15),
            // The name keeps its room first; a reading too long for the rest ends in an ellipsis.
            UI.Text(chip.Label)
              .Font(Font.Caption.Sized(14))
              .Foreground(_muted)
              .LineLimit(1)
              .LayoutPriority(1)
              .Named("Value name"),
            Spacer(),
            If(
              () => chip.HasLive.Value,
              () =>
                UI.Text(() => chip.Live.Value)
                  .Font(Font.Caption.Sized(14).Bolded())
                  .Foreground(_ink)
                  .LineLimit(1)
                  .Named("Value now"),
              () =>
                UI.Text(example)
                  .Font(Font.Caption.Sized(14).Bolded())
                  .Foreground(_muted)
                  .LineLimit(1)
                  .Named("Value example")
            )
          )
          .Padding(new Insets(0, 8, 0, 10))
          .Frame(width: _rowWidth, height: RowHeight),
        () => chip.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(RowFill, Radius))
      // One that can't go where values go now stays in its place, dimmed and not pressable.
      .Disabled(() => !chip.Fits.Value)
      .Opacity(() => chip.Fits.Value ? 1f : Dimmed)
      .Named(chip.Name);
  }

  // ---- Functions ----

  private View Cards()
  {
    View[] views = new View[VM.Cards.Count];
    for (int i = 0; i < views.Length; i++)
    {
      views[i] = Card(VM.Cards[i]);
    }
    return Flow(CardGap, views).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);
  }

  // A function: its own input method, small and filled with its example, over its mark and name. A press puts it in.
  private View Card(FunctionCardViewModel card)
  {
    float width = Mathf.Round(KeypadView.Width * CardScale),
      height = Mathf.Round(KeypadView.MethodHeight * CardScale);
    ValueChipViewModel chip = card.Chip;
    return Button(
        VStack(
            spacing: 4,
            HAlignment.Leading,
            // Laid out as large as in its own place, sticking out of the card's frame around its middle, then drawn small.
            (card.PicksStorage ? StorageParts.List(card.Storages, null, KeypadView.MethodHeight) : new FunctionFormView(card.Form))
              .FixedSize()
              .AllowsHitTesting(false)
              .ScaleEffect(CardScale, Alignment.Center)
              .Frame(width: width, height: height),
            HStack(
                spacing: 5,
                Lead(chip.Value, 15),
                UI.Text(chip.Label).Font(Font.Caption.Sized(13)).Foreground(_ink).LineLimit(1).Named("Value name")
              )
              .Frame(width: width, height: CardNameHeight, alignment: Alignment.Leading)
          )
          .Padding(CardPadding),
        () => chip.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(RowFill, Radius + 4))
      .Disabled(() => !chip.Fits.Value)
      .Opacity(() => chip.Fits.Value ? 1f : Dimmed)
      .Named(chip.Name);
  }

  // ---- Marks ----

  // What leads a value's name: a color's swatch, else its type's mark. A function wears f before the mark of what
  // it gives; one that gives the place's type, the place's.
  private View Lead(OverlayValueDefinition value, float size)
  {
    if (value.IsColor)
      return ColorDot(value, size);
    OverlayValueType type = OverlayVariableTypes.TypeOf(value);
    View mark =
      value.IsFunction
        ? type == OverlayValueType.Any
          ? Switch(() => VM.Type.Value, place => TypeMarks.FunctionMark(place, size))
          : TypeMarks.FunctionMark(type, size)
      : type == OverlayValueType.Any ? TypeMarks.Mark(() => VM.Type.Value, size)
      : TypeMarks.Mark(type, size);
    return mark.AllowsHitTesting(false);
  }

  // The highlight color, ringed.
  private static View ColorDot(OverlayValueDefinition value, float size)
  {
    UiColor fill = value.Id == OverlayValueId.HighlightColor ? (UiColor)UiTheme.Accent : Colors.Foreground;
    float dot = Mathf.Round(size * .62f);
    return Circle()
      .Fill(fill)
      .Frame(width: dot, height: dot)
      .Background(Circle().Fill(Colors.Muted).Frame(width: dot + 3, height: dot + 3))
      .Frame(width: size, height: size)
      .AllowsHitTesting(false);
  }

  // ---- Scrolling ----

  private View Scroller(View content) =>
    ScrollView(content)
      .Configure<ScrollRect>(scroll =>
      {
        scroll.scrollSensitivity = 34;
        scroll.inertia = !EnvironmentValue(EditorEnvironment.ReduceMotion);
      });

  // The list scrolled: the section at its top is lit in the sidebar. Only on scrolling, never each frame.
  private void Follow(ScrollRect scroll)
  {
    if (_scroll == scroll)
      return;
    _scroll = scroll;
    scroll.onValueChanged.AddListener(_ => Spy());
    // Shown again, the values' list opens on the section lit: one where something can go.
    VM.Reveal();
  }

  private void Spy()
  {
    // While it glides to a section, that section is already lit.
    if (_scroll == null || VM.Tab.Value != ValueTab.Game || !float.IsNegativeInfinity(_glideStart))
      return;
    float offset = Offset();
    string at = "";
    foreach (ValueFolderViewModel folder in VM.GameSections)
    {
      // A section with nothing that can go here isn't listed: it is never the one at the top.
      if (!folder.Shown.Value || !_sections.TryGetValue(folder.Key, out RectTransform rect) || rect == null)
        continue;
      if (at.Length == 0 || Top(rect) <= offset + HeadingHeight)
        at = folder.Key;
      else
        break;
    }
    if (at.Length > 0)
      VM.Seen(at);
  }

  // Where the list glides from and to, in its normalized place, and when it set off.
  private float _glideFrom = 1,
    _glideTo = 1,
    _glideStart = float.NegativeInfinity;
  private string _glideKey = "";

  // The list sets off to <paramref name="key"/>'s section: its heading at the top, as far as the list scrolls.
  private void GoTo(string key)
  {
    if (_scroll == null || !_sections.ContainsKey(key))
      return;
    _scroll.StopMovement();
    _glideFrom = _scroll.verticalNormalizedPosition;
    _glideKey = key;
    _glideStart = Time.unscaledTime;
    if (!VM.Glide.Running)
      Place(1);
  }

  // Each frame of the glide: eased in and out, it lands on the section's heading.
  private void Glide()
  {
    if (_scroll == null || float.IsNegativeInfinity(_glideStart))
      return;
    float t = VM.Glide.Running ? Mathf.Clamp01((Time.unscaledTime - _glideStart) / ValueBrowserViewModel.GlideSeconds) : 1;
    Place(t);
  }

  private void Place(float t)
  {
    // Where the section stands is read each frame: a list just shown is laid out a frame later.
    float range = Range();
    if (range > 0 && _sections.TryGetValue(_glideKey, out RectTransform rect) && rect != null)
      _glideTo = 1 - Mathf.Clamp01(Top(rect) / range);
    float eased = t < .5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
    _scroll.verticalNormalizedPosition = Mathf.LerpUnclamped(_glideFrom, _glideTo, eased);
    if (t >= 1)
      _glideStart = float.NegativeInfinity;
  }

  // How far the list scrolls in all.
  private float Range()
  {
    RectTransform view = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
    return _scroll.content.rect.height - view.rect.height;
  }

  // How far the list is scrolled down now.
  private float Offset() => Mathf.Max(0, (1 - _scroll.verticalNormalizedPosition) * Range());

  // How far below the top of the list's content <paramref name="rect"/>'s top stands.
  private float Top(RectTransform rect)
  {
    RectTransform content = _scroll.content;
    Vector3 top = content.InverseTransformPoint(rect.TransformPoint(new Vector3(0, rect.rect.yMax, 0)));
    return content.rect.yMax - top.y;
  }
}
