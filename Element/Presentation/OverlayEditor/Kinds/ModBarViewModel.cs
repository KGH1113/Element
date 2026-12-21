using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.ElementBar;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.OverlayEditor.Parts.Grow;
using ElementKit;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>
/// A mod element's toolbar: what Element's parts in it do (Edit, Grow from),
/// and one layout undo step for each change the mod's controls make.
/// </summary>
internal sealed class ModBarViewModel : ElementBarViewModel
{
  private readonly ModOverlayElement _element;
  private readonly OverlayElement _owner;
  private readonly CanvasSession _session;
  private readonly ModKind _kind;
  private readonly ModPickerContext _pickers;
  private ViewModel _controls;
  private OverlayGrowth _growth;
  private bool _dragging;
  private bool _pending;

  public ModBarViewModel(
    ModOverlayElement element,
    CanvasSession session,
    ICanvasActions actions,
    ModKind kind,
    ModPickerContext pickers
  )
  {
    _element = element;
    _pickers = pickers;
    _owner = element.ToolbarOwner;
    _session = session;
    _kind = kind;
    Editable = element.Class?.HasEditor == true;
    Edit = Command(actions.Edit);
    GrowFrom = Command(() => kind.ToggleGrow(element));
    _growth = element.Settings?.GrowFrom ?? OverlayGrowth.Auto;
    Growth = new(GrowPickerViewModel.ShortName(_growth));
  }

  /// <summary>Whether the element has an editing screen for Edit to open.</summary>
  public bool Editable { get; }

  public Command Edit { get; }

  /// <summary>Opens or closes the nine points beside the bar.</summary>
  public Command GrowFrom { get; }

  /// <summary>The point it grows from, as the Grow from button names it.</summary>
  public State<string> Growth { get; }

  // A mod can go away or come back while its element stays selected.
  public override IOverlayLayoutTarget Target => _element.ToolbarOwner == _owner ? _element : null;

  /// <summary>The mod's own view model for the controls it wrote; it goes with the bar.</summary>
  public void Hold(ViewModel controls) => _controls = controls;

  // Named again only when it changed: undo, or a pick in the points, which stay above the bar.
  public override void Sync()
  {
    _kind.SyncGrow(_element, this);
    // The mod's polls (vm.Poll), a recording shortcut, an open font list.
    if (Target != null)
      _element.RunToolbarPolls(_controls);
    _pickers.Tick();
    OverlayGrowth growth = _element.Settings?.GrowFrom ?? OverlayGrowth.Auto;
    if (growth == _growth)
      return;
    _growth = growth;
    Growth.Value = GrowPickerViewModel.ShortName(growth);
  }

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
    _kind.CloseGrow(this);
    _pickers.Clear();
    _controls?.Dispose();
  }
}
