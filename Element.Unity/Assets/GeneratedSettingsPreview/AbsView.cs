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

/// <summary>절댓값: the value between two upright bars, as it is written in math.</summary>
internal sealed class AbsView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public AbsView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    HStack(spacing: 12, Spacer(), Bracket(), Value(VM.Slot(0)), Bracket(), Spacer()).Frame(width: Width, height: Height);

  // The value between the bars, hugging them.
  private static View Value(FunctionSlotViewModel slot) =>
    Button(Held(slot, 200).Padding(new Insets(0, 12, 0, 12)).Frame(height: 44), () => slot.Enter, ButtonStyle.Plain)
      .ButtonStyle(new ButtonSurfaceStyle(Fill, 12, hovered: Hover))
      .Named("Function slot " + slot.Slot)
      .Frame(height: 44);

  private static View Bracket() => Capsule().Fill(Muted).Frame(width: 3, height: 52);
}

}
