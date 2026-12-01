using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>절댓값: the value between two upright bars, as it is written in math.</summary>
internal sealed class AbsView : View<FunctionFormViewModel>
{
  private readonly float Height;

  public AbsView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    HStack(
        spacing: 12,
        Bracket(),
        Pill(VM.Slot(0), 220, 44).Frame(maxWidth: 240),
        Bracket()
      )
      .Frame(width: Width, height: Height);

  private static View Bracket() => Capsule().Fill(Muted).Frame(width: 3, height: 52);
}
