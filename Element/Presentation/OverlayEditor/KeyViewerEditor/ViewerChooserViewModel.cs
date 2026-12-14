using System;
using Element.Configuration.KeyViewer;
using ElementUI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerChooserViewModel : ViewModel
{
  public readonly State<KeyViewerLimb> Limb = new(KeyViewerLimb.Hand);
  public readonly State<string> Name = new("");
  public readonly Command Hands,
    Feet,
    Choose;

  public ViewerChooserViewModel(Action<KeyViewerLimb> change, Action choose)
  {
    Hands = Command(() => change(KeyViewerLimb.Hand));
    Feet = Command(() => change(KeyViewerLimb.Foot));
    Choose = Command(choose);
  }
}
