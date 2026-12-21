using Element.Application.Layout;
using Element.Presentation.Overlay.KeyViewer;
using Element.Presentation.OverlayEditor.Canvas.ElementBar;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Kinds;

internal sealed class ViewerBarViewModel : ElementBarViewModel
{
  private readonly ViewerKind _kind;
  private readonly ViewerOverlayElement _target;

  public ViewerBarViewModel(ViewerKind kind, ViewerOverlayElement target)
  {
    _kind = kind;
    _target = target;
    Label = new(target.Label);
    Choose = Command(() => kind.Choose(target));
    Edit = Command(() => kind.Edit(target));
  }

  public State<string> Label { get; }
  public Command Choose { get; }
  public Command Edit { get; }
  public override IOverlayLayoutTarget Target => _target;

  public override void Sync()
  {
    Label.Value = _target.Label;
    _kind.PlaceMenu();
  }

  protected override void OnDisposed() => _kind.CloseMenu();
}
