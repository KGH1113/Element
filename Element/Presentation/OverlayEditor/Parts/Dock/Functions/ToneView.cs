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
/// 색 조절: the color it starts from, an arrow and what comes out; under
/// them its hue turn, saturation and brightness, each a bar that shows its
/// number and the number itself as a slot.
/// </summary>
internal sealed class ToneView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public ToneView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 10,
        HAlignment.Center,
        HStack(
          spacing: 12,
          Card(VM.Slot(0), 46, 150, false, 140, swatch: 22),
          Text("→").Font(Font.Body.Sized(16)).Foreground(Muted).MovingPart(VM, FunctionMotion.Direction),
          RoundedRectangle(10)
            .Fill(() => VM.To.Value)
            .Overlay(RoundedRectangle(10).Stroke(SwatchEdge, FieldLook.Edge))
            .Named("Function result")
            .MovingPart(VM, FunctionMotion.Result)
            .Frame(width: 46, height: 46)
        ),
        Row(VM.Slot(1), Hue()),
        Row(VM.Slot(2), Bar(BarWidth, VM.Saturation, Track)),
        Row(VM.Slot(3), Bar(BarWidth, VM.Brightness, Track))
      )
      .Frame(width: Width, height: Height);

  private const float NameWidth = 74,
    BoxWidth = 62,
    BarWidth = Width - NameWidth - BoxWidth - 2 * Gap;

  private View Row(FunctionSlotViewModel slot, View bar) =>
    HStack(
      spacing: Gap,
      Text(() => slot.Name.Value)
        .Font(Font.Caption.Sized(12))
        .Foreground(Muted)
        .LineLimit(1)
        .Frame(width: NameWidth, alignment: Alignment.Leading)
        .MovingPart(VM, FunctionMotion.Label(slot.Slot)),
      bar.MovingPart(VM, FunctionMotion.Bar(slot.Slot)),
      Box(slot, BoxWidth, 30)
    );

  private static View Hue() => Hue(BarWidth);

  /// <summary>The hue bar <paramref name="width"/> wide: the colors all the way round.</summary>
  internal static View Hue(float width)
  {
    Color[] stops = { Color.red, Color.yellow, Color.green, Color.cyan, Color.blue, Color.magenta, Color.red };
    View[] pieces = new View[24];
    for (int i = 0; i < pieces.Length; i++)
    {
      float at = (i + .5f) / pieces.Length * (stops.Length - 1);
      int from = Mathf.Min(stops.Length - 2, Mathf.FloorToInt(at));
      Color color = Color.Lerp(stops[from], stops[from + 1], at - from);
      pieces[i] = Rectangle().Fill(color).Frame(width: width / pieces.Length, height: 8);
    }
    return HStack(spacing: 0, pieces).Frame(width: width, height: 16);
  }
}
