using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using UnityEngine.UI;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerGalleryPanel : IPopover, IDisposable
{
  private readonly EditorFramePanel _frame;
  private readonly KeyViewerSession _session;
  private readonly Action _changed;
  private readonly Action _renamed;
  private readonly ListMenu _menu = new("Viewer actions", 212, UiPalette.Bar);
  private readonly EditorDiscardAsk _delete;
  private ScreenPanel _panel;
  private ViewerGalleryViewModel _model;
  private RectTransform _more;
  private ScrollRect _scroll;
  private float _menuOffset;
  private string _reveal;

  public ViewerGalleryPanel(EditorFramePanel frame, KeyViewerSession session, Action changed, Action renamed)
  {
    _frame = frame;
    _session = session;
    _changed = changed;
    _renamed = renamed;
    _delete = new(frame);
  }

  public RectTransform Root => _panel?.Root;
  public bool Visible => _panel != null;
  public RectTransform Anchor => (RectTransform)_frame.Header.Control<Selectable>("Viewer chooser").transform;

  public bool Contains(Vector2 screen) =>
    Visible && (PopoverPlacement.Contains(Root, screen) || _menu.Contains(screen));

  public bool Typing => _model != null && _model.Editing.Value != "";
  public bool Asking => _delete.Holds;

  public void Show() => Open();

  // The list under the chooser, its left edge on the chooser's. Its rows scroll; the one being edited is brought into view.
  private void Open()
  {
    Hide();
    List<KeyViewerTab> tabs = _session.Working.Tabs.FindAll(t => t != null);
    Rect anchor = Bounds(Anchor);
    const float gap = 6;
    // The room the list may take beside the footer: under the chooser, or above it when that is more.
    float below = _frame.Height - anchor.yMax - gap - PopoverPlacement.Margin;
    float above = anchor.y - gap - PopoverPlacement.Margin;
    float room = Mathf.Max(below, above) - ViewerGalleryViewModel.FootHeight;
    float list = ViewerGalleryViewModel.ListHeightFor(tabs.Count, room);
    _model = new(tabs, _session.Tab, list, Choose, More, Add, Rename);
    _panel = new ScreenPanel("Viewer gallery", _frame.Frame, UiPalette.Popover, keyboard: false, radius: 12);
    Vector2 size = _panel.Mount(
      _frame.NewBackend(),
      new ViewerGalleryView(_model),
      _model,
      ViewerGalleryViewModel.Width
    );
    _scroll = _panel.Root.GetComponentInChildren<ScrollRect>(true);
    _scroll.onValueChanged.AddListener(Scrolled);
    PopoverPlacement.Place(
      Root,
      PopoverPlacement.Under(anchor, anchor.x, size.x, size.y, gap, _frame.Width, _frame.Height)
    );
    Reveal(_session.Tab);
  }

  // Brings a layout's row into view: now if the list is laid out, else on the next frame.
  private void Reveal(KeyViewerTab tab)
  {
    _reveal = tab?.Id;
    Follow();
  }

  private void Follow()
  {
    if (_reveal == null || _model == null || _scroll == null || _scroll.content == null || _scroll.viewport == null)
      return;
    float view = _scroll.viewport.rect.height,
      content = _scroll.content.sizeDelta.y;
    if (view <= 0 || content <= 0)
      return;
    int index = _model.Tabs.FindIndex(t => t.Id == _reveal);
    _reveal = null;
    if (index < 0)
      return;
    float room = Mathf.Max(0, content - view);
    float offset = Mathf.Clamp(_scroll.content.anchoredPosition.y, 0, room);
    float top = ViewerGalleryViewModel.RowTop(index),
      bottom = top + ViewerGalleryViewModel.RowHeight;
    float target = offset;
    if (top - ViewerGalleryViewModel.ListPadding < offset)
      target = top - ViewerGalleryViewModel.ListPadding;
    else if (bottom + ViewerGalleryViewModel.ListPadding > offset + view)
      target = bottom + ViewerGalleryViewModel.ListPadding - view;
    target = Mathf.Clamp(target, 0, room);
    if (Mathf.Approximately(target, offset))
      return;
    _scroll.velocity = Vector2.zero;
    _scroll.content.anchoredPosition = new Vector2(0, target);
  }

  private Rect Bounds(RectTransform anchor)
  {
    Vector3 topLeft = _frame.Frame.InverseTransformPoint(
      anchor.TransformPoint(anchor.rect.min.x, anchor.rect.max.y, 0)
    );
    return new Rect(topLeft.x, -topLeft.y, anchor.rect.width, anchor.rect.height);
  }

  private void Choose(KeyViewerTab tab)
  {
    Hide();
    _session.Choose(tab);
    _changed();
  }

  public void Add() => Create(null);

  public void Create(KeyViewerTab source)
  {
    if (source == null)
      _session.Add(_session.Tab?.Limb ?? KeyViewerLimb.Hand, L("새 배치", "New layout"));
    else
      _session.Duplicate(source);
    _changed();
    Open();
    _model.Begin(_session.Tab);
  }

  private void Rename(KeyViewerTab tab, string name)
  {
    _session.Rename(tab, name);
    _renamed();
  }

  private void More(KeyViewerTab tab)
  {
    RectTransform anchor = (RectTransform)_panel.Control<Selectable>("More " + tab.Id).transform;
    if (_menu.Visible && anchor == _more)
    {
      _menu.Hide();
      return;
    }
    _scroll.StopMovement();
    _menuOffset = _scroll.content.anchoredPosition.y;
    _more = anchor;
    bool used = _session.InUse(tab);
    _menu.Open(
      _frame.Frame,
      _frame.NewBackend(),
      ViewerActionsMenuView.Rows(
        () =>
        {
          _menu.Hide();
          _model.Begin(tab);
          Reveal(tab);
        },
        () => Create(tab),
        () =>
        {
          _session.ResetCounts(tab);
          _renamed();
          _frame.ViewModel.Notice(L("저장하면 누른 횟수가 0이 돼요", "Counts reset on save"), false);
          Hide();
        },
        () =>
        {
          Hide();
          _session.ResetLayout(tab);
          _changed();
        },
        used || _session.Working.Tabs.Count < 2
          ? null
          : () =>
          {
            _menu.Hide();
            _delete.Ask(
              () =>
              {
                Hide();
                _session.Delete(tab);
                _changed();
              },
              L($"‘{tab.Name}’ 키뷰어를 지울까요?", $"Delete “{tab.Name}”?"),
              L("지우기", "Delete"),
              L("취소", "Cancel")
            );
          },
        used
      ),
      null
    );
    Rect card = Bounds(anchor);
    PopoverPlacement.Place(
      _menu.Root,
      PopoverPlacement.Beside(Bounds(Root), card.y, _menu.Width, _menu.Height, 6, _frame.Width, _frame.Height)
    );
  }

  // Never leave a menu beside a different layout after a wheel or trackpad gesture.
  private void Scrolled(Vector2 _)
  {
    if (_menu.Visible && Mathf.Abs(_scroll.content.anchoredPosition.y - _menuOffset) > .5f)
      _menu.Hide();
  }

  public void Tick()
  {
    _delete.Tick();
    if (Asking || !Visible)
      return;
    _panel.Sync();
    Follow();
    if (!Input.GetMouseButtonDown(0))
      return;
    Vector2 point = Input.mousePosition;
    if (_menu.Visible && !_menu.Contains(point) && !PopoverPlacement.Contains(_more, point))
      _menu.Hide();
    if (!Contains(point) && !PopoverPlacement.Contains(Anchor, point))
      Hide();
  }

  public void Hide()
  {
    _menu.Hide();
    _model?.End(false);
    if (_scroll != null)
      _scroll.onValueChanged.RemoveListener(Scrolled);
    _panel?.Dispose();
    _more = null;
    _panel = null;
    _model = null;
    _scroll = null;
    _reveal = null;
  }

  public bool Escape()
  {
    if (_delete.Open)
      _delete.Close();
    else if (Typing)
      _model.End(true);
    else if (_menu.Visible)
      _menu.Hide();
    else if (Visible)
      Hide();
    else
      return false;
    return true;
  }

  public void Dispose()
  {
    _delete.Dispose();
    Hide();
  }
}
