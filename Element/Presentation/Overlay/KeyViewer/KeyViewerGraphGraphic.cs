using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// A stat's graph, drawn as one mesh that fills this graphic's rect and is cut
/// to the stat box's rounded corners inside its border. Parent it where the
/// box's picture goes, between the box and its text: it takes no clicks. The
/// owner calls <see cref="Configure"/> when the stat changes and
/// <see cref="Tick"/> with the play time and the stat's number as often as
/// it likes; the mesh is only rebuilt when a new sample came in or something
/// the graph looks like changed. Unless the stat is a graph box
/// (<see cref="KeyViewerVisualKind.Graph"/>) the graphic draws nothing and ignores <see cref="Tick"/>.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class KeyViewerGraphGraphic : MaskableGraphic
{
  private static readonly KeyViewerKeyStyle FallbackStyle = new();

  private readonly KeyViewerGraphHistory _history;
  private readonly KeyViewerGraphMotion _motion;
  private readonly KeyViewerGraphMesh _mesh = new();
  private KeyViewerStatKind _kind;
  private bool _configured;
  private bool _on;
  private bool _animated = true;
  private bool _preview;
  private bool _bars;
  private bool _average;
  private Color _color = KeyViewerGraph.DefaultColor;
  private float _radius;
  private double _now;

  public KeyViewerGraphGraphic()
  {
    _history = new KeyViewerGraphHistory();
    _motion = new KeyViewerGraphMotion(_history);
  }

  /// <summary>Counts up each time the mesh goes to the renderer.</summary>
  public int DrawnVersion { get; private set; }

  /// <summary>What the graph remembers now; for checking it.</summary>
  internal KeyViewerGraphHistory History => _history;

  /// <summary>The mesh last sent to the renderer, for tracing where it covers the screen; empty while the graphic is off.</summary>
  internal KeyViewerGraphMesh Mesh => _mesh;

  /// <summary>The numbers drawn now: the history's, on their way to it for 150 ms after each sample.</summary>
  internal KeyViewerGraphMotion Motion => _motion;

  /// <summary>
  /// Draws <see cref="KeyViewerGraphPreview"/>'s fixed numbers in place of the keys' own, for styling in the private canvas:
  /// samples are ignored meanwhile, and what it remembered before or while is cleared when this changes, so none shows after.
  /// </summary>
  internal void SetPreview(bool preview)
  {
    if (_preview == preview)
      return;
    _preview = preview;
    _history.Reset();
    _motion.Snap();
    SetVerticesDirty();
  }

  /// <summary>
  /// Follows the stat's graph, kind and box. A different kind of number
  /// starts the graph over; a different speed keeps the newest samples.
  /// Cheap to call every layout pass: nothing is rebuilt unless something changed.
  /// </summary>
  public void Configure(KeyViewerStat stat)
  {
    if (raycastTarget)
      raycastTarget = false;
    KeyViewerGraph graph = stat?.Graph;
    bool on = graph != null && stat.Visual?.Kind == KeyViewerVisualKind.Graph;
    _on = on;
    if (enabled != on)
      enabled = on;
    if (!on)
      return;

    if (_configured && stat.Kind != _kind)
      ResetHistory();
    _kind = stat.Kind;
    _configured = true;

    // Raw samples when it does not glide; what it remembers is kept either way.
    bool changed = false;
    if (graph.Animated != _animated)
    {
      _animated = graph.Animated;
      changed = !_animated && _motion.Snap();
    }
    int version = _history.Version;
    _history.Resize(graph.Speed);
    // A new length keeps the look and glides to the new samples.
    if (version != _history.Version)
      changed |= _animated ? _motion.Retarget(_now) : _motion.Snap();

    // The picture inside the border: a corner is as round as the box's, less the border.
    KeyViewerKeyStyle style = stat.Style ?? FallbackStyle;
    float border = Mathf.Clamp(style.BorderWidth, 0, Mathf.Min(stat.Width, stat.Height) * .5f);
    float radius = Mathf.Max(0, style.Radius - border);
    Color paint = graph.Color.Resolve(UiTheme.Accent);
    if (radius != _radius || graph.Bars != _bars || graph.ShowAverage != _average || !KeyViewerCopy.Same(_color, paint))
    {
      _radius = radius;
      _bars = graph.Bars;
      _average = graph.ShowAverage;
      _color = paint;
      changed = true;
    }
    if (changed)
      SetVerticesDirty();
  }

  /// <summary>
  /// Gives the graph the stat's number at play time <paramref name="now"/>
  /// (seconds). The play time alone decides the samples and how far each move has gone: a seek
  /// back starts the graph over, a jump forward past what it remembers empties it, and a time that
  /// is not a number is ignored. The mesh is only rebuilt when something drawn changes, so a graph
  /// that has settled costs nothing until the next sample that differs. Keep calling every frame:
  /// a move only goes on while the play time does.
  /// </summary>
  public void Tick(double now, double value)
  {
    if (!_on || _preview || double.IsNaN(now) || double.IsInfinity(now))
      return;
    int resets = _history.Resets;
    // Finish this frame of the previous glide first. At 20 fps every frame can
    // carry a new sample, so retargeting first would keep resetting the start.
    bool changed = _motion.Advance(now);
    if (_history.Tick(now, value))
    {
      _now = now;
      changed |= _history.Resets != resets || !_animated ? _motion.Snap() : _motion.Retarget(now);
    }
    if (changed)
      SetVerticesDirty();
  }

  /// <summary>Forgets every sample, the biggest number and the average, and draws the empty graph at once.</summary>
  public void ResetHistory()
  {
    _history.Reset();
    _motion.Snap();
    SetVerticesDirty();
  }

  protected override void Awake()
  {
    base.Awake();
    raycastTarget = false;
    // Nothing shows until a stat with a graph switched on configures it (it may have already, before waking).
    enabled = _on;
  }

  protected override void OnDisable()
  {
    base.OnDisable();
    // What a graphic that is off last drew covers nothing.
    _mesh.Clear();
  }

  protected override void UpdateGeometry()
  {
    _mesh.Build(
      _preview ? KeyViewerGraphPreview.Samples : _motion,
      rectTransform.rect,
      _radius,
      _bars,
      _average,
      _color
    );
    Mesh mesh = workerMesh;
    mesh.Clear();
    mesh.SetVertices(_mesh.Positions);
    mesh.SetColors(_mesh.Colors);
    mesh.SetTriangles(_mesh.Triangles, 0);
    canvasRenderer.SetMesh(mesh);
    DrawnVersion++;
  }

  protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();
}
