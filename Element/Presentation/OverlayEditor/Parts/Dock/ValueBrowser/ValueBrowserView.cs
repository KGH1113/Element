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
  public const float SideWidth = 126,
    SideGap = 10,
    // With the hairline and the line over it, as tall as the input method beside it.
    // Under the line between the rows (one unit) and the dock's line.
    Height = InputDockView.Height - 1 - FormulaLineView.Height,
    ListHeight = Height,
    EntryHeight = 28,
    JumpHeight = 24,
    RowHeight = 28,
    RowGap = 4,
    RowMinWidth = 160,
    CardGap = 6,
    CardPadding = 7,
    CardScale = .34f,
    CardNameHeight = 20,
    SectionGap = 8,
    HeadingHeight = 16,
    HeadingGap = 4,
    GroupGap = 5,
    Radius = 8;

  // Room the list keeps on its right for its slim scroll bar.
  private const float BarRoom = 6;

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
      // A category pressed in the sidebar: the list goes to it.
      .OnChange(() => VM.JumpAsked.Value, _ => GoTo(VM.JumpTo));

  private View Listed() =>
    HStack(
      spacing: SideGap,
      Sidebar(),
      Scroller(
          Switch(() => VM.Tab.Value, tab => tab == ValueTab.Functions ? Cards() : GameValues())
            .Padding(new Insets(0, 0, 8, BarRoom))
            .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
        )
        // A slim bar and a fading edge say more values lie beyond what shows.
        .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
        .Configure<ScrollRect>(Follow)
        .Named("Values")
        .Frame(maxWidth: float.PositiveInfinity, height: ListHeight)
    );

  // ---- The sidebar ----

  // The two entries on top; under them, while the game's values show, their categories.
  private View Sidebar()
  {
    List<View> parts = new();
    foreach (ValueTabViewModel tab in VM.Tabs)
      parts.Add(Entry(tab));
    parts.Add(
      If(
        () => VM.Tab.Value == ValueTab.Game,
        () =>
          Spacer()
            .Frame(maxWidth: float.PositiveInfinity, height: 1)
            .Background(Divider)
            .Padding(new Insets(5, 4, 5, 4))
      )
    );
    for (int i = 0; i < VM.GameSections.Count; i++)
    {
      ValueFolderViewModel folder = VM.GameSections[i];
      parts.Add(If(() => VM.Tab.Value == ValueTab.Game && folder.Shown.Value, () => JumpEntry(folder)));
    }
    return VStack(spacing: 2, HAlignment.Leading, parts.ToArray())
      .Frame(width: SideWidth, height: Height, alignment: Alignment.TopLeading);
  }

  // An entry: its name and, quieter, how many of its values fit. One with none is dimmed and can't be pressed.
  private View Entry(ValueTabViewModel tab) =>
    Button(
        HStack(
            spacing: 4,
            UI.Text(tab.Label)
              .Font(Font.Caption.Sized(13))
              .Foreground(() => tab.On.Value ? _ink : _muted)
              .LineLimit(1)
              .LayoutPriority(1)
              .Named("Tab name"),
            Spacer(),
            UI.Text(() => tab.CountText.Value).Font(Font.Caption.Sized(11)).Foreground(_muted).LineLimit(1)
          )
          .Padding(new Insets(0, 9, 0, 8))
          .Frame(width: SideWidth, height: EntryHeight),
        () => tab.Choose,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => tab.On.Value ? EntryOn : Clear, Radius))
      .Disabled(() => tab.Count.Value == 0)
      .Opacity(() => tab.Count.Value == 0 ? .35f : 1f)
      .Named(tab.Name);

  // A category of the game's values: pressed, the list goes to it; lit while it is at the top of the list.
  private View JumpEntry(ValueFolderViewModel folder) =>
    Button(
        UI.Text(folder.Name)
          .Font(Font.Caption.Sized(12))
          .Foreground(() => VM.At.Value == folder.Key ? _ink : _muted)
          .LineLimit(1)
          .Padding(new Insets(0, 12, 0, 6))
          .Frame(width: SideWidth, height: JumpHeight, alignment: Alignment.Leading),
        () => folder.Jump,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Clear, Radius - 2))
      .Named("Jump " + folder.Key);

  // ---- The game's values ----

  // Every section is made once; one with no value that fits is left out.
  private View GameValues()
  {
    View[] sections = new View[VM.GameSections.Count];
    for (int i = 0; i < sections.Length; i++)
    {
      ValueFolderViewModel folder = VM.GameSections[i];
      sections[i] = If(() => folder.Shown.Value, () => Section(folder));
    }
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
      // A group none of whose values fit is left out, heading and all.
      rows[i] = If(
        () => group.Shown.Value,
        () => VStack(spacing: 3, HAlignment.Leading, Heading(group.Heading ?? ""), Flowed(group.Chips))
      );
    }
    return VStack(spacing: GroupGap, HAlignment.Leading, rows);
  }

  private static View Heading(string words) =>
    UI.Text(words)
      .Font(Font.Caption.Sized(11))
      .Foreground(Colors.Muted)
      .LineLimit(1)
      .Padding(new Insets(0, 2, 0, 0))
      .Frame(height: HeadingHeight, alignment: Alignment.BottomLeading);

  private View Flowed(IReadOnlyList<ValueChipViewModel> chips)
  {
    View[] views = new View[chips.Count];
    for (int i = 0; i < views.Length; i++)
    {
      ValueChipViewModel chip = chips[i];
      // A value that can't go where values go now is not listed at all.
      views[i] = If(() => chip.Fits.Value, () => Row(chip));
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
            Lead(chip.Value, 13),
            // The name keeps its room first; a reading too long for the rest ends in an ellipsis.
            UI.Text(chip.Label).Font(Font.Caption.Sized(11)).Foreground(_muted).LineLimit(1).LayoutPriority(1).Named("Value name"),
            Spacer(),
            If(
              () => chip.HasLive.Value,
              () =>
                UI.Text(() => chip.Live.Value)
                  .Font(Font.Caption.Sized(12).Bolded())
                  .Foreground(_ink)
                  .LineLimit(1)
                  .Named("Value now"),
              () =>
                UI.Text(example)
                  .Font(Font.Caption.Sized(12).Bolded())
                  .Foreground(_muted)
                  .LineLimit(1)
                  .Named("Value example")
            )
          )
          .Padding(new Insets(0, 6, 0, 8))
          .Frame(width: _rowWidth, height: RowHeight),
        () => chip.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(RowFill, Radius))
      .Named(chip.Name);
  }

  // ---- Functions ----

  private View Cards()
  {
    View[] views = new View[VM.Cards.Count];
    for (int i = 0; i < views.Length; i++)
    {
      FunctionCardViewModel card = VM.Cards[i];
      views[i] = If(() => card.Chip.Fits.Value, () => Card(card));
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
            new FunctionFormView(card.Form)
              .FixedSize()
              .AllowsHitTesting(false)
              .ScaleEffect(CardScale, Alignment.Center)
              .Frame(width: width, height: height),
            HStack(
                spacing: 5,
                Lead(chip.Value, 14),
                UI.Text(chip.Label).Font(Font.Caption.Sized(12)).Foreground(_ink).LineLimit(1).Named("Value name")
              )
              .Frame(width: width, height: CardNameHeight, alignment: Alignment.Leading)
          )
          .Padding(CardPadding),
        () => chip.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(RowFill, Radius + 4))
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
  }

  private void Spy()
  {
    if (_scroll == null || VM.Tab.Value != ValueTab.Game)
      return;
    float offset = Offset();
    string at = "";
    foreach (ValueFolderViewModel folder in VM.GameSections)
    {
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

  // The list goes to <paramref name="key"/>'s section: its heading at the top, as far as the list scrolls.
  private void GoTo(string key)
  {
    if (_scroll == null || !_sections.TryGetValue(key, out RectTransform rect) || rect == null)
      return;
    float range = Range();
    if (range <= 0)
      return;
    _scroll.StopMovement();
    _scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(Top(rect) / range);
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
