using System;
using System.Collections.Generic;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// One key viewer, under a rect it is given:
/// its notes behind, then its keys, the ghost keys' looks, its stats and the
/// counts outside boxes. It is a canvas of its own, so the notes moving every
/// frame never make the rest of the overlay draw again.
///
/// Its <see cref="Root"/> is <see cref="Size"/> viewer units (1080p pixels)
/// with its pivot at the top left; whoever holds it places and scales it.
/// <see cref="Show"/> sets the viewer; <see cref="Tick"/> once a frame follows
/// what <see cref="IKeyViewerLive"/> says. Keys, counts and stats change only
/// when its revision moves; the notes' mesh is built only while there are notes.
/// </summary>
internal sealed class KeyViewerDrawing : IDisposable
{
  public IKeyViewerAxes Axes { get; set; }
  private readonly List<int> _animatedStats = new();
  private readonly OverlayFonts _fonts;
  private readonly OverlayImages _images;
  private readonly KeyViewerFontMaterials _materials = new();
  private readonly RectTransform _root;
  private readonly UnityEngine.Canvas _canvas;

  private readonly Shader _rainShader;
  private bool _rainStylesChanged;
  private bool _rainAntialiasing;

  // A single mesh for rain. The CPU fallback can spill into extra meshes.
  private readonly List<KeyViewerNotesGraphic> _noteGraphics = new();
  private int _noteGraphicsUsed;
  private KeyViewerNote[] _cpuNotes;
  private int _cpuCount = -1;

  // Every box in one parent, back to front by the viewer's draw order; the counts outside the boxes above them follow it too.
  private readonly RectTransform _boxesLayer,
    _countsLayer;
  private readonly List<KeyViewerLayer> _order = new();

  private readonly List<KeyViewerSpot> _keys = new();
  private readonly List<KeyViewerSpot> _ghosts = new();
  private readonly List<KeyViewerSpot> _stats = new();
  private KeyViewerNotePaint[] _paints = Array.Empty<KeyViewerNotePaint>();
  private int[] _statValues = Array.Empty<int>();
  private double[] _statChangedAt = Array.Empty<double>();

  private KeyViewerTab _tab;
  private KeyViewerNoteSettings _noteSettings;
  private KeyViewerNoteSettings _sharedNotes;
  private float _padding;
  private KeyViewerTracks _tracks;
  private int _revision = int.MinValue;
  private bool _bouncing;
  private bool _notesShown;
  private float _pixelsPerUnit;
  private UiLook _look;
  private int _fontsVersion = -1,
    _imagesVersion = -1;

  public KeyViewerDrawing(RectTransform parent, OverlayFonts fonts, OverlayImages images, Shader rainShader = null)
  {
    _rainShader = rainShader;
    _fonts = fonts;
    _images = images;
    GameObject root = new("Key Viewer", typeof(RectTransform));
    root.layer = parent != null ? parent.gameObject.layer : root.layer;
    _root = (RectTransform)root.transform;
    _root.SetParent(parent, false);
    _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
    _root.anchoredPosition = Vector2.zero;
    _canvas = root.AddComponent<UnityEngine.Canvas>();

    AddNoteGraphic();
    _boxesLayer = Layer("Boxes");
    _countsLayer = Layer("Counts Outside");
  }

  /// <summary>The viewer's rect: <see cref="Size"/> units, its pivot and anchors at the top left.</summary>
  public RectTransform Root => _root;

  /// <summary>The viewer's size in 1080p pixels, tracks and padding included.</summary>
  public Vector2 Size { get; private set; }

  /// <summary>Its keys' and stats' space; null before <see cref="Show"/>.</summary>
  public KeyViewerTracks Tracks => _tracks;

  /// <summary>How many notes the last frame drew.</summary>
  public int NotesDrawn
  {
    get
    {
      int drawn = 0;
      for (int i = 0; i < _noteGraphics.Count; i++)
        drawn += _noteGraphics[i].Drawn;
      return drawn;
    }
  }

  /// <summary>How many note meshes the viewer has made so far.</summary>
  public int NoteMeshes => _noteGraphics.Count;

  /// <summary>
  /// Draws <paramref name="tab"/>, its notes following <paramref name="notes"/>
  /// unless it keeps its own, with <paramref name="padding"/> around it. Call
  /// again whenever the viewer's settings change; null draws nothing.
  /// </summary>
  public void Show(KeyViewerTab tab, KeyViewerNoteSettings notes, float padding)
  {
    _animatedStats.Clear();
    _look = UiLook.Now;
    _tab = tab;
    notes ??= new KeyViewerNoteSettings();
    _sharedNotes = notes;
    _padding = padding;
    _noteSettings = tab?.NotesOr(notes) ?? notes;
    int keyCount = tab?.Keys.Count ?? 0,
      statCount = tab?.Stats.Count ?? 0;
    Measure();

    Fit(_keys, keyCount, _boxesLayer, _countsLayer, "Key ", _materials);
    Fit(_ghosts, keyCount, _boxesLayer, _countsLayer, "Ghost ", _materials);
    Fit(_stats, statCount, _boxesLayer, _countsLayer, "Stat ", _materials);
    Arrange();
    if (_paints.Length != keyCount * 2)
      _paints = new KeyViewerNotePaint[keyCount * 2];
    if (_statValues.Length != statCount)
    {
      _statValues = new int[statCount];
      _statChangedAt = new double[statCount];
    }
    for (int i = 0; i < statCount; i++)
    {
      _statValues[i] = int.MinValue;
      _statChangedAt[i] = -1;
    }

    for (int i = 0; i < keyCount; i++)
    {
      KeyViewerKey key = tab.Keys[i];
      Rect rect = Place(key.X, key.Y, key.Width, key.Height);
      string label = key.DisplayText.Length > 0 ? key.DisplayText : KeyViewerKeyNames.Display(key.Binding);
      _keys[i].Configure(key.Style, key.Counter, label, rect, key.Rotation, true, _fonts, _images);
      _keys[i].SetHidden(key.Hidden);
      _paints[2 * i] = new KeyViewerNotePaint(key.Note);
      KeyViewerGhost ghost = key.Ghost;
      bool hasGhost = ghost != null && ghost.IsActiveFor(key.Binding);
      if (hasGhost)
      {
        string ghostLabel = ghost.DisplayText.Length > 0 ? ghost.DisplayText : KeyViewerKeyNames.Display(ghost.Binding);
        _ghosts[i].Configure(ghost.Style, ghost.Counter, ghostLabel, rect, key.Rotation, true, _fonts, _images);
        _paints[2 * i + 1] = new KeyViewerNotePaint(ghost.Note);
      }
      else
        _paints[2 * i + 1] = default;
      _ghosts[i].SetHidden(true);
    }
    for (int i = 0; i < statCount; i++)
    {
      KeyViewerStat stat = tab.Stats[i];
      Rect rect = Place(stat.X, stat.Y, stat.Width, stat.Height);
      bool numeric = (stat.Visual?.Kind ?? KeyViewerVisualKind.Statistic) == KeyViewerVisualKind.Statistic;
      string label =
        !numeric ? string.Empty
        : !string.IsNullOrWhiteSpace(stat.Label) ? stat.Label.Trim()
        : KeyViewerKeyNames.Stat(stat.Kind);
      _stats[i].Configure(stat.Style, stat.Counter, label, rect, stat.Rotation, numeric, _fonts, _images);
      _stats[i].ConfigureVisual(stat, _previewGraphs);
      if (!stat.Hidden && (stat.Visual?.Kind is KeyViewerVisualKind.Graph or KeyViewerVisualKind.Knob))
        _animatedStats.Add(i);
      _stats[i].SetHidden(stat.Hidden);
    }
    _materials.FinishLayout();
    _rainStylesChanged = true;
    _pixelsPerUnit = 0;
    _revision = int.MinValue;
    _notesShown = true;
  }

  private void Measure()
  {
    _tracks = _tab != null ? KeyViewerTracks.Build(_tab, _sharedNotes, _padding, _tracks) : null;
    Size = _tracks?.Bounds.Size ?? Vector2.zero;
    _root.sizeDelta = Size;
    foreach (KeyViewerNotesGraphic graphic in _noteGraphics)
      graphic.rectTransform.sizeDelta = Size;
  }

  // Moving an edge key can move the viewer's origin under every other box.
  // Keep the current text, materials and graph meshes throughout the drag.
  internal void Reposition()
  {
    Measure();
    _noteGraphics[0].Rain?.Invalidate();
    _cpuCount = -1;
    for (int i = 0; i < _tab.Keys.Count; i++)
    {
      var key = _tab.Keys[i];
      Vector2 position = _tracks.Bounds.Place(key.X, key.Y);
      _keys[i].MoveTo(position);
      if (key.Ghost?.IsActiveFor(key.Binding) == true)
        _ghosts[i].MoveTo(position);
    }
    for (int i = 0; i < _tab.Stats.Count; i++)
    {
      var stat = _tab.Stats[i];
      _stats[i].MoveTo(_tracks.Bounds.Place(stat.X, stat.Y));
    }
    _spotsVersion++;
  }

  /// <summary>
  /// Follows <paramref name="live"/> for this frame. Cheap when nothing
  /// changed: the keys only look at the revision, and the notes draw only
  /// while there are some.
  /// </summary>
  public void Tick(IKeyViewerLive live)
  {
    if (_tab == null || live == null)
      return;
    double now = live.Now;
    FollowAssets();
    FollowScale();
    if (live.Revision != _revision)
    {
      _revision = live.Revision;
      _spotsVersion++;
      FollowState(live, now);
    }
    else if (_bouncing)
    {
      _spotsVersion++;
      Animate(now);
    }
    for (int n = 0; n < _animatedStats.Count; n++)
    {
      int i = _animatedStats[n];
      if (_stats[i].TickVisual(_tab.Stats[i], now, live.Stat(i), Axes))
        _spotsVersion++;
    }
    DrawNotes(live);
  }

  private bool _previewGraphs;

  /// <summary>
  /// Whether graph boxes show one fixed graph to style instead of the keys' numbers. Only the private canvas where a viewer is edited sets
  /// it; the overlay and the key test leave it off, so they always draw true input. Turning it on or off clears what the graphs remembered.
  /// </summary>
  public bool PreviewGraphs
  {
    get => _previewGraphs;
    set
    {
      if (_previewGraphs == value)
        return;
      _previewGraphs = value;
      for (int i = 0; i < _stats.Count; i++)
        _stats[i].SetGraphPreview(value);
    }
  }

  public void ResetHistory()
  {
    for (int i = 0; i < _animatedStats.Count; i++)
      _stats[_animatedStats[i]].ResetHistory();
  }

  private int _spotsVersion;
  internal int SpotsVersion => _spotsVersion + (_fonts?.Atlases.Version ?? 0);
  internal int CoverVersion => SpotsVersion + NotesDrawnVersion + GraphsChanged;

  private int _graphsChanged;
  private int _graphsDrawn;

  /// <summary>
  /// Moves on whenever a graph's mesh went to the renderer, or a graph came or went. Only the graphs'
  /// cover follows it: a moving graph never makes the keys and texts be traced again.
  /// </summary>
  internal int GraphsChanged
  {
    get
    {
      int drawn = 0;
      for (int i = 0; i < _stats.Count; i++)
        drawn += _stats[i].GraphDrawnVersion;
      // A graph that goes takes its count with it, so a sum alone could come back to an old number.
      if (drawn != _graphsDrawn)
      {
        _graphsDrawn = drawn;
        _graphsChanged++;
      }
      return _graphsChanged;
    }
  }

  /// <summary>What the graphs' cover depends on: their meshes and whether and where they are shown.</summary>
  internal int GraphsCoverVersion => _spotsVersion + GraphsChanged;

  /// <summary>How many stat boxes there are, for <see cref="DrawnGraph"/>.</summary>
  internal int StatCount => _stats.Count;

  /// <summary>The graph of stat box <paramref name="index"/> while it is drawn; null without one, off or hidden.</summary>
  internal KeyViewerGraphGraphic DrawnGraph(int index) => _stats[index].DrawnGraph;

  /// <summary>Moves on whenever any of the note meshes went to the renderer.</summary>
  internal int NotesDrawnVersion
  {
    get
    {
      int version = 0;
      for (int i = 0; i < _noteGraphics.Count; i++)
        version += _noteGraphics[i].DrawnVersion;
      return version;
    }
  }

  /// <summary>The note meshes, back to front; those past the ones in use are empty.</summary>
  internal IReadOnlyList<KeyViewerNotesGraphic> NotesGraphics => _noteGraphics;

  internal void RasterizeSpots(ShapeCover shapes, ViewerCoverRuns runs)
  {
    foreach (var spot in _keys)
      spot.Rasterize(shapes, runs);
    foreach (var spot in _ghosts)
      spot.Rasterize(shapes, runs);
    foreach (var spot in _stats)
      spot.Rasterize(shapes, runs);
  }

  public void Dispose()
  {
    if (_root != null)
      UiFactory.Destroy(_root.gameObject);
    _materials.Dispose();
  }

  private void FollowState(IKeyViewerLive live, double now)
  {
    _bouncing = false;
    int keyCount = _tab.Keys.Count;
    for (int i = 0; i < keyCount; i++)
    {
      KeyViewerKey key = _tab.Keys[i];
      bool hasGhost = key.Ghost != null && key.Ghost.IsActiveFor(key.Binding);
      // A key and its ghost share one box: the ghost's look shows only while the ghost is held and was
      // pressed after the key (or the key is up). Letting the ghost go gives the box back to its key.
      bool ownerDown = live.IsDown(i),
        ghostDown = live.GhostDown(i);
      bool ghostShown = hasGhost && ghostDown && (!ownerDown || live.ShowsGhost(i));
      KeyViewerSpot owner = _keys[i];
      owner.SetHidden(key.Hidden || ghostShown);
      owner.SetState(ownerDown, live.Count(i), live.CountedAt(i), now);
      _bouncing |= owner.Bouncing;
      if (!hasGhost)
        continue;
      KeyViewerSpot ghost = _ghosts[i];
      ghost.SetHidden(key.Hidden || !ghostShown);
      ghost.SetState(ghostDown, live.GhostCount(i), live.GhostCountedAt(i), now);
      _bouncing |= ghost.Bouncing;
    }
    for (int i = 0; i < _tab.Stats.Count; i++)
    {
      if (
        _tab.Stats[i].Visual?.Kind is KeyViewerVisualKind.Graph or KeyViewerVisualKind.Image or KeyViewerVisualKind.Knob
      )
        continue;
      // Show a stat as a whole number and bounce it whenever it changes.
      int value = (int)live.Stat(i);
      if (value != _statValues[i])
      {
        if (_statValues[i] != int.MinValue)
          _statChangedAt[i] = now;
        _statValues[i] = value;
      }
      _stats[i].SetState(false, value, _statChangedAt[i], now);
      _bouncing |= _stats[i].Bouncing;
    }
  }

  private void Animate(double now)
  {
    _bouncing = false;
    _bouncing |= Animate(_keys, now);
    _bouncing |= Animate(_ghosts, now);
    _bouncing |= Animate(_stats, now);
  }

  private static bool Animate(List<KeyViewerSpot> spots, double now)
  {
    bool any = false;
    for (int i = 0; i < spots.Count; i++)
      if (spots[i].Bouncing)
      {
        spots[i].Animate(now);
        any |= spots[i].Bouncing;
      }
    return any;
  }

  private void DrawNotes(IKeyViewerLive live)
  {
    int count = live.NoteCount;
    if (count == 0 && !_notesShown)
      return;
    // ADOFAI applies its sample count here even while the viewer is open.
    // The overlay canvas supplies its own one-pixel AA when multisampling is on.
    bool antialiasing = QualitySettings.antiAliasing > 1;
    if (_rainAntialiasing != antialiasing)
    {
      _rainAntialiasing = antialiasing;
      _rainStylesChanged = true;
    }
    float feather = antialiasing ? 1f / Mathf.Max(.01f, _pixelsPerUnit) : 0;
    KeyViewerNotesGraphic first = _noteGraphics[0];
    if (_rainStylesChanged)
    {
      first.Configure(_rainShader, _paints, _noteSettings, feather);
      if (first.Rain == null)
        _cpuNotes ??= new KeyViewerNote[KeyViewerNotes.Capacity];
      _cpuCount = -1;
      _rainStylesChanged = false;
    }

    _notesShown = count > 0;
    int used = 1;
    if (first.Rain != null)
    {
      if (first.Rain.Update(live, _tab, _tracks))
        first.Commit();
    }
    else
    {
      if (!ReadCpuNotes(live, count))
        return;
      used = DrawOnCpu(feather);
    }

    // Meshes that held notes last frame and none now are emptied once.
    for (int i = used; i < _noteGraphicsUsed; i++)
    {
      _noteGraphics[i].Notes.Clear();
      _noteGraphics[i].Commit();
    }
    _noteGraphicsUsed = used;
  }

  // Paused previews and full-length holds keep the current meshes. Store
  // just the visible notes; the fallback never allocates per moving note.
  private bool ReadCpuNotes(IKeyViewerLive live, int count)
  {
    int drawn = 0;
    bool changed = false;
    for (int i = 0; i < count; i++)
    {
      KeyViewerNote note = live.Note(i);
      int key = note.Key;
      if (
        (uint)key >= (uint)_tab.Keys.Count
        || _tab.Keys[key].Hidden
        || !_paints[2 * key + (note.Ghost ? 1 : 0)].Visible
      )
        continue;
      if (drawn >= _cpuCount || !_cpuNotes[drawn].SameAs(note))
      {
        _cpuNotes[drawn] = note;
        changed = true;
      }
      drawn++;
    }
    changed |= drawn != _cpuCount;
    _cpuCount = drawn;
    return changed;
  }

  private int DrawOnCpu(float feather)
  {
    int used = 0;
    KeyViewerNoteMesh mesh = _noteGraphics[0].Notes;
    mesh.Clear();
    float length = _noteSettings.TrackHeight;
    float fadeTop = Mathf.Min(_noteSettings.ActiveFadeTop, length),
      fadeBottom = Mathf.Min(_noteSettings.ActiveFadeBottom, length);
    for (int i = 0; i < _cpuCount; i++)
    {
      KeyViewerNote note = _cpuNotes[i];
      KeyViewerTrack track = _tracks.Track(note.Key, note.Ghost);
      KeyViewerNotePaint paint = _paints[2 * note.Key + (note.Ghost ? 1 : 0)];
      bool reverse = _noteSettings.Reverse;
      if (mesh.Add(track, paint, note.Near, note.Far, reverse, fadeTop, fadeBottom, feather))
        continue;
      // This mesh is full: the note starts the next one, made once and kept.
      _noteGraphics[used].Commit();
      used++;
      if (used == _noteGraphics.Count)
        AddNoteGraphic();
      mesh = _noteGraphics[used].Notes;
      mesh.Clear();
      mesh.Add(track, paint, note.Near, note.Far, reverse, fadeTop, fadeBottom, feather);
    }
    _noteGraphics[used].Commit();
    return used + 1;
  }

  // A mesh for notes, behind the keys and after the meshes before it.
  private void AddNoteGraphic()
  {
    GameObject notes = new("Notes " + _noteGraphics.Count, typeof(RectTransform));
    notes.layer = _root.gameObject.layer;
    notes.transform.SetParent(_root, false);
    notes.transform.SetSiblingIndex(_noteGraphics.Count);
    KeyViewerNotesGraphic graphic = notes.AddComponent<KeyViewerNotesGraphic>();
    graphic.raycastTarget = false;
    Corner(graphic.rectTransform);
    graphic.rectTransform.sizeDelta = Size;
    _noteGraphics.Add(graphic);
  }

  // Soft edges stay one screen pixel wide whatever the viewer's scale.
  private void FollowScale()
  {
    UnityEngine.Canvas top = _canvas.rootCanvas;
    float canvasScale = top != null && top != _canvas ? top.transform.lossyScale.x : 1;
    float factor = top != null ? top.scaleFactor : 1;
    float pixelsPerUnit = Mathf.Abs(_root.lossyScale.x) / Mathf.Max(1e-6f, Mathf.Abs(canvasScale)) * factor;
    if (pixelsPerUnit <= 0 || Mathf.Abs(pixelsPerUnit - _pixelsPerUnit) < _pixelsPerUnit * .01f)
      return;
    _spotsVersion++;
    _pixelsPerUnit = pixelsPerUnit;
    _rainStylesChanged = true;
    SetPixelsPerUnit(_keys, pixelsPerUnit);
    SetPixelsPerUnit(_ghosts, pixelsPerUnit);
    SetPixelsPerUnit(_stats, pixelsPerUnit);
    _notesShown = true;
  }

  // A picture finished reading, or a font came in: the boxes draw again.
  private void FollowAssets()
  {
    int fonts = _fonts?.Version ?? 0,
      images = _images?.Version ?? 0;
    bool lookChanged = !_look.IsCurrent;
    bool assetsChanged = fonts != _fontsVersion || images != _imagesVersion;
    if (!lookChanged && !assetsChanged)
      return;
    bool first = _fontsVersion < 0;
    _fontsVersion = fonts;
    _imagesVersion = images;
    if (!first && assetsChanged)
    {
      Show(_tab, _sharedNotes, _padding);
      return;
    }
    if (lookChanged)
      RefreshHighlight();
  }

  // Moving the global color slider must not measure the whole viewer again.
  private void RefreshHighlight()
  {
    _look = UiLook.Now;
    _rainStylesChanged = true;
    for (int i = 0; i < _tab.Keys.Count; i++)
    {
      var key = _tab.Keys[i];
      _keys[i].RefreshHighlight();
      _paints[2 * i] = new KeyViewerNotePaint(key.Note);
      if (key.Ghost?.IsActiveFor(key.Binding) != true)
        continue;
      _ghosts[i].RefreshHighlight();
      _paints[2 * i + 1] = new KeyViewerNotePaint(key.Ghost.Note);
    }
    for (int i = 0; i < _tab.Stats.Count; i++)
      _stats[i].RefreshHighlight(_tab.Stats[i]);
    _materials.FinishLayout();
  }

  private static void SetPixelsPerUnit(List<KeyViewerSpot> spots, float pixelsPerUnit)
  {
    foreach (KeyViewerSpot spot in spots)
      spot.SetPixelsPerUnit(pixelsPerUnit);
  }

  private Rect Place(float x, float y, float width, float height)
  {
    Vector2 place = _tracks.Bounds.Place(x, y);
    return new Rect(place.x, place.y, width, height);
  }

  private static void Fit(
    List<KeyViewerSpot> spots,
    int count,
    Transform layer,
    Transform counts,
    string name,
    KeyViewerFontMaterials materials
  )
  {
    while (spots.Count < count)
      spots.Add(new KeyViewerSpot(layer, counts, name + spots.Count, materials));
    while (spots.Count > count)
    {
      KeyViewerSpot last = spots[spots.Count - 1];
      spots.RemoveAt(spots.Count - 1);
      last.Destroy();
    }
  }

  // Puts the boxes, and their outside counts, in the viewer's draw order: each key then its ghost, stats between keys
  // where the tab says. Siblings are only moved when they are not already there.
  private void Arrange()
  {
    if (_tab == null)
      return;
    KeyViewerOrder.Read(_tab, _order);
    int box = 0,
      count = 0;
    for (int i = 0; i < _order.Count; i++)
    {
      KeyViewerLayer layer = _order[i];
      if (layer.Stat)
        Place(_stats[layer.Index], ref box, ref count);
      else
      {
        Place(_keys[layer.Index], ref box, ref count);
        Place(_ghosts[layer.Index], ref box, ref count);
      }
    }
  }

  private static void Place(KeyViewerSpot spot, ref int box, ref int count)
  {
    Move(spot.Object.transform, box++);
    Move(spot.CountObject.transform, count++);
  }

  private static void Move(Transform child, int index)
  {
    if (child.GetSiblingIndex() != index)
      child.SetSiblingIndex(index);
  }

  private RectTransform Layer(string name)
  {
    GameObject layer = new(name, typeof(RectTransform));
    layer.layer = _root.gameObject.layer;
    layer.transform.SetParent(_root, false);
    RectTransform rect = (RectTransform)layer.transform;
    Corner(rect);
    rect.sizeDelta = Vector2.zero;
    return rect;
  }

  private static void Corner(RectTransform rect)
  {
    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
    rect.anchoredPosition = Vector2.zero;
  }
}
