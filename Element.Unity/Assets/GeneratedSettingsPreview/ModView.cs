using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

/// <summary>
/// 나머지: the value, ÷, what it is divided by; under them a ring of the
/// remainders it goes round (up to twelve), 0 at the top.
/// </summary>
internal sealed class ModView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public ModView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 12,
        HAlignment.Center,
        HStack(
          spacing: Gap,
          Card(VM.Slot(0), 64, 0, false, 160),
          Text("÷").Font(Font.Body.Sized(20)).Foreground(Muted),
          Card(VM.Slot(1), 64, 84, false, 70)
        ),
        Switch(() => VM.Ring.Value, count => Ring(count))
      )
      .Frame(width: Width, height: Height);

  // The remainders round a circle, 0 at the top, going right.
  private static View Ring(int count)
  {
    if (count < 2)
      return Spacer().Frame(height: 1);
    const float Size = 96,
      Radius = 36,
      Dot = 18;
    View[] parts = new View[count + 1];
    parts[0] = Circle().Stroke(Track, 3).Frame(width: Radius * 2, height: Radius * 2);
    for (int i = 0; i < count; i++)
    {
      float angle = Mathf.PI * 2 * i / count - Mathf.PI / 2;
      parts[i + 1] = Text(i.ToString())
        .Font(Font.Caption.Sized(10))
        .TextAlignment(TextAlign.Center)
        .Frame(width: Dot, height: Dot)
        .Background(Fill, Dot / 2)
        .Overlay(Circle().Stroke(FunctionParts.Line, 1))
        .Offset(x: Mathf.Cos(angle) * Radius, y: Mathf.Sin(angle) * Radius);
    }
    return ZStack(parts).Frame(width: Size, height: Size);
  }
}

}
