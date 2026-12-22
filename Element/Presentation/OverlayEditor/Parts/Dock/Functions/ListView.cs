using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 비교 목록, the input method of true or false: on top whether all of its
/// comparisons must hold or any one; under it a row for each, what it
/// compares, its sign in a round key, what it compares with, each a click
/// straight into it; a key adds a row.
/// </summary>
internal sealed class ListView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public ListView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 8,
        HAlignment.Center,
        Family(VM),
        Switch(() => VM.Slots.Value.Length, count => Rows(count)),
        Add(VM, Width, 30)
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Top);

  private View Rows(int count)
  {
    View[] rows = new View[count];
    float height = count > 4 ? 32 : 40;
    for (int i = 0; i < count; i++)
      rows[i] = Row(VM.Slot(i), height);
    return VStack(spacing: 6, rows);
  }

  private View Row(FunctionSlotViewModel slot, float height) =>
    If(
      () => slot.IsComparison.Value,
      () =>
        HStack(spacing: 6, Side(slot, false, height), Sign(slot, height), Side(slot, true, height))
          .Padding(new Insets(0, 6, 0, 6))
          .Frame(width: Width, height: height)
          .Background(Fill, 10)
          .Overlay(
            RoundedRectangle(10).Stroke(() => slot.Bad.Value ? Bad : NoEdge, FieldLook.Edge).AllowsHitTesting(false)
          )
          .Overlay(If(() => slot.Removable.Value, () => Remove(slot, height))),
      () => Card(slot, height, Width, false, Width - 40)
    );

  // What a row compares, or what it compares with: its mark and a word or two, a click into it.
  private static View Side(FunctionSlotViewModel slot, bool right, float height) =>
    Button(
        HStack(
            spacing: 5,
            Spacer(),
            right
              ? TypeMarks.Mark(() => slot.RightType.Value, () => slot.RightFunction.Value, 16)
              : TypeMarks.Mark(() => slot.LeftType.Value, () => slot.LeftFunction.Value, 16),
            right
              ? If(
                () => slot.RightBrief.Value.Length > 0,
                () => Text(() => slot.RightBrief.Value).Font(Font.Caption.Sized(13)).LineLimit(1).Frame(maxWidth: 104)
              )
              : If(
                () => slot.LeftBrief.Value.Length > 0,
                () => Text(() => slot.LeftBrief.Value).Font(Font.Caption.Sized(13)).LineLimit(1).Frame(maxWidth: 104)
              ),
            Spacer()
          )
          .Padding(new Insets(0, 4, 0, 4))
          .Frame(maxWidth: float.PositiveInfinity, height: height - 8),
        right ? () => slot.EnterRight : () => slot.EnterLeft,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(NoEdge, 8, hovered: Hover))
      .Named(right ? "Function row right " + slot.Slot : "Function row left " + slot.Slot)
      .Frame(maxWidth: float.PositiveInfinity, height: height - 8);

  private static View Sign(FunctionSlotViewModel slot, float height)
  {
    float size = height - 12;
    return Button(
        Switch(
            () => slot.Sign.Value,
            sign =>
              sign == '~'
                ? Text(T.Sign.Has).Font(Font.Caption.Sized(11)).Foreground(Accent).LineLimit(1)
                : Image(ElementIcons.Of(ConditionView.IconOf(sign)), size * .55f)
                  .Foreground(sign == '\0' ? Muted : Accent)
          )
          .Frame(width: size, height: size),
        () => slot.EnterSign,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(FieldLook.Chip, size / 2))
      .Named("Function row sign " + slot.Slot)
      .Frame(width: size, height: size);
  }

  private static View Remove(FunctionSlotViewModel slot, float height) =>
    Button(
        Image(ElementIcons.Of(UiIconKind.Close), 8).Foreground(Muted).Frame(width: 18, height: 18),
        () => slot.Shrink,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(NoEdge, 9, hovered: Hover))
      .Named("Function remove " + slot.Slot)
      .Frame(width: 18, height: 18)
      .Offset(x: 9, y: -9)
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity, alignment: Alignment.TopTrailing);
}
