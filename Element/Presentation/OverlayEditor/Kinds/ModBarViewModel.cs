using Element.Application.Layout;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.ElementBar;
using ElementKit;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>One layout undo step for each action on the selected element's toolbar.</summary>
internal sealed class ModBarViewModel : ElementBarViewModel
{
  private readonly ModOverlayElement _element;
  private readonly OverlayElement _owner;
  private readonly ViewModel _controls;
  private readonly CanvasSession _session;
  private bool _dragging;
  private bool _pending;

  public ModBarViewModel(ModOverlayElement element, ViewModel controls, CanvasSession session, ICanvasActions actions)
  {
    _element = element;
    _owner = element.ToolbarOwner;
    _controls = controls;
    _session = session;
    Edit = Command(actions.Edit);
  }

  public Command Edit { get; }

  // A mod can go away or come back while its element stays selected.
  public override IOverlayLayoutTarget Target => _element.ToolbarOwner == _owner ? _element : null;

  public override void Edited()
  {
    if (IsDisposed || Target == null || !_element.SaveToolbar())
      return;
    if (_dragging)
      _pending = true;
    else
      _session.Commit();
  }

  public override void Editing(bool dragging)
  {
    _dragging = dragging;
    if (dragging || !_pending)
      return;
    _pending = false;
    _session.Commit();
  }

  protected override void OnDisposed()
  {
    Editing(false);
    _controls.Dispose();
  }
}
