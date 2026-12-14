using ElementUI;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>A toolbar picker shows its choices side by side, like Hand and Foot.</summary>
internal sealed class ModBarStyle : ControlStyle
{
  public override View Picker(PickerConfiguration picker) =>
    picker.Segments().Frame(width: 86 * picker.Options.Count, height: 40);
}
