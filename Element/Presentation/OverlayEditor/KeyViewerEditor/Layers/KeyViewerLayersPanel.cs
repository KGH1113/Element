using System;
using System.Collections.Generic;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>
/// The key viewer editor's Elements list, in the place the screen keeps for
/// it (<paramref name="area"/>: flush left under the header, beside the
/// canvas): a dark panel with the heading, a row for each box of the viewer
/// (what <see cref="KeyViewerLayersView"/> draws) and duplicate and delete at
/// the bottom. It follows the screen's viewer and pick, and hands every change
/// back through its actions, so each is a step to undo. <see cref="Refresh"/>
/// is cheap to call on every edit: it only touches what changed and keeps the
/// list where it was scrolled. Nothing here allocates while idle.
/// </summary>
internal sealed class KeyViewerLayersPanel : IDisposable
{
  /// <summary>The panel's width.</summary>
  public const float Width = 212;

  private static readonly Color Fill = new Color32(20, 20, 22, 255);

  private readonly RectTransform _area;
  private readonly IKeyViewerEditorContext _context;
  private readonly KeyViewerLayersViewModel _list;
  private readonly Dictionary<string, RectTransform> _rows = new();
  private readonly Vector3[] _corners = new Vector3[4];
  private ScreenPanel _panel;
  private CanvasGroup _group;
  private ScrollRect _scroll;
  private Rect _placed;
  private int _themeVersion = -1;
  private bool _testing;

  public KeyViewerLayersPanel(RectTransform area, IKeyViewerEditorContext context, IKeyViewerEditorActions actions)
  {
    _area = area;
    _context = context;
    _list = new KeyViewerLayersViewModel(context, actions);
    _list.ScrollEnd = ScrollToEnd;
    Mount();
    Refresh(true);
  }

  /// <summary>What the list shows, for checks.</summary>
  internal KeyViewerLayersViewModel List => _list;

  /// <summary>The panel; null once disposed.</summary>
  internal RectTransform Root => _panel?.Root;

  /// <summary>The control named <paramref name="name"/> (such as <c>"Layer row k:ID"</c>, <c>"Layers delete"</c>), or null while it isn't made.</summary>
  internal T Control<T>(string name)
    where T : Selectable => _panel?.Control<T>(name);

  /// <summary>
  /// The viewer, its pick or its settings changed (an edit, undo, redo, a
  /// drag): the rows follow. Only what differs is touched.
  /// </summary>
  public void Refresh(bool restored) => _list.Refresh(restored);

  /// <summary>While the editor tests the viewer the list shows quietly and takes no input.</summary>
  public void SetTesting(bool testing)
  {
    _testing = testing;
    _list.Testing = testing;
    ApplyTesting();
  }

  /// <summary>Once a frame: the panel follows its place, the accent and the scroll.</summary>
  public void Tick()
  {
    if (_panel == null)
      return;
    // The highlight is drawn in the color the list was mounted in.
    if (_themeVersion != UiTheme.Version && !ElementUI.DragSession.Active)
    {
      Mount();
      return;
    }
    Rect place = Place();
    if (!Mathf.Approximately(place.width, _placed.width) || !Mathf.Approximately(place.height, _placed.height))
    {
      Mount();
      return;
    }
    if (place != _placed)
      Move(place);
    _panel.Sync();
    Follow();
  }

  public void Dispose()
  {
    _rows.Clear();
    _panel?.Dispose();
    _panel = null;
    _scroll = null;
    _list.Dispose();
  }

  // ---- Mounting ----

  private void Mount()
  {
    _panel?.Dispose();
    _scroll = null;
    _rows.Clear();
    _themeVersion = UiTheme.Version;
    EditorFramePanel frame = _context.Frame;
    _placed = Place();
    _panel = new ScreenPanel("Elements layers", frame.Frame, Fill, keyboard: false, radius: 0);
    Move(_placed);
    _group = _panel.Root.gameObject.AddComponent<CanvasGroup>();
    _panel.Mount(
      frame.NewBackend(),
      new KeyViewerLayersView(_list, _placed.width, _placed.height, Track, new KeyViewerLayerDrop(_list, _rows)),
      null,
      _placed.width
    );
    ApplyTesting();
    _scroll = _panel.Root.GetComponentInChildren<ScrollRect>(true);
    // The rows were made again: anything picked is shown where it is.
    _list.RevealRow = -1;
    _list.SetBelow(0);
  }

  private void ApplyTesting()
  {
    if (_group == null)
      return;
    _group.interactable = !_testing;
    _group.blocksRaycasts = !_testing;
    _group.alpha = _testing ? .45f : 1;
  }

  // Where the screen's place for the list is, in the controls' units from their top left.
  private Rect Place()
  {
    RectTransform controls = _context.Frame.Frame;
    _area.GetWorldCorners(_corners);
    Vector3 low = controls.InverseTransformPoint(_corners[0]),
      high = controls.InverseTransformPoint(_corners[2]);
    Rect bounds = controls.rect;
    return Rect.MinMaxRect(
      Mathf.Round(low.x - bounds.xMin),
      Mathf.Round(bounds.yMax - high.y),
      Mathf.Round(high.x - bounds.xMin),
      Mathf.Round(bounds.yMax - low.y)
    );
  }

  private void Move(Rect place)
  {
    _placed = place;
    _panel.Root.anchoredPosition = new Vector2(place.x, -place.y);
  }

  // Rows kept by their key while they show, for the pointer of a carried row.
  private IDisposable Track(string key, RectTransform row)
  {
    _rows[key] = row;
    return new Untrack(_rows, key, row);
  }

  // ---- Scroll ----

  // The count of rows scrolled out under the foot, and a row picked elsewhere brought into view.
  private void Follow()
  {
    if (_scroll == null || _scroll.content == null || _scroll.viewport == null)
      return;
    float stride = KeyViewerLayersViewModel.RowHeight + KeyViewerLayersViewModel.RowGap;
    float view = _scroll.viewport.rect.height;
    float content = _scroll.content.sizeDelta.y;
    float room = Mathf.Max(0, content - view);
    float offset = Mathf.Clamp(_scroll.content.anchoredPosition.y, 0, room);
    int row = _list.RevealRow;
    if (row >= 0 && content > 0)
    {
      _list.RevealRow = -1;
      float top = row * stride,
        bottom = top + KeyViewerLayersViewModel.RowHeight;
      float target = offset;
      if (top < offset)
        target = top;
      else if (bottom > offset + view - 8)
        target = bottom - view + 8;
      target = Mathf.Clamp(target, 0, room);
      if (!Mathf.Approximately(target, offset))
      {
        _scroll.velocity = Vector2.zero;
        _scroll.content.anchoredPosition = new Vector2(0, target);
        offset = target;
      }
    }
    float hidden = content - 4 - view - offset;
    _list.SetBelow(hidden > .5f ? Mathf.CeilToInt((hidden - .5f) / stride) : 0);
  }

  private void ScrollToEnd()
  {
    if (_scroll == null)
      return;
    float room = Mathf.Max(0, _scroll.content.sizeDelta.y - _scroll.viewport.rect.height);
    _scroll.velocity = Vector2.zero;
    _scroll.content.anchoredPosition = new Vector2(0, room);
  }

  private sealed class Untrack : IDisposable
  {
    private readonly Dictionary<string, RectTransform> _rows;
    private readonly string _key;
    private readonly RectTransform _row;

    public Untrack(Dictionary<string, RectTransform> rows, string key, RectTransform row)
    {
      _rows = rows;
      _key = key;
      _row = row;
    }

    public void Dispose()
    {
      if (_rows.TryGetValue(_key, out RectTransform row) && row == _row)
        _rows.Remove(_key);
    }
  }
}
