using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Shape;
using UnityEngine;
using static Element.Presentation.Overlay.Elements.OverlayElementTarget;
using Point = System.Numerics.Vector2;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>Moving notes leave the keys, pictures and counts underneath them cached.</summary>
internal sealed class ViewerDrawingCover
{
  private readonly ShapeCover _shapes = new();
  private readonly ViewerCoverRuns _spots = new();
  private readonly ViewerCoverRuns _notes = new();
  private int _spotStamp = int.MinValue;
  private int _noteStamp = int.MinValue;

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
      // Notes past ElementNote's one-mesh size spread over several meshes.
      var graphics = drawing.NotesGraphics;
      for (int i = 0; i < graphics.Count; i++)
        Trace(graphics[i].Notes, graphics[i].rectTransform.localToWorldMatrix, height);
      _noteStamp = notes;
    }
    bool any = _spots.TryGetArea(out int x, out int y, out int right, out int bottom);
    if (_notes.TryGetArea(out int nx, out int ny, out int nr, out int nb))
    {
      x = any ? Mathf.Min(x, nx) : nx;
      y = any ? Mathf.Min(y, ny) : ny;
      right = any ? Mathf.Max(right, nr) : nr;
      bottom = any ? Mathf.Max(bottom, nb) : nb;
      any = true;
    }
    bounds = any ? new LayoutBounds(x, y, right - x, bottom - y) : default;
    return any;
  }

  public void CopyTo(ViewerCoverRuns runs)
  {
    Copy(_spots, runs);
    Copy(_notes, runs);
  }

  private static void Copy(ViewerCoverRuns source, ViewerCoverRuns runs)
  {
    for (int i = 0; i < source.Count; i++)
    {
      source.Run(i, out int row, out int start, out int end);
      runs.Add(row, start, end);
    }
  }

  private void Trace(KeyViewerNoteMesh mesh, Matrix4x4 matrix, int height)
  {
    var indices = mesh.Triangles;
    for (int i = 0; i < indices.Count; i += 3)
    {
      int a = indices[i],
        b = indices[i + 1],
        c = indices[i + 2];
      int alpha = mesh.Colors[a].a,
        beta = mesh.Colors[b].a,
        gamma = mesh.Colors[c].a;
      if (alpha <= 8 && beta <= 8 && gamma <= 8)
        continue;
      Point p = ToScreen(matrix, mesh.Positions[a], height);
      Point q = ToScreen(matrix, mesh.Positions[b], height);
      Point r = ToScreen(matrix, mesh.Positions[c], height);
      if (alpha > 8 && beta > 8 && gamma > 8)
        _notes.FillQuad(p, q, r, r);
      else if ((beta > 8) == (gamma > 8))
        Clip(p, q, r, alpha, beta, gamma);
      else if ((alpha > 8) == (gamma > 8))
        Clip(q, r, p, beta, gamma, alpha);
      else
        Clip(r, p, q, gamma, alpha, beta);
    }
  }

  // Only p is on the other side of the opacity threshold from q and r.
  private void Clip(Point p, Point q, Point r, int a, int b, int c)
  {
    Point u = Point.Lerp(p, q, (8f - a) / (b - a));
    Point v = Point.Lerp(p, r, (8f - a) / (c - a));
    if (a > 8)
      _notes.FillQuad(p, u, v, v);
    else
      _notes.FillQuad(u, q, r, v);
  }
}
