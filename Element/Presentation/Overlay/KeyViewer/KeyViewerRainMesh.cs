using System;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.Ui.Widgets;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// Each note has just four corners, including its glow. All keys share one draw in layer order.
/// The shader reads their styles from a small float texture that changes only with the layout,
/// theme or scale. The normal and ghost bindings of a key occupy consecutive rows.
/// </summary>
internal sealed class KeyViewerRainMesh : IDisposable
{
  private const int Columns = 7;
  private static readonly int[] Indices = new int[KeyViewerNotes.Capacity * 6];
  private static readonly Color32[] White = new Color32[KeyViewerNotes.Capacity * 4];

  // Reserve once with the viewer, so a dense burst never grows or copies arrays during a song.
  private readonly KeyViewerNote[] _notes = new KeyViewerNote[KeyViewerNotes.Capacity];
  private readonly Vector3[] _positions = new Vector3[KeyViewerNotes.Capacity * 4];
  private readonly Vector4[] _uv = new Vector4[KeyViewerNotes.Capacity * 4];
  private Color[] _rows;
  private bool _dirty = true;
  private float _feather;
  private float _fadeTop,
    _fadeBottom;
  private bool _reverse;
  private KeyViewerNotePaint[] _paints;
  private KeyViewerTracks _tracks;

  static KeyViewerRainMesh()
  {
    for (int i = 0; i < KeyViewerNotes.Capacity; i++)
    {
      int p = i * 4,
        t = i * 6;
      Indices[t] = Indices[t + 3] = p;
      Indices[t + 1] = p + 2;
      Indices[t + 2] = Indices[t + 4] = p + 3;
      Indices[t + 5] = p + 1;
      White[p] = White[p + 1] = White[p + 2] = White[p + 3] = new Color32(255, 255, 255, 255);
    }
  }

  public KeyViewerRainMesh(Shader shader)
  {
    Material = new Material(shader) { name = "Key Viewer Rain", hideFlags = HideFlags.HideAndDontSave };
  }

  public Material Material { get; }
  public Texture2D Styles { get; private set; }
  public int Drawn { get; private set; }

  public void Configure(KeyViewerNotePaint[] paints, KeyViewerNoteSettings settings, float feather)
  {
    if (Styles == null || Styles.height != paints.Length)
    {
      UiFactory.Destroy(Styles);
      Styles = new Texture2D(Columns, paints.Length, TextureFormat.RGBAFloat, false, true)
      {
        name = "Key Viewer Rain Styles",
        filterMode = FilterMode.Point,
        wrapMode = TextureWrapMode.Clamp,
        hideFlags = HideFlags.HideAndDontSave,
      };
      _rows = new Color[Columns * paints.Length];
    }
    _paints = paints;
    _reverse = settings.Reverse;
    _feather = Mathf.Max(1e-3f, feather);
    float length = settings.TrackHeight;
    _fadeTop = Mathf.Min(length, settings.ActiveFadeTop);
    _fadeBottom = Mathf.Min(length, settings.ActiveFadeBottom);
    Color track = new(length, _fadeTop, _fadeBottom, _feather);
    for (int slot = 0; slot < paints.Length; slot++)
    {
      ref readonly KeyViewerNotePaint paint = ref paints[slot];
      int offset = Columns * slot;
      _rows[offset] = paint.Top;
      _rows[offset + 1] = paint.Bottom;
      _rows[offset + 2] = paint.GlowTop;
      _rows[offset + 3] = paint.GlowBottom;
      _rows[offset + 4] = paint.BorderColor;
      _rows[offset + 5] = new Color(paint.Radius, paint.Border, paint.Glow, (float)paint.Side);
      _rows[offset + 6] = track;
    }
    Styles.SetPixels(_rows);
    Styles.Apply(false, false);
    Invalidate();
  }

  public void Invalidate() => _dirty = true;

  // A full-length hold, a paused preview or a completely hidden track needs no canvas rebuild.
  public bool Update(IKeyViewerLive live, KeyViewerTab tab, KeyViewerTracks tracks)
  {
    int count = live.NoteCount;
    _tracks = tracks;
    bool changed = _dirty;
    int drawn = 0;
    for (int i = 0; i < count; i++)
    {
      KeyViewerNote note = live.Note(i);
      int key = note.Key;
      if ((uint)key >= (uint)tab.Keys.Count || tab.Keys[key].Hidden)
        continue;
      int slot = key * 2 + (note.Ghost ? 1 : 0);
      ref readonly KeyViewerNotePaint paint = ref _paints[slot];
      if (!paint.Visible)
        continue;
      KeyViewerTrack track = tracks.Track(key, note.Ghost);
      // The live source already clips both endpoints to the track.
      if (note.Near >= track.Length || track.Width <= 0)
        continue;
      ref KeyViewerNote previous = ref _notes[drawn];
      if (
        _dirty
        || drawn >= Drawn
        || previous.Key != key
        || previous.Ghost != note.Ghost
        || previous.Near != note.Near
        || previous.Far != note.Far
      )
      {
        previous = note;
        Put(drawn * 4, track, note, slot, Mathf.Max(paint.Glow, _feather));
        changed = true;
      }
      drawn++;
    }
    changed |= drawn != Drawn;
    Drawn = drawn;
    _dirty = false;
    return changed;
  }

  private void Put(int p, in KeyViewerTrack track, in KeyViewerNote note, int slot, float pad)
  {
    float lo = note.Near - pad,
      hi = note.Far + pad;
    float x = track.Width * .5f + pad,
      y = (hi - lo) * .5f;
    Vector2 a = track.At(lo),
      b = track.At(hi);
    float dx = -track.Along.y * x,
      dy = track.Along.x * x;
    _positions[p] = new Vector3(a.x - dx, dy - a.y);
    _positions[p + 1] = new Vector3(a.x + dx, -dy - a.y);
    _positions[p + 2] = new Vector3(b.x - dx, dy - b.y);
    _positions[p + 3] = new Vector3(b.x + dx, -dy - b.y);

    float row = (slot + .5f) / _paints.Length;
    float start = _reverse ? track.Length - lo : lo;
    float end = _reverse ? track.Length - hi : hi;
    _uv[p] = new Vector4(-x, -y, start, row);
    _uv[p + 1] = new Vector4(x, -y, start, row);
    _uv[p + 2] = new Vector4(-x, y, end, row);
    _uv[p + 3] = new Vector4(x, y, end, row);
  }

  public void Upload(Mesh mesh)
  {
    if (Drawn == 0)
      return;
    int vertices = Drawn * 4;
    mesh.SetVertices(_positions, 0, vertices);
    mesh.SetUVs(0, _uv, 0, vertices);
    mesh.SetColors(White, 0, vertices);
    mesh.SetTriangles(Indices, 0, Drawn * 6, 0);
  }

  // Native mod surfaces only need contours if a surface behind the viewer intersects these bounds.
  public LayoutBounds Bounds(in Matrix4x4 matrix, int width, int height)
  {
    float left = width,
      top = height,
      right = 0,
      bottom = 0;
    for (int p = 0; p < Drawn * 4; p++)
    {
      Vector3 point = matrix.MultiplyPoint3x4(_positions[p]);
      left = Mathf.Min(left, point.x);
      right = Mathf.Max(right, point.x);
      top = Mathf.Min(top, height - point.y);
      bottom = Mathf.Max(bottom, height - point.y);
    }
    int x = Mathf.Max(0, Mathf.FloorToInt(left)),
      y = Mathf.Max(0, Mathf.FloorToInt(top));
    int endX = Mathf.Min(width, Mathf.CeilToInt(right)),
      endY = Mathf.Min(height, Mathf.CeilToInt(bottom));
    return endX > x && endY > y ? new LayoutBounds(x, y, endX - x, endY - y) : default;
  }

  public void Trace(KeyViewerRainCover cover, in Matrix4x4 matrix, int height, ViewerCoverRuns runs)
  {
    for (int i = 0; i < Drawn; i++)
    {
      KeyViewerNote note = _notes[i];
      int slot = note.Key * 2 + (note.Ghost ? 1 : 0);
      cover.Add(
        _tracks.Track(note.Key, note.Ghost),
        _paints[slot],
        note,
        _reverse,
        _fadeTop,
        _fadeBottom,
        _feather,
        matrix,
        height,
        runs
      );
    }
  }

  public void Dispose()
  {
    UiFactory.Destroy(Material);
    UiFactory.Destroy(Styles);
  }
}
