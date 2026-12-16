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
  private const float Width = 404;
  private readonly EditorFramePanel _frame;
  private readonly KeyViewerSession _session;
  private readonly Action _changed;
  private readonly Action _renamed;
  private readonly ListMenu _menu = new("Viewer actions", 212, UiPalette.Bar);
  private readonly EditorDiscardAsk _delete;
  private ScreenPanel _panel;
  private ViewerGalleryViewModel _model;
  private RectTransform _more;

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

  public void Show() => OpenPage(-1);

  private void OpenPage(int page)
  {
    Hide();
    List<KeyViewerTab> tabs = _session.Working.Tabs.FindAll(t => t != null);
    if (page < 0)
      page = Math.Max(0, tabs.IndexOf(_session.Tab)) / ViewerGalleryViewModel.PageSize;
    _model = new(tabs, _session.Tab, page, Choose, More, Add, OpenPage, Rename);
    _panel = new ScreenPanel("Viewer gallery", _frame.Frame, UiPalette.Popover, keyboard: false, radius: 12);
    Vector2 size = _panel.Mount(_frame.NewBackend(), new ViewerGalleryView(_model), _model, Width);
    Rect anchor = Bounds(Anchor);
    PopoverPlacement.Place(
      Root,
      PopoverPlacement.Under(anchor, anchor.x, size.x, size.y, 6, _frame.Width, _frame.Height)
    );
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
      _session.Add(KeyViewerLimb.Hand, L("새 키뷰어", "New viewer"));
    else
      _session.Duplicate(source);
    _changed();
    OpenPage(-1);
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

  public void Tick()
  {
    _delete.Tick();
    if (Asking || !Visible)
      return;
    _panel.Sync();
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
    _panel?.Dispose();
    _panel = null;
    _model = null;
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
