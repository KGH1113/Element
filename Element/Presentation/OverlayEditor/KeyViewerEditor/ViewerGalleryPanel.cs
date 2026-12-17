using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Element.Application.KeyViewer;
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
  private readonly KeyViewerImport _import;
  private ViewerImportViewModel _preview;
  private Task<KeyViewerPreset> _reading;
  private readonly Action _changed;
  private readonly Action _renamed;
  private readonly ListMenu _menu = new("Viewer actions", ViewerActionsMenuView.Width, UiPalette.Popover);
  private readonly EditorDiscardAsk _delete;
  private ScreenPanel _panel;
  private ViewerGalleryViewModel _model;
  private ElementUI.ITextMeasurer _measure;
  private bool _refit;
  private RectTransform _more;
  private ScrollRect _scroll;
  private float _menuOffset;
  private string _reveal;

  public ViewerGalleryPanel(
    EditorFramePanel frame,
    KeyViewerSession session,
    Action changed,
    Action renamed,
    KeyViewerImport import
  )
  {
    _frame = frame;
    _session = session;
    _import = import;
    _changed = changed;
    _renamed = renamed;
    _delete = new(frame);
    _menu.Hidden = () =>
    {
      _more = null;
      _model.Actions.Value = "";
    };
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
    float room = Room(anchor) - ViewerGalleryViewModel.FootHeight;
    float list = ViewerGalleryViewModel.ListHeightFor(tabs.Count, room);
    _model = new(tabs, _session.Tab, list, Choose, More, Add, Rename, PickFile);
    _panel = new ScreenPanel("Viewer gallery", _frame.Frame, UiPalette.Popover, keyboard: false, radius: 12);
    ElementUI.IBackend backend = _frame.NewBackend();
    _measure = backend.Measurer;
    Vector2 size = _panel.Mount(backend, new ViewerGalleryView(_model), _model, ListWidth());
    _scroll = _panel.Root.GetComponentInChildren<ScrollRect>(true);
    _scroll.onValueChanged.AddListener(Scrolled);
    Place(anchor, size);
    Reveal(_session.Tab);
  }

  private const float Gap = 6;

  private float ListWidth() =>
    ViewerGalleryView.WidthFor(_model.Tabs, _measure, _frame.Width - PopoverPlacement.Margin * 2);

  private float Room(Rect anchor) => Mathf.Max(_frame.Height - anchor.yMax, anchor.y) - Gap - PopoverPlacement.Margin;

  private void Place(Rect anchor, Vector2 size) =>
    PopoverPlacement.Place(
      Root,
      PopoverPlacement.Under(anchor, anchor.x, size.x, size.y, Gap, _frame.Width, _frame.Height)
    );

  private void PickFile()
  {
    if (_import == null)
    {
      Preview(new KeyViewerPreset { Problem = KeyViewerPresetProblem.Dialog });
      return;
    }
    var pending = _import.Open(
      L("DM Note 또는 ElementNote 키뷰어 가져오기", "Import a DM Note or ElementNote key viewer")
    );
    if (pending == null)
      return;
    if (pending.IsCompleted)
      Preview(Result(pending));
    else
    {
      Preview(null);
      _reading = pending;
    }
  }

  private static KeyViewerPreset Result(Task<KeyViewerPreset> pending)
  {
    try
    {
      return pending.GetAwaiter().GetResult();
    }
    catch (Exception)
    {
      return new KeyViewerPreset { Problem = KeyViewerPresetProblem.Read };
    }
  }

  private void Preview(KeyViewerPreset preset)
  {
    Hide();
    Rect anchor = Bounds(Anchor);
    _preview = new ViewerImportViewModel(preset, Room(anchor), Open, Import);
    _panel = new ScreenPanel("Viewer import", _frame.Frame, UiPalette.Popover, keyboard: false, radius: 12);
    Vector2 size = _panel.Mount(_frame.NewBackend(), new ViewerImportView(_preview), _preview, ViewerImportView.Width);
    Place(anchor, size);
  }

  private void Import()
  {
    var preset = _preview?.Preset;
    if (preset == null)
      return;
    if (preset.Problem != KeyViewerPresetProblem.None)
    {
      PickFile();
      return;
    }
    var chosen = _preview.Chosen();
    if (chosen.Count == 0)
      return;
    bool complete = _session.Import(preset, chosen, _import.Images);
    Hide();
    _changed();
    _frame.ViewModel.Notice(
      complete
        ? L(
          $"키뷰어 {chosen.Count}개를 가져왔어요",
          chosen.Count == 1 ? "Imported 1 key viewer" : $"Imported {chosen.Count} key viewers"
        )
        : L(
          "키뷰어를 가져왔지만 일부 이미지를 저장하지 못했어요",
          "Imported key viewers. Some images could not be saved."
        ),
      !complete
    );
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
      _session.Add(_session.Tab?.Limb ?? KeyViewerLimb.Hand, ViewerGalleryView.NewTitle);
    else
      _session.Duplicate(source);
    _changed();
    Open();
    _model.Begin(_session.Tab);
  }

  private void Rename(KeyViewerTab tab, string name)
  {
    string previous = tab.Name;
    _session.Rename(tab, name);
    _refit |= tab.Name != previous;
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
    _more = anchor;
    _model.Actions.Value = tab.Id;
    Rect card = Bounds(anchor);
    float top = card.center.y - ViewerActionsMenuView.PaddingSize - ViewerActionsMenuView.RowHeight * .5f;
    PopoverPlacement.Place(
      _menu.Root,
      PopoverPlacement.Beside(Bounds(Root), top, _menu.Width, _menu.Height, Gap, _frame.Width, _frame.Height)
    );
  }

  // Never leave a menu beside a different layout after a wheel or trackpad gesture.
  private void Scrolled(Vector2 _)
  {
    if (_menu.Visible && Mathf.Abs(_scroll.content.anchoredPosition.y - _menuOffset) > .5f)
      _menu.Hide();
  }

  internal void Sync()
  {
    if (_reading?.IsCompleted == true)
      Preview(Result(_reading));
    // Wait for the inline field to close and keep the same list and scroll position.
    if (_refit && !Typing)
    {
      _refit = false;
      float width = ListWidth();
      if (!Mathf.Approximately(width, _panel.Size.x))
        Place(Bounds(Anchor), _panel.Refit(width));
    }
    _panel?.Sync();
    Follow();
  }

  public void Tick()
  {
    _delete.Tick();
    if (Asking || !Visible)
      return;
    Sync();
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
    // Closing the picker, cancelling the editor, or resizing detaches any pending read.
    _reading = null;
    _preview = null;
    _menu.Hide();
    _model?.End(false);
    if (_scroll != null)
      _scroll.onValueChanged.RemoveListener(Scrolled);
    _panel?.Dispose();
    _more = null;
    _panel = null;
    _model = null;
    _measure = null;
    _refit = false;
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
    else if (_preview != null)
      Open();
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
