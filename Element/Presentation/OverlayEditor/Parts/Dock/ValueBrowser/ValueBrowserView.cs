using System.Collections.Generic;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Line;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using UnityEngine;
using UnityEngine.UI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>
/// The dock's values, under the line: only those that fit where values go
/// now, under three tabs by where they come from, each saying how many of
/// its own fit (one with none is dimmed). The game's values are cards, four
/// to a row (fewer in a narrow window) under their category's or mod's heading, each with its type's
/// mark, its name and what it reads now. Fixed values are small cards with
/// their mark and name. A function is a row: its mark and name, the slots it
/// takes (each with its type's mark and name), and the mark of what comes
/// out; the pointer on it shows its input method in the input method's
/// place. Where no value can go, the place is clear. Only the list scrolls,
/// a slim bar and a fading edge saying more lies beyond.
/// </summary>
internal sealed class ValueBrowserView : View<ValueBrowserViewModel>
{
  public const float TabsHeight = 32,
    TabsGap = 8,
    // With the hairline and the line over it, as tall as the input method beside it.
    // Under the line between the rows (one unit) and the dock's line.
    Height = InputDockView.Height - 1 - FormulaLineView.Height,
    ListHeight = Height - TabsHeight - TabsGap,
    CardGap = 6,
    CardHeight = 52,
    FixedHeight = 34,
    RowHeight = 36,
    SectionGap = 10,
    HeadingHeight = 18,
    HeadingGap = 5,
    GroupGap = 6,
    CardRadius = 10;

  // Four cards to a row; a narrow window takes fewer, so no card's name is cut short.
  private const int MostPerRow = 4;

  private const float NarrowestCard = 150;

  private static readonly UiColor CardFill = FieldLook.Chip,
    TabsFill = UiPalette.Wash(UiPalette.EditorDim, .06f),
    TabOn = UiPalette.Wash(UiPalette.EditorDim, .16f),
    SlotFill = FieldLook.Slot,
    SlotEdge = FieldLook.SlotEdge,
    Clear = FieldLook.Clear;

  private readonly float _cardWidth;
  private readonly UiColor _ink = Colors.Foreground;
  private readonly UiColor _muted = Colors.Muted;

  /// <param name="width">The dock's width: four cards of the game's values fill it, fewer when it is narrow.</param>
  public ValueBrowserView(ValueBrowserViewModel vm, float width)
    : base(vm)
  {
    int perRow = Mathf.Clamp(Mathf.FloorToInt((width + CardGap) / (NarrowestCard + CardGap)), 2, MostPerRow);
    _cardWidth = Mathf.Floor((width - (perRow - 1) * CardGap) / perRow);
  }

  public override View Body =>
    If(() => VM.Listing.Value, Listed, () => Spacer())
      .Frame(maxWidth: float.PositiveInfinity, height: Height, alignment: Alignment.TopLeading)
      // A few times a second while shown, the cards take what their values read now.
      .OnChange(() => VM.Live.Tick, _ => VM.Follow())
      // Only when where values go changes, the list keeps what fits there.
      .OnChange(() => VM.Place.Value, VM.Refit);

  private View Listed() =>
    VStack(
      spacing: TabsGap,
      Tabs(),
      Scroller(
          Switch(() => VM.Tab.Value, tab => Shown(tab))
            .Padding(new Insets(0, 0, 8, 0))
            .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
        )
        // A slim bar and a fading edge say more values lie beyond what shows.
        .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
        .Named("Values")
        .Frame(maxWidth: float.PositiveInfinity, height: ListHeight)
    );

  private View Shown(ValueTab tab) =>
    tab switch
    {
      ValueTab.Fixed => FixedValues(),
      ValueTab.Functions => FunctionRows(),
      _ => GameValues(),
    };

  // ---- The tabs ----

  private View Tabs()
  {
    View[] tabs = new View[VM.Tabs.Count];
    for (int i = 0; i < tabs.Length; i++)
      tabs[i] = Tab(VM.Tabs[i]);
    return HStack(spacing: 3, tabs)
      .Padding(3)
      .Frame(maxWidth: float.PositiveInfinity, height: TabsHeight)
      .Background(TabsFill, CardRadius);
  }

  // A tab: its name and, quieter, how many of its values fit. One with none is dimmed and can't be pressed.
  private View Tab(ValueTabViewModel tab) =>
    Button(
        HStack(
            spacing: 6,
            UI.Text(tab.Label)
              .Font(Font.Caption.Sized(13))
              .Foreground(() => tab.On.Value ? _ink : _muted)
              .LineLimit(1)
              .Named("Tab name"),
            UI.Text(() => tab.CountText.Value).Font(Font.Caption.Sized(11)).Foreground(_muted).LineLimit(1)
          )
          .Frame(maxWidth: float.PositiveInfinity, height: TabsHeight - 6),
        () => tab.Choose,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => tab.On.Value ? TabOn : Clear, CardRadius - 3))
      .Disabled(() => tab.Count.Value == 0)
      .Opacity(() => tab.Count.Value == 0 ? .35f : 1f)
      .Named(tab.Name);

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

  // A heading over its cards.
  private View Section(ValueFolderViewModel folder) =>
    VStack(
        spacing: HeadingGap,
        HAlignment.Leading,
        Heading(folder.Name).Named("Section " + folder.Key),
        Rows(folder.Groups)
      )
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);

  private View Rows(IReadOnlyList<ValueChipRow> groups)
  {
    if (groups.Count == 1 && groups[0].Heading == null)
      return Cards(groups[0].Chips);
    View[] rows = new View[groups.Count];
    for (int i = 0; i < rows.Length; i++)
    {
      ValueChipRow group = groups[i];
      // A group none of whose values fit is left out, heading and all.
      rows[i] = If(
        () => group.Shown.Value,
        () => VStack(spacing: 3, HAlignment.Leading, Heading(group.Heading ?? ""), Cards(group.Chips))
      );
    }
    return VStack(spacing: GroupGap, HAlignment.Leading, rows);
  }

  private static View Heading(string words) =>
    UI.Text(words)
      .Font(Font.Caption.Sized(12))
      .Foreground(Colors.Muted)
      .LineLimit(1)
      .Padding(new Insets(0, 2, 0, 0))
      .Frame(height: HeadingHeight, alignment: Alignment.BottomLeading);

  private View Cards(IReadOnlyList<ValueChipViewModel> chips)
  {
    View[] views = new View[chips.Count];
    for (int i = 0; i < views.Length; i++)
    {
      ValueChipViewModel chip = chips[i];
      // A value that can't go where values go now is not listed at all.
      views[i] = If(() => chip.Fits.Value, () => Card(chip));
    }
    return Flow(CardGap, views).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);
  }

  // A card is pressed to put its value in. Its mark and name on top, what it reads now under them
  // (its example while the game reads nothing).
  private View Card(ValueChipViewModel chip)
  {
    string example = chip.Value.Sample ?? "";
    return Button(
        VStack(
            spacing: 2,
            HAlignment.Leading,
            HStack(
              spacing: 5,
              Lead(chip.Value, 14),
              UI.Text(chip.Label).Font(Font.Caption.Sized(12)).Foreground(_muted).LineLimit(1).Named("Value name")
            ),
            If(
              () => chip.HasLive.Value,
              () =>
                UI.Text(() => chip.Live.Value)
                  .Font(Font.Body.Sized(16).Bolded())
                  .Foreground(_ink)
                  .LineLimit(1)
                  .Named("Value now"),
              () =>
                UI.Text(example)
                  .Font(Font.Body.Sized(16).Bolded())
                  .Foreground(_muted)
                  .LineLimit(1)
                  .Named("Value example")
            )
          )
          .Padding(new Insets(6, 8, 6, 8))
          .Frame(width: _cardWidth, height: CardHeight, alignment: Alignment.TopLeading),
        () => chip.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(CardFill, CardRadius))
      .Named(chip.Name);
  }

  // ---- Fixed values ----

  private View FixedValues()
  {
    View[] views = new View[VM.Fixed.Count];
    for (int i = 0; i < views.Length; i++)
    {
      ValueChipViewModel chip = VM.Fixed[i];
      views[i] = If(() => chip.Fits.Value, () => FixedCard(chip));
    }
    return Flow(CardGap, views).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);
  }

  // A fixed value: its mark and name. Pressed, it goes in and its input method opens.
  private View FixedCard(ValueChipViewModel chip) =>
    Button(
        HStack(
            spacing: 6,
            Lead(chip.Value, 16),
            UI.Text(chip.Label).Font(Font.Caption.Sized(13)).Foreground(_ink).LineLimit(1).Named("Value name")
          )
          .Padding(new Insets(0, 8, 0, 12))
          .Frame(height: FixedHeight),
        () => chip.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(CardFill, CardRadius))
      .Named(chip.Name);

  // ---- Functions ----

  private View FunctionRows()
  {
    View[] views = new View[VM.Functions.Count];
    for (int i = 0; i < views.Length; i++)
    {
      ValueChipViewModel chip = VM.Functions[i];
      views[i] = If(() => chip.Fits.Value, () => FunctionRow(chip));
    }
    return VStack(spacing: CardGap, HAlignment.Leading, views)
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading);
  }

  // A function: its mark and name, the slots a new one has, and after an arrow the mark of what it gives.
  // The pointer on it shows its input method in that place; a press puts it in.
  private View FunctionRow(ValueChipViewModel chip)
  {
    OverlayFunction function = OverlayFunctions.MadeBy(chip.Value.Id);
    int count = function?.StartCount ?? 0;
    View[] parts = new View[count + 5];
    parts[0] = Lead(chip.Value, 16);
    parts[1] = UI.Text(chip.Label)
      .Font(Font.Caption.Sized(13).Bolded())
      .Foreground(_ink)
      .LineLimit(1)
      .Padding(new Insets(0, 0, 0, 4))
      .Named("Value name");
    for (int i = 0; i < count; i++)
      parts[i + 2] = SlotBox(function.SlotAt(i));
    parts[count + 2] = Spacer();
    parts[count + 3] = UI.Text("→").Font(Font.Caption.Sized(12)).Foreground(_muted);
    parts[count + 4] =
      function == null || function.FollowsPlace
        ? Switch(() => VM.Type.Value, place => TypeMarks.Mark(place, 16).Named("Function row gives"))
        : TypeMarks.Mark(function.Gives, 16).Named("Function row gives");
    return Button(
        HStack(spacing: 5, parts)
          .Padding(new Insets(0, 8, 0, 10))
          .Frame(maxWidth: float.PositiveInfinity, height: RowHeight),
        () => chip.Pick,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(CardFill, CardRadius))
      .OnHover(on => VM.Hover(chip.Value, on))
      .Named(chip.Name);
  }

  // One slot a function takes: its type's mark (the place's for an answer) and its name, in a small box.
  private View SlotBox(OverlayFunctionSlot slot) =>
    HStack(
        spacing: 4,
        slot.Rule == OverlaySlotRule.Fixed ? TypeMarks.Mark(slot.Type, 13) : TypeMarks.Mark(() => VM.Type.Value, 13),
        UI.Text(L(slot.Korean, slot.English)).Font(Font.Caption.Sized(11)).Foreground(_muted).LineLimit(1)
      )
      .Padding(new Insets(0, 3, 0, 6))
      .Frame(height: 20)
      .Background(SlotFill, 6)
      .Overlay(RoundedRectangle(6).Stroke(SlotEdge, 1).AllowsHitTesting(false))
      .AllowsHitTesting(false)
      .Named("Function row slot");

  // ---- Marks ----

  // What leads a value's name: a color's swatch, else its type's mark. One
  // made on the spot that can be any type (a condition) wears the mark of
  // the place it would go.
  private View Lead(OverlayValueDefinition value, float size)
  {
    if (value.IsColor)
      return ColorDot(value, size);
    OverlayValueType type = OverlayVariableTypes.TypeOf(value);
    // A function wears f before the mark of what it gives; one that gives the place's type, the place's.
    View mark =
      value.IsFunction
        ? type == OverlayValueType.Any
          ? Switch(() => VM.Type.Value, place => TypeMarks.FunctionMark(place, size))
          : TypeMarks.FunctionMark(type, size)
      : type == OverlayValueType.Any ? TypeMarks.Mark(() => VM.Type.Value, size)
      : TypeMarks.Mark(type, size);
    return mark.AllowsHitTesting(false);
  }

  // The highlight color, or white ringed for one picked by hand.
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

  private View Scroller(View content) =>
    ScrollView(content)
      .Configure<ScrollRect>(scroll =>
      {
        scroll.scrollSensitivity = 34;
        scroll.inertia = !EnvironmentValue(EditorEnvironment.ReduceMotion);
      });
}
