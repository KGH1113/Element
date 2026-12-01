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
        Switch(() => VM.Slots.Value.Length, count => Colors(count)),
        HStack(spacing: Gap, End("0"), Pill(VM.Slot(0), 180).Frame(maxWidth: Width - 2 * 40 - 2 * Gap), End("100"))
      )
      .Frame(width: Width, height: Height);

  private const float BarWidth = Width - 16,
    BarHeight = 18,
    Stop = 16;

  // The bar with its colors over it.
  private View Colors(int count)
  {
    int colors = count - 1;
    View[] parts = new View[colors + 2];
    parts[0] = Button(
        ForEachPiece().Frame(width: BarWidth, height: BarHeight),
        () => VM.Grow,
        ButtonStyle.Plain
      )
      .Named("Function mix bar")
      .Offset(y: Stop + 6);
    for (int i = 0; i < colors; i++)
    {
      FunctionSlotViewModel slot = VM.Slot(i + 1);
      float x = colors < 2 ? 0 : i / (float)(colors - 1) * (BarWidth - Stop);
      parts[i + 1] = Button(
          RoundedRectangle(4)
            .Fill(() => slot.Swatch.Value)
            .Frame(width: Stop, height: Stop)
            .Overlay(RoundedRectangle(4).Stroke(() => slot.Bad.Value ? Bad : (UiColor)Color.white, 2)),
          () => slot.Enter,
          ButtonStyle.Plain
        )
        .Named("Function slot " + slot.Slot)
        .Offset(x: x);
    }
    parts[colors + 1] = If(
      () => !float.IsNaN(VM.Marker.Value),
      () =>
        Capsule()
          .Fill(Color.white)
          .Frame(width: 6, height: BarHeight + 8)
          .Overlay(Capsule().Stroke(new Color(0, 0, 0, .5f), 2))
          .Offset(x: () => Mathf.Clamp01(VM.Marker.Value) * (BarWidth - 6), y: () => Stop + 2)
    );
    return ZStack(Alignment.TopLeading, parts).Frame(width: BarWidth, height: Stop + 6 + BarHeight + 4);
  }

  // The bar itself: even pieces of the mix, side by side.
  private View ForEachPiece() =>
    HStack(
        spacing: 0,
        ForEach(
          () => Pieces(),
          piece => piece.Index,
          piece => Rectangle().Fill(() => piece.Value.Color).Frame(width: BarWidth / FunctionFormViewModel.StripPieces, height: BarHeight)
        )
      )
      .Background(Track, 5);

  private StripPiece[] Pieces()
  {
    UiColor[] strip = VM.Strip.Value;
    StripPiece[] pieces = new StripPiece[strip.Length];
    for (int i = 0; i < strip.Length; i++)
      pieces[i] = new StripPiece(i, strip[i]);
    return pieces;
  }

  private readonly struct StripPiece
  {
    public StripPiece(int index, UiColor color)
    {
      Index = index;
      Color = color;
    }

    public readonly int Index;

    public readonly UiColor Color;
  }
}
