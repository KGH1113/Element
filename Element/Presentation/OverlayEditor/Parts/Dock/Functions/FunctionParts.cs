using System;
using System.Linq.Expressions;
using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// The parts every function's input method is made of: a slot as a card
/// with its name in the corner, a slot as a small box at a bar's end, a
/// value standing on its own, a bar with its knob, the keys that turn a
/// function into another of its family, and the key that adds one more of
/// what repeats. Each part that holds a slot is a click into it.
/// </summary>
internal static class FunctionParts
{
  public const float Width = KeypadView.Width,
    Gap = 8,
    Radius = 14;

  public static readonly UiColor Fill = UiPalette.EditorControl;
  public static readonly UiColor Accent = UiPalette.SoftAccent;
  public static readonly UiColor Muted = UiPalette.Muted;
  public static readonly UiColor Bad = UiPalette.Error;
  public static readonly UiColor NoEdge = FieldLook.Clear;
  public static readonly UiColor Hover = UiPalette.Wash(UiPalette.EditorDim, .1f);
  public static readonly UiColor Track = UiPalette.Wash(UiPalette.EditorDim, .17f);
  public static readonly UiColor Faint = new Color(1, 1, 1, .28f);
  public static readonly UiColor Line = new Color(1, 1, 1, .42f);
  public static readonly UiColor SwatchEdge = new Color(1, 1, 1, .28f);
  public static readonly UiColor Dashed = UiPalette.Wash(UiPalette.EditorDim, .3f);
  public static readonly UiColor Lit = UiPalette.Wash(UiPalette.EditorDim, .24f);

  /// <summary>
  /// What a slot holds: nothing yet (<see cref="Empty"/>), pills, one large
  /// number or word, or one color.
  /// </summary>
  public static View Held(
    FunctionSlotViewModel slot,
    float widest,
    float swatch = 46,
    float swatchRadius = 14,
    float between = 8,
    float bigSize = 0,
    EmptyName empty = EmptyName.AsRoomAllows
  ) =>
    Switch(
      () => slot.Look.Value,
      look =>
        look switch
        {
          SlotLook.Color => Colored(slot, widest, swatch, swatchRadius, between),
          SlotLook.Big => Switch(() => slot.BigSize.Value, size => LargeValue(slot, widest, size, bigSize)),
          SlotLook.Chips => HStack(
            spacing: 4,
            ForEach(() => slot.Chips.Value, chip => chip.Identity, chip => new FieldChipView(chip, true, widest))
          ),
          _ => Empty(slot, widest, empty),
        }
    );

  // Both forms of a condition use the same point size at the handoff.
  // Only the ink scales. The card, stroke and hit area follow the moving edges.
  private static View LargeValue(FunctionSlotViewModel slot, float widest, float regular, float compact)
  {
    float size = compact > 0 ? compact : regular;
    View text = Text(() => slot.Big.Value)
      .Font(Font.Body.Sized(size).Bolded())
      .LineLimit(1)
      .TextAlignment(TextAlign.Center)
      .Frame(maxWidth: widest > 0 ? widest : float.PositiveInfinity);
    if (slot.Form?.Shapes is { } motion && slot.Form.Key.Value == OverlayFunctions.If)
      return text.ScaleEffect(() => Mathf.Lerp(regular, 18, motion.Expansion.Value) / size)
        .Offset(y: () => Mathf.Lerp(regular, 18, motion.Expansion.Value) * .1f);
    return text.Offset(y: Mathf.Round(size * .1f));
  }

  /// <summary>Whether an empty slot says its name.</summary>
  public enum EmptyName
  {
    /// <summary>Its mark and name where there is room; its mark only in a small box.</summary>
    AsRoomAllows,

    /// <summary>Its name stands beside it already, as on a row: its mark only.</summary>
    Beside,

    /// <summary>A card that names it: its name always, with its mark where there is room.</summary>
    Always,
  }

  // Nothing held yet: the slot's type mark and its name, as much as there is room for.
  private static View Empty(FunctionSlotViewModel slot, float widest, EmptyName empty)
  {
    bool roomy = widest <= 0 || widest >= NameRoom;
    View mark = Switch(() => slot.Type.Value, type => TypeMarks.Mark(type, 16));
    View name = Text(() => slot.Name.Value).Font(Font.Caption.Sized(13)).Foreground(Colors.Muted).LineLimit(1);
    if (empty == EmptyName.Beside || !roomy && empty == EmptyName.AsRoomAllows)
      return mark.Opacity(.7f);
    if (!roomy)
      return name.Frame(maxWidth: widest);
    return HStack(spacing: 6, mark, name);
  }

  // Under this, an empty slot has room for its mark only.
  private const float NameRoom = 90;

  /// <summary>
  /// A slot is one thing in every shape of its function: drawn whole, opened
  /// up around a slot or on a strip, it moves from where it stood in the
  /// shape before into its place in this one, growing or shrinking on the
  /// way. Put inside the slot's fixed frame.
  /// </summary>
  public static View Matched(this View view, FunctionSlotViewModel slot) =>
    FunctionMotionView.Move(view, slot, slot.Slot);

  /// <summary>Keep associated graphics with their fields, even when the form changes its layout.</summary>
  public static View MovingPart(this View view, FunctionFormViewModel form, int part) =>
    FunctionMotionView.Move(view, form.Slot(0), part);

  /// <summary>A part's word, small in its top left corner: "if", "then", "from".</summary>
  public static View Corner(Expression<Func<string>> word, float top = 7) =>
    Text(word)
      .Font(Font.Caption.Sized(12))
      .Foreground(Muted)
      .LineLimit(1)
      .Padding(new Insets(top, 12, 0, 0))
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity, alignment: Alignment.TopLeading)
      .AllowsHitTesting(false);

  // A color held: its swatch over its name, or beside it in a low slot, so the name stands in the slot's middle.
  private static View Colored(FunctionSlotViewModel slot, float widest, float swatch, float radius, float between)
  {
    View square = RoundedRectangle(radius)
      .Fill(() => slot.Swatch.Value)
      .Named("Function swatch")
      .Frame(width: swatch, height: swatch)
      .Overlay(RoundedRectangle(radius).Stroke(() => SwatchEdge, FieldLook.Edge));
    View name = Text(() => slot.Caption.Value)
      .Font(Font.Caption.Sized(13))
      .LineLimit(1)
      .TextAlignment(TextAlign.Center)
      .Named("Function caption");
    return swatch < 40
      ? HStack(spacing: 8, square, name.Frame(maxWidth: widest > 0 ? widest - swatch - 8 : float.PositiveInfinity))
      : VStack(
        spacing: between,
        HAlignment.Center,
        square,
        name.Frame(maxWidth: widest > 0 ? widest : float.PositiveInfinity)
      );
  }

  /// <summary>
  /// A slot as a card: its name in the corner, what it holds in the middle,
  /// outlined while it is in the way. One of what repeats has a × in its
  /// other corner while one can go.
  /// </summary>
  public static View Card(
    FunctionSlotViewModel slot,
    float height,
    float width = 0,
    bool named = true,
    float widest = 0,
    float bigSize = 0,
    float swatch = 46
  )
  {
    // A color's swatch and name fit the card: a low card has a small swatch.
    float between = swatch < 46 ? 3 : 8;
    // Empty, a named card says its name once, in the middle; holding something, the name moves to the corner.
    View content = named
      ? Switch(
        () => slot.Look.Value == SlotLook.Empty,
        empty =>
          empty
            ? Held(slot, widest, swatch, 14, between, bigSize, EmptyName.Always)
            : Captioned(slot, Held(slot, widest, swatch, 14, between, bigSize))
      )
      : Held(slot, widest, swatch, swatch < 46 ? Mathf.Round(swatch * .3f) : 14, between, bigSize);
    View card = Button(
        content.Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity),
        () => slot.Enter,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Fill, Radius, hovered: Hover))
      .Overlay(Outline(slot, Radius))
      .Overlay(If(() => slot.Removable.Value, () => Remove(slot)))
      .Named("Function slot " + slot.Slot)
      .Matched(slot);
    return width > 0
      ? card.Frame(width: width, height: height)
      : card.Frame(maxWidth: float.PositiveInfinity, height: height);
  }

  private static View Captioned(FunctionSlotViewModel slot, View content)
  {
    View caption = Corner(() => slot.Name.Value);
    if (slot.Form?.Shapes is { } motion && slot.Form.Key.Value == OverlayFunctions.If)
    {
      content = content.Offset(y: () => (motion.Expansion.Value - 1) * 7);
      if (slot.Slot < OverlayFunctions.Then)
        caption = caption.Opacity(() => motion.Expansion.Value);
    }
    return ZStack(content.Padding(new Insets(14, 6, 0, 6)), caption);
  }

  /// <summary>
  /// A slot as a row, the way the editor's field rows look: its type's mark
  /// and its name, then what it holds as pills on the right. The whole row
  /// is pressed to go into it.
  /// </summary>
  public static View Row(FunctionSlotViewModel slot, float widest = 180) =>
    Button(
        InspectorRowStyle.Of(
          Switch(() => slot.Type.Value, type => TypeMarks.Mark(type, 18)),
          Text(() => slot.Name.Value).Font(Font.Caption.Sized(13)).Foreground(Colors.Foreground).LineLimit(1),
          false,
          Held(slot, widest, empty: EmptyName.Beside)
        ),
        () => slot.Enter,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(InspectorRowStyle.Fill, InspectorRowStyle.Radius, hovered: Hover))
      .Overlay(Outline(slot, InspectorRowStyle.Radius))
      .Named("Function slot " + slot.Slot)
      .Matched(slot)
      .Frame(width: Width, height: InspectorRowStyle.Height);

  /// <summary>A slot as a small box, as at a bar's end: what it holds, a little smaller.</summary>
  public static View Box(FunctionSlotViewModel slot, float width = 46, float height = 32) =>
    Button(Held(slot, width - 8, 20, 6, 4, 15).Frame(width: width, height: height), () => slot.Enter, ButtonStyle.Plain)
      .ButtonStyle(new ButtonSurfaceStyle(Fill, 9, hovered: Hover))
      .Overlay(Outline(slot, 9))
      .Named("Function slot " + slot.Slot)
      .Matched(slot)
      .Frame(width: width, height: height);

  /// <summary>A value standing on its own, centred: what goes through the function.</summary>
  public static View Pill(FunctionSlotViewModel slot, float widest = 200, float height = 34) =>
    HStack(
      Spacer(),
      Ringed(
        slot.Form,
        Button(
            // Keep a complete line inside the 30-unit pill, even while the form folds.
            Held(slot, widest, bigSize: 20).Padding(new Insets(0, 10, 0, 10)).Frame(height: height),
            () => slot.Enter,
            ButtonStyle.Plain
          )
          .ButtonStyle(new ButtonSurfaceStyle(Fill, 11, hovered: Hover))
          .Overlay(Outline(slot, 11))
          .Named("Function slot " + slot.Slot)
          .Matched(slot)
          .Frame(height: height),
        slot.Slot,
        11
      ),
      Spacer()
    );

  /// <summary>
  /// A slot as one item of a list, a pill as wide as what it holds: its
  /// place numbered small, what it holds, and its × while one can go.
  /// </summary>
  public static View Item(FunctionSlotViewModel slot, float height = 40, float widest = 200) =>
    HStack(
      spacing: 0,
      Button(
          HStack(
              spacing: 7,
              Text((slot.Slot + 1).ToString()).Font(Font.Caption.Sized(11).Bolded()).Foreground(Muted).LineLimit(1),
              Held(slot, widest, 22, 7, 4, 16)
            )
            .Padding(new Insets(0, 10, 0, 11))
            .Frame(minWidth: height, height: height),
          () => slot.Enter,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(Fill, 10, hovered: Hover))
        .Overlay(Outline(slot, 10))
        .Named("Function slot " + slot.Slot)
        .Matched(slot),
      If(
        () => slot.Removable.Value,
        () =>
          Button(
              Image(ElementIcons.Of(UiIconKind.Close), 8).Foreground(Muted).Frame(width: 20, height: height),
              () => slot.Shrink,
              ButtonStyle.Plain
            )
            .ButtonStyle(new ButtonSurfaceStyle(NoEdge, 9, hovered: Hover))
            .Named("Function remove " + slot.Slot)
            .Frame(width: 20, height: height)
      )
    );

  /// <summary>
  /// <paramref name="view"/>, a slot's part, outlined in the highlight color
  /// while the dock is in slot <paramref name="slot"/> of <paramref name="vm"/>:
  /// where the opened input method belongs.
  /// </summary>
  public static View Ringed(FunctionFormViewModel vm, View view, int slot, float radius) =>
    view.Overlay(
      If(
        () => vm.In.Value == slot,
        () =>
          FunctionMotionView.Move(
            RoundedRectangle(radius).Stroke(Accent, FieldLook.Edge).AllowsHitTesting(false).Named("Function focus"),
            vm.Slot(slot),
            FunctionMotion.Focus
          )
      )
    );

  /// <summary>A plain number at a bar's end that is no slot: 0 and 100 around a mix's amount.</summary>
  public static View End(string text, float width = 40, float height = 30) =>
    Text(text)
      .Font(Font.Body.Sized(14).Bolded())
      .LineLimit(1)
      .TextAlignment(TextAlign.Center)
      .Frame(width: width, height: height)
      .Background(Fill, 8);

  /// <summary>
  /// A bar <paramref name="width"/> wide with its knob where
  /// <paramref name="knob"/> (0–1) says; no knob while it is NaN.
  /// </summary>
  public static View Bar(float width, State<float> knob, UiColor track, float height = 8) =>
    ZStack(
        Alignment.Leading,
        Capsule().Fill(track).Frame(width: width, height: height),
        If(
          () => !float.IsNaN(knob.Value),
          () =>
            Circle()
              .Fill(Color.white)
              .Frame(width: 15, height: 15)
              .Overlay(Circle().Stroke(new Color(0, 0, 0, .45f), 3))
              .Offset(x: () => knob.Value * (width - 15))
        )
      )
      .Frame(width: width, height: 16);

  /// <summary>The keys that turn the function into another of its family: smallest or largest, round floor or ceil.</summary>
  public static View Family(FunctionFormViewModel vm, float width = Width) =>
    HStack(
        spacing: 3,
        ForEach(
          () => vm.Family.Value,
          pair => pair.Key,
          pair =>
            Button(
                Text(pair.Value.Name)
                  .Font(Font.Caption.Sized(13))
                  .Foreground(() => vm.Key.Value == pair.Value.Key ? (UiColor)UiPalette.Foreground : Muted)
                  .LineLimit(1)
                  .Frame(maxWidth: float.PositiveInfinity, height: 28),
                () => pair.Value.Become,
                ButtonStyle.Plain
              )
              .ButtonStyle(new ButtonSurfaceStyle(() => vm.Key.Value == pair.Value.Key ? Lit : NoEdge, 8))
              .Named("Function family " + pair.Value.Key)
        )
      )
      .Padding(3)
      .Frame(width: width, height: 34)
      .Background(Fill, 10);

  /// <summary>One more of what repeats: a quiet outlined key with a plus.</summary>
  public static View Add(FunctionFormViewModel vm, float width, float height) =>
    If(
      () => vm.CanGrow.Value,
      () =>
        Button(
            Image(ElementIcons.Of(UiIconKind.Add), 14).Foreground(Muted).Frame(width: width, height: height),
            () => vm.Grow,
            ButtonStyle.Plain
          )
          .ButtonStyle(new ButtonSurfaceStyle(NoEdge, 10, hovered: Hover))
          .Overlay(RoundedRectangle(10).Stroke(Dashed, 1.5f).AllowsHitTesting(false))
          .Named("Function add")
          .Frame(width: width, height: height)
    );

  // The outline of a slot in the way.
  // Red while it is in the way; the highlight color while the dock is in it and its function stays whole.
  private static View Outline(FunctionSlotViewModel slot, float radius) =>
    RoundedRectangle(radius)
      .Stroke(
        () =>
          slot.Bad.Value ? Bad
          : slot.Picked.Value ? Accent
          : NoEdge,
        FieldLook.Edge
      )
      .AllowsHitTesting(false);

  // One of what repeats goes: a small × in the card's top right corner.
  private static View Remove(FunctionSlotViewModel slot) =>
    Button(
        Image(ElementIcons.Of(UiIconKind.Close), 8).Foreground(Muted).Frame(width: 18, height: 18),
        () => slot.Shrink,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(NoEdge, 9, hovered: Hover))
      .Named("Function remove " + slot.Slot)
      .Frame(width: 18, height: 18)
      .Padding(new Insets(4, 0, 0, 4))
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity, alignment: Alignment.TopTrailing);
}
