using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// The property column as the key viewer editor mounts it
/// (<see cref="IKeyViewerColumn"/>): the column's rows and pages
/// (<see cref="KeyViewerColumnPanel"/>) in the place the screen keeps for
/// them, reading the screen's viewer and pick, and handing edits back to it.
/// An edit that keeps the pick only reads the rows again; a new pick, another
/// viewer or undo also closes an open tool, which showed the old value.
/// </summary>
internal sealed class KeyViewerColumn : IKeyViewerColumn, IKeyViewerColumnContext, IKeyViewerColumnActions
{
  private readonly KeyViewerColumnServices _services;
  private readonly List<int> _shownKeys = new(),
    _shownStats = new();
  private IKeyViewerEditorContext _context;
  private IKeyViewerEditorActions _actions;
  private KeyViewerColumnPanel _panel;
  private CanvasGroup _group;
  private KeyViewerSettings _alone;
  private KeyViewerTab _shownTab;

  public KeyViewerColumn(KeyViewerColumnServices services) => _services = services ?? new();

  /// <summary>The column's panel, for checks; null before <see cref="Build"/>.</summary>
  internal KeyViewerColumnPanel Panel => _panel;

  public void Build(RectTransform area, IKeyViewerEditorContext context, IKeyViewerEditorActions actions)
  {
    _context = context;
    _actions = actions;
    EditorFramePanel frame = context.Frame;
    // The rows stand on the editor's dim, as the other editors' columns do: the place keeps no box of its own.
    if (area.TryGetComponent(out Graphic fill))
      fill.enabled = false;
    Rect place = PlaceIn(frame.Frame, area);
    Remember();
    _panel = new KeyViewerColumnPanel(
      frame.Frame,
      place,
      frame.NewBackend,
      text => Measure(frame, text),
      this,
      this,
      _services.Axes
    );
    if (!_panel.Root.TryGetComponent(out _group))
      _group = _panel.Root.gameObject.AddComponent<CanvasGroup>();
  }

  public void Refresh(bool restored)
  {
    if (_panel == null)
      return;
    if (restored || Moved())
    {
      Remember();
      _panel.Refresh();
    }
    else
      _panel.ViewModel.Edit.Load();
  }

  public void SetTesting(bool active)
  {
    if (active)
      _panel.Refresh();
    _group.interactable = !active;
    _group.blocksRaycasts = !active;
    _group.alpha = active ? .45f : 1;
  }

  public void Tick() => _panel?.Tick();

  public bool Typing => _panel != null && _panel.Typing;

  public bool Escape() => _panel != null && _panel.Escape();

  public void Dispose()
  {
    _panel?.Dispose();
    _panel = null;
  }

  // Whether another viewer or another pick is shown than the rows were made for.
  private bool Moved() =>
    _context.Tab != _shownTab || !Same(_context.Keys, _shownKeys) || !Same(_context.Stats, _shownStats);

  private void Remember()
  {
    _shownTab = _context.Tab;
    _shownKeys.Clear();
    _shownStats.Clear();
    if (_context.Keys != null)
      _shownKeys.AddRange(_context.Keys);
    if (_context.Stats != null)
      _shownStats.AddRange(_context.Stats);
  }

  private static bool Same(IReadOnlyList<int> now, List<int> shown)
  {
    int count = now?.Count ?? 0;
    if (count != shown.Count)
      return false;
    for (int i = 0; i < count; i++)
      if (now[i] != shown[i])
        return false;
    return true;
  }

  // Where the screen's place for the column is, in the controls' units from their top left, whatever the canvas draws through.
  private static Rect PlaceIn(RectTransform controls, RectTransform area)
  {
    Vector3[] corners = new Vector3[4];
    area.GetWorldCorners(corners);
    Vector3 low = controls.InverseTransformPoint(corners[0]),
      high = controls.InverseTransformPoint(corners[2]);
    Rect bounds = controls.rect;
    return Rect.MinMaxRect(low.x - bounds.xMin, bounds.yMax - high.y, high.x - bounds.xMin, bounds.yMax - low.y);
  }

  // How wide words are in the column's rows.
  private static float Measure(EditorFramePanel frame, string text)
  {
    TMPro.TextMeshProUGUI measure = frame.Measure;
    float size = measure.fontSize;
    measure.fontSize = 13;
    float width = Mathf.Ceil(measure.GetPreferredValues(text ?? "").x);
    measure.fontSize = size;
    return width;
  }

  // ---- What the column reads ----

  KeyViewerTab IKeyViewerColumnContext.Tab => _context.Tab;

  Vector2 IKeyViewerColumnContext.PlaceNew(float width, float height) => _context.PlaceNew(width, height);

  KeyViewerSettings IKeyViewerColumnContext.Viewers =>
    _services.Viewers?.Invoke() ?? (_alone ??= new KeyViewerSettings { Notes = _context.Notes });

  KeyViewerColumnSelection IKeyViewerColumnContext.Selection => new(_context.Keys, _context.Stats);

  int IKeyViewerColumnContext.CountOf(int key) => _services.CountOf?.Invoke(key) ?? 0;

  string IKeyViewerColumnContext.BindingOf(KeyCode key) =>
    _services.BindingOf?.Invoke(key) ?? key.ToString().ToUpperInvariant();

  OverlayFonts IKeyViewerColumnContext.Fonts => _services.Fonts?.Invoke();

  OverlayImages IKeyViewerColumnContext.Images => _services.Images;

  bool IKeyViewerColumnContext.ReduceMotion => _services.ReduceMotion?.Invoke() ?? false;

  // ---- What it asks ----

  void IKeyViewerColumnActions.Edited(object mergeKey) => _actions.Edited(mergeKey);

  void IKeyViewerColumnActions.ShowPressed(int key, bool pressed) => _actions.ShowPressed(key, pressed);

  void IKeyViewerColumnActions.SetCount(int key, int count) => _services.SetCount?.Invoke(key, count);

  void IKeyViewerColumnActions.Added(KeyViewerColumnSelection added) => _actions.Select(added.Keys, added.Stats);
}
