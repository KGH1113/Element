using System.Collections.Generic;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Shape;
using UnityEngine;
using static Element.Presentation.Overlay.Elements.OverlayElementTarget;
using Point = System.Numerics.Vector2;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// Moving notes and graphs leave the keys, pictures and counts underneath them cached: each of the
/// three is traced again only when it changed itself.
/// </summary>
internal sealed class ViewerDrawingCover
{
  private readonly ShapeCover _shapes = new();
  private readonly ViewerCoverRuns _spots = new();
  private readonly ViewerCoverRuns _notes = new();
  private readonly KeyViewerRainCover _rain = new();
  private KeyViewerRainMesh _rainMesh;
  private Matrix4x4 _rainMatrix;
  private LayoutBounds _rainBounds;
  private readonly ViewerCoverRuns _graphs = new();
  private int _spotStamp = int.MinValue;
  private int _noteStamp = int.MinValue;
  private int _graphStamp = int.MinValue;

  public bool Bounds(KeyViewerDrawing drawing, int placement, out LayoutBounds bounds)
  {
    int width = Screen.width,
      height = Screen.height;
    int spots = drawing.SpotsVersion + placement;
    if (_spotStamp != spots || width != _spots.Right || height != _spots.Bottom)
    {
      _spots.Reset(0, 0, width, height);
      drawing.RasterizeSpots(_shapes, _spots);
      _spotStamp = spots;
    }
    int notes = drawing.NotesDrawnVersion + placement;
    if (_noteStamp != notes || width != _notes.Right || height != _notes.Bottom)
    {
      _notes.Reset(0, 0, width, height);
      _rainMesh = null;
      _rainBounds = default;
      var graphics = drawing.NotesGraphics;
      for (int i = 0; i < graphics.Count; i++)
      {
        KeyViewerNotesGraphic graphic = graphics[i];
        if (graphic.Drawn == 0)
          continue;
        Matrix4x4 matrix = graphic.rectTransform.localToWorldMatrix;
        if (graphic.Rain != null)
        {
          _rainMesh = graphic.Rain;
          _rainMatrix = matrix;
          _rainBounds = _rainMesh.Bounds(matrix, width, height);
        }
        else
          Trace(graphic.Notes, matrix, height, _notes);
      }
      _noteStamp = notes;
    }
    int graphStamp = drawing.GraphsCoverVersion + placement;
    if (_graphStamp != graphStamp || width != _graphs.Right || height != _graphs.Bottom)
    {
      _graphs.Reset(0, 0, width, height);
      // Only the graphs drawn now; a moving one is traced again by itself.
      for (int i = 0; i < drawing.StatCount; i++)
      {
        KeyViewerGraphGraphic graph = drawing.DrawnGraph(i);
        if (graph != null)
          Trace(graph.Mesh, graph.rectTransform.localToWorldMatrix, height, _graphs);
      }
      _graphStamp = graphStamp;
    }
    bool any = _spots.TryGetArea(out int x, out int y, out int right, out int bottom);
    any = Join(_notes, any, ref x, ref y, ref right, ref bottom);
    any = Join(_graphs, any, ref x, ref y, ref right, ref bottom);
    if (_rainBounds.Width > 0)
    {
      x = Mathf.Min(x, (int)_rainBounds.X);
      y = Mathf.Min(y, (int)_rainBounds.Y);
      right = Mathf.Max(right, (int)_rainBounds.Right);
      bottom = Mathf.Max(bottom, (int)_rainBounds.Bottom);
      any = true;
    }
    bounds = any ? new LayoutBounds(x, y, right - x, bottom - y) : default;
    return any;
  }

  private static bool Join(ViewerCoverRuns runs, bool any, ref int x, ref int y, ref int right, ref int bottom)
  {
    if (!runs.TryGetArea(out int rx, out int ry, out int rr, out int rb))
      return any;
    x = any ? Mathf.Min(x, rx) : rx;
    y = any ? Mathf.Min(y, ry) : ry;
    right = any ? Mathf.Max(right, rr) : rr;
    bottom = any ? Mathf.Max(bottom, rb) : rb;
    return true;
  }

  public void CopyTo(ViewerCoverRuns runs)
  {
    Copy(_spots, runs);
    Copy(_notes, runs);
    Copy(_graphs, runs);
    if (
      _rainMesh != null
      && ViewerCoverRule.Overlap(
        _rainBounds,
        new LayoutBounds(runs.Left, runs.Top, runs.Right - runs.Left, runs.Bottom - runs.Top)
      )
    )
      _rainMesh.Trace(_rain, _rainMatrix, _notes.Bottom, runs);
  }

  private static void Copy(ViewerCoverRuns source, ViewerCoverRuns runs)
  {
    for (int i = 0; i < source.Count; i++)
    {
      source.Run(i, out int row, out int start, out int end);
      runs.Add(row, start, end);
    }
  }

  internal static void Trace(KeyViewerNoteMesh mesh, Matrix4x4 matrix, int height, ViewerCoverRuns target)
  {
    // KeyViewerNoteMesh emits a grid, in row order. The two triangles of a
    // cell share a diagonal. Only cells straddling the alpha cut need it.
    var indices = mesh.Triangles;
    var vertices = mesh.Positions;
    var colors = mesh.Colors;
    for (int i = 0; i < indices.Count; i += 6)
    {
      int a = indices[i],
        b = indices[i + 1],
        c = b + 1,
        d = a + 1;
      int alpha = colors[a].a,
        beta = colors[b].a,
        gamma = colors[c].a,
        delta = colors[d].a;
      if (alpha <= 8 && beta <= 8 && gamma <= 8 && delta <= 8)
        continue;
      Point p = ToScreen(matrix, vertices[a], height);
      Point q = ToScreen(matrix, vertices[b], height);
      // Keep tilted cells triangulated. Rounding a longer tilted edge
      // can move a pixel center to the other side of the boundary.
      if (
        alpha > 8
        && beta > 8
        && gamma > 8
        && delta > 8
        && p.X == q.X
        && p.Y == ToScreen(matrix, vertices[d], height).Y
      )
      {
        // Combine adjoining opaque cells, stopping at the edge of this row.
        while (i + 6 < indices.Count && indices[i + 6] == d && colors[c + 1].a > 8 && colors[d + 1].a > 8)
        {
          i += 6;
          c++;
          d++;
        }
        target.FillQuad(p, q, ToScreen(matrix, vertices[c], height), ToScreen(matrix, vertices[d], height));
        continue;
      }
      Point r = ToScreen(matrix, vertices[c], height);
      Point s = ToScreen(matrix, vertices[d], height);
      if (alpha > 8 || beta > 8 || gamma > 8)
        TraceTriangle(p, q, r, alpha, beta, gamma, target);
      if (alpha > 8 || gamma > 8 || delta > 8)
        TraceTriangle(p, r, s, alpha, gamma, delta, target);
    }
  }

  internal static void Trace(KeyViewerGraphMesh mesh, Matrix4x4 matrix, int height, ViewerCoverRuns target) =>
    Trace(mesh.Positions, mesh.Colors, mesh.Triangles, matrix, height, target);

  // The same opacity cut as the notes: a corner under it leaves no cover. No texture is read.
  internal static void Trace(
    List<Vector3> positions,
    List<Color32> colors,
    List<int> indices,
    Matrix4x4 matrix,
    int height,
    ViewerCoverRuns target
  )
  {
    for (int i = 0; i < indices.Count; i += 3)
    {
      int a = indices[i],
        b = indices[i + 1],
        c = indices[i + 2];
      int alpha = colors[a].a,
        beta = colors[b].a,
        gamma = colors[c].a;
      if (alpha <= 8 && beta <= 8 && gamma <= 8)
        continue;
      Point p = ToScreen(matrix, positions[a], height);
      Point q = ToScreen(matrix, positions[b], height);
      Point r = ToScreen(matrix, positions[c], height);
      TraceTriangle(p, q, r, alpha, beta, gamma, target);
    }
  }

  private static void TraceTriangle(Point p, Point q, Point r, int alpha, int beta, int gamma, ViewerCoverRuns target)
  {
    if (alpha > 8 && beta > 8 && gamma > 8)
      target.FillQuad(p, q, r, r);
    else if ((beta > 8) == (gamma > 8))
      Clip(p, q, r, alpha, beta, gamma, target);
    else if ((alpha > 8) == (gamma > 8))
      Clip(q, r, p, beta, gamma, alpha, target);
    else
      Clip(r, p, q, gamma, alpha, beta, target);
  }

  // Only p is on the other side of the opacity threshold from q and r.
  private static void Clip(Point p, Point q, Point r, int a, int b, int c, ViewerCoverRuns target)
  {
    Point u = Point.Lerp(p, q, (8f - a) / (b - a));
    Point v = Point.Lerp(p, r, (8f - a) / (c - a));
    if (a > 8)
      target.FillQuad(p, u, v, v);
    else
      target.FillQuad(u, q, r, v);
  }
}
