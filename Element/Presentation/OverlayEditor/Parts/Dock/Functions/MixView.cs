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

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 섞기: the gradient tool's color bar. Its colors hang over it as squares,
/// each a slot; a press on the bar adds one; a white mark stands where the
/// amount is. Under it the amount between 0 and 100.
/// </summary>
internal sealed class MixView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public MixView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        Switch(() => VM.Slots.Value.Length, count => Colors(VM, count)),
        HStack(
          spacing: Gap,
          End("0").MovingPart(VM, FunctionMotion.Label(0)),
          Pill(VM.Slot(0), 180).Frame(maxWidth: Width - 2 * 40 - 2 * Gap),
          End("100").MovingPart(VM, FunctionMotion.Label(1))
        )
      )
      .Frame(width: Width, height: Height);

  private const float BarWidth = Width - 16,
    BarHeight = 18,
    Stop = 16;

  /// <summary>
  /// The bar with its colors over it, the one the dock is in (<paramref name="vm"/>'s
  /// <see cref="FunctionFormViewModel.In"/>) outlined in the highlight color.
  /// </summary>
  internal static View Colors(FunctionFormViewModel vm, int count)
  {
    UiColor accent = Accent,
      hollow = Faint;
    int colors = count - 1;
    View[] parts = new View[colors + 2];
    parts[0] = Button(ForEachPiece(vm).Frame(width: BarWidth, height: BarHeight), () => vm.Grow, ButtonStyle.Plain)
      .Named("Function mix bar")
      .MovingPart(vm, FunctionMotion.Preview)
      .Offset(y: Stop + 6);
    for (int i = 0; i < colors; i++)
    {
      FunctionSlotViewModel slot = vm.Slot(i + 1);
      float x = colors < 2 ? 0 : i / (float)(colors - 1) * (BarWidth - Stop);
      parts[i + 1] = Button(
          RoundedRectangle(4)
            // Empty, a stop is hollow: no color is picked there yet.
            .Fill(() => slot.Look.Value == SlotLook.Empty ? hollow : slot.Swatch.Value)
            .Frame(width: Stop, height: Stop)
            .Overlay(
              RoundedRectangle(4)
                .Stroke(
                  () =>
                    slot.Bad.Value ? Bad
                    : vm.In.Value == slot.Slot ? accent
                    : (UiColor)Color.white,
                  2
                )
            ),
          () => slot.Enter,
          ButtonStyle.Plain
        )
        .Named("Function slot " + slot.Slot)
        .Matched(slot)
        .Offset(x: x);
    }
    parts[colors + 1] = If(
      () => !float.IsNaN(vm.Marker.Value),
      () =>
        Capsule()
          .Fill(Color.white)
          .Frame(width: 6, height: BarHeight + 8)
          .Overlay(Capsule().Stroke(new Color(0, 0, 0, .5f), 2))
          .MovingPart(vm, FunctionMotion.Marker)
          .Offset(x: () => vm.Marker.Value * (BarWidth - 6), y: () => Stop + 2)
    );
    // Held at the top: with no amount yet there is no mark, and the bar must not drop.
    return ZStack(Alignment.TopLeading, parts)
      .Frame(width: BarWidth, height: ColorsHeight, alignment: Alignment.TopLeading);
  }

  /// <summary>How tall <see cref="Colors"/> is.</summary>
  internal const float ColorsHeight = Stop + 6 + BarHeight + 4;

  // The bar itself: even pieces of the mix, side by side.
  private static View ForEachPiece(FunctionFormViewModel vm) =>
    HStack(
        spacing: 0,
        ForEach(
          () => vm.Strip.Value,
          piece => piece.Index,
          piece =>
            Rectangle()
              .Fill(() => piece.Value.Color)
              .Frame(width: BarWidth / FunctionFormViewModel.StripPieces + .6f, height: BarHeight)
              .Padding(new Insets(0, 0, 0, -.6f))
        )
      )
      .Background(Track, 5);
}
