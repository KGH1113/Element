using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.EditorControls;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>Quick controls beside the grip. When the main toolbar shows scale, Edit moves here.</summary>
internal sealed class ModBarView : View<ModBarViewModel>
{
  private readonly View _controls;
  private readonly bool _showEdit;

  public ModBarView(ModBarViewModel vm, View controls, bool showEdit)
    : base(vm)
  {
    _controls = controls;
    _showEdit = showEdit;
  }

  public override View Body
  {
    get
    {
      View grip = Grip("Drag element toolbar");
      View controls = _controls.ControlStyle(new ModBarStyle()).Frame(height: 40);
      View row = _showEdit
        ? HStack(
          8,
          grip,
          controls,
          Separator(),
          WideButton(L("요소 편집", "Edit element"), "Edit mod element", () => VM.Edit, 172, 40, ButtonStyle.Prominent)
        )
        : HStack(8, grip, controls);
      return row.Padding(new Insets(8, 10, 8, 8));
    }
  }
}
