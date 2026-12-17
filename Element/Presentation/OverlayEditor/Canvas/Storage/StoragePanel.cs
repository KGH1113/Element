using System;
using Element.Presentation.OverlayEditor.Canvas.Toolbar;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Storage;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.Canvas.Storage;

/// <summary>A movable list on the layout canvas. Only editing a formula takes the keyboard.</summary>
internal sealed class StoragePanel : IPopover
{
  private const float Width = 392,
    Height = 528;
  private readonly CanvasSession _session;
  private readonly ToolbarPanel _toolbar;
  private readonly StorageEntries _entries;
  private ScreenPanel _panel;
  private StoragePanelViewModel _model;
  private Vector2 _position,
    _grab;
  private bool _placed;
  private float _placedScale;
  private int _version,
    _theme;
  private string _reveal;
  private int _layoutPasses;

  public StoragePanel(CanvasSession session, ToolbarPanel toolbar, Func<string, string> label)
  {
    _session = session;
    _toolbar = toolbar;
    _entries = new StorageEntries(
      session.Host.Storages,
      () => session.Host.LayoutSettings,
      label,
      message =>
      {
        _model.Notice.Value = message;
        Reveal("Storage notice");
      },
      Reveal,
      session.History.BeforeStorageEdit
    );
    Editor = new StorageFormulaEditor(session, _entries);
  }

  public StorageFormulaEditor Editor { get; }
  public RectTransform Root => _panel?.Root;
  public RectTransform Anchor => null;
  public bool Visible => Root != null && Root.gameObject.activeSelf;
  public bool Dragging { get; private set; }
  public Rect Bounds => Visible ? PopoverPlacement.ScreenRect(Root) : default;

  public bool Contains(Vector2 screen) => Visible && PopoverPlacement.Contains(Root, screen);

  public void Hide() => Close();

  public void Open()
  {
    Close();
    _theme = UiTheme.Version;
    _model = new StoragePanelViewModel(_entries, Close);
    Refresh();
    _panel = new ScreenPanel("Storage", _session.Root.transform, UiPalette.Toolbar, keyboard: false, radius: 16);
    _panel.Mount(
      _session.NewBackend(),
      new StoragePanelView(_model, Height).Environment(EditorEnvironment.ReduceMotion, _session.ReduceMotion()),
      _model,
      Width,
      followsContent: true
    );
    Place();
  }

  public void Close()
  {
    Dragging = false;
    _panel?.Dispose();
    _panel = null;
    _reveal = null;
    _model = null;
  }

  private void Edited()
  {
    _session.Commit();
    Refresh();
  }

  private void Refresh()
  {
    _version = _session.History.Version;
    _model.Notice.Value = "";
    _model.Show(_entries.BuildCards(Editor.Open, Edited));
    _entries.ShowFields(null, null, _session.Host.Values);
  }

  public void Sync(bool hidden)
  {
    if (_panel == null)
      return;
    if (Root.gameObject.activeSelf == hidden)
      Root.gameObject.SetActive(!hidden);
    if (hidden)
    {
      Dragging = false;
      return;
    }
    if (_theme != UiTheme.Version)
    {
      Open();
      return;
    }
    if (_version != _session.History.Version)
      Refresh();
    _entries.FollowNow(_session.Host.Values);
    _panel.Sync();
    Place();
    if (_reveal != null)
      ScrollIntoView();
  }

  private void Reveal(string control)
  {
    _reveal = control;
    _layoutPasses = 3;
  }

  // Only while the new row is being laid out. Keep a long list still for other edits.
  private void ScrollIntoView()
  {
    RectTransform target = Find(Root, _reveal);
    if (--_layoutPasses == 0)
      _reveal = null;
    ScrollRect scroll = target?.GetComponentInParent<ScrollRect>();
    if (scroll == null || scroll.content == null)
      return;
    RectTransform window = scroll.viewport ?? (RectTransform)scroll.transform;
    float range = scroll.content.rect.height - window.rect.height;
    if (range <= 0)
      return;
    Bounds box = RectTransformUtility.CalculateRelativeRectTransformBounds(window, target);
    float distance =
      box.max.y > window.rect.yMax || box.size.y > window.rect.height
        ? box.max.y - window.rect.yMax
        : Mathf.Min(0, box.min.y - window.rect.yMin);
    if (Mathf.Abs(distance) > .1f)
    {
      scroll.StopMovement();
      scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + distance / range);
    }
  }

  public void Tick()
  {
    if (!Visible || !_model.AddMenuOpen.Value || !Input.GetMouseButtonDown(0))
      return;
    Vector2 at = Input.mousePosition;
    if (!Over("Storage types", at) && !Over("Storage add", at))
      _model.AddMenuOpen.Value = false;
  }

  public bool HeadAt(Vector2 pointer) =>
    Visible
    && Bounds.Contains(pointer)
    && pointer.y < Bounds.y + (StoragePanelView.HeadHeight + 12) * Root.localScale.x
    && !_panel.ControlAt(new Vector2(pointer.x, _session.ViewHeight - pointer.y));

  public void BeginDrag(Vector2 pointer)
  {
    _placedScale = Root.localScale.x;
    _position = Bounds.position;
    _grab = pointer - _position;
    Dragging = _placed = true;
  }

  public void Move(Vector2 pointer, bool held)
  {
    Dragging = held;
    _position = pointer - _grab;
    Place();
  }

  public void Place()
  {
    if (!Visible)
      return;
    float width = _session.ViewWidth,
      height = _session.ViewHeight;
    float scale = Mathf.Min(_session.UiScale, Mathf.Min((width - 16) / Width, (height - 16) / (Height + 24)));
    float margin = 12 * scale;
    if (_placed)
      scale = Mathf.Min(scale, _placedScale);
    else if (_toolbar.Bounds.y > margin && _toolbar.Bounds.xMin < Width * scale + margin)
      scale = Mathf.Min(scale, Mathf.Max(.4f, (_toolbar.Bounds.y - 2 * margin) / (Height + 24)));
    Vector2 size = new(Width * scale, _panel.Size.y * scale);
    if (!_placed)
      _position = new Vector2(margin, margin);
    _position.x = Mathf.Clamp(_position.x, 0, Mathf.Max(0, width - size.x));
    _position.y = Mathf.Clamp(_position.y, 0, Mathf.Max(0, height - size.y));
    PopoverPlacement.PlaceScaled(Root, new Rect(_position, size), Width, _panel.Size.y);
  }

  private bool Over(string name, Vector2 screen)
  {
    RectTransform part = Find(Root, name);
    return part != null && PopoverPlacement.Contains(part, screen);
  }

  private static RectTransform Find(Transform under, string name)
  {
    if (under.name == name)
      return under as RectTransform;
    for (int i = 0; i < under.childCount; i++)
    {
      RectTransform found = Find(under.GetChild(i), name);
      if (found != null)
        return found;
    }
    return null;
  }
}
