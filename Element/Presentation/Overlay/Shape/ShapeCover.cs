using System.Collections.Generic;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Images;
using UnityEngine;
using static Element.Presentation.Overlay.Elements.OverlayElementTarget;
using NVector2 = System.Numerics.Vector2;

namespace Element.Presentation.Overlay.Shape;

internal sealed class ShapeCover
{
  private const float CoverAlpha = 8 / 255f;
  private readonly ViewerCoverRuns _outlineRuns = new();
  private readonly List<NVector2> _coverPoints = new(128);
  private readonly List<int> _coverContours = new(2);

  /// <summary>
  /// The outline the graphic drew, with the border's width: all of it with a
  /// fill, the band inside the outline for a border alone.
  /// </summary>
  public void Rasterize(ShapeGraphic graphic, ViewerCoverRuns runs)
  {
    if (!graphic.isActiveAndEnabled || !graphic.Drawn)
      return;
    IReadOnlyList<Vector2> outline = graphic.DrawnOutline;
    IReadOnlyList<Vector2> normals = graphic.DrawnNormals;
    Matrix4x4 toWorld = graphic.rectTransform.localToWorldMatrix;
    float height = Screen.height;
    _coverPoints.Clear();
    _coverContours.Clear();
    _coverContours.Add(0);
    for (int i = 0; i < outline.Count; i++)
      _coverPoints.Add(ToScreen(toWorld, outline[i], height));
    float border = graphic.DrawnBorder;
    if (graphic.DrawnImage != null)
    {
      RasterizeImage(graphic, runs, toWorld.inverse, height);
      if (border <= 0)
        return;
    }
    // A border as wide as half the shape leaves no hole.
    bool hollow = !graphic.DrawnFill || graphic.DrawnImage != null;
    if (hollow && border < Mathf.Min(graphic.rectTransform.rect.width, graphic.rectTransform.rect.height) * .5f - .01f)
    {
      _coverContours.Add(_coverPoints.Count);
      for (int i = 0; i < outline.Count && i < normals.Count; i++)
        _coverPoints.Add(ToScreen(toWorld, outline[i] - normals[i] * border, height));
    }
    runs.FillEvenOdd(_coverPoints, _coverContours);
  }

  /// <summary>
  /// The pixels inside the outline where the image draws: those its mask
  /// holds, through the fit and the turn. The outline's runs are found
  /// first; each of their pixels then reads the mask once.
  /// </summary>
  private void RasterizeImage(ShapeGraphic graphic, ViewerCoverRuns runs, Matrix4x4 toLocal, float height)
  {
    OverlayImage image = graphic.DrawnImage;
    Domain.Overlay.Images.OverlayImageMask mask = image.Mask;
    if (mask == null)
      return;
    float alpha = graphic.DrawnImageAlpha;
    if (alpha <= CoverAlpha)
      return;
    // The cell's alpha must pass this for the drawn pixel to pass CoverAlpha.
    int least = Mathf.Clamp(Mathf.FloorToInt(CoverAlpha / alpha * 255), 0, 254);
    _outlineRuns.Reset(runs.Left, runs.Top, runs.Right, runs.Bottom);
    _outlineRuns.FillEvenOdd(_coverPoints, _coverContours);
    // A pixel's place in the image is affine in the pixel: found at one, then stepped.
    Vector2 origin = UvAt(graphic, toLocal, 0, 0, height),
      across = UvAt(graphic, toLocal, 1, 0, height) - origin,
      down = UvAt(graphic, toLocal, 0, 1, height) - origin;
    for (int r = 0; r < _outlineRuns.Count; r++)
    {
      _outlineRuns.Run(r, out int row, out int start, out int end);
      Vector2 uv = origin + across * start + down * row;
      int open = -1;
      for (int x = start; x < end; x++, uv += across)
      {
        bool drawn = mask.At(uv.x, uv.y) > least;
        if (drawn && open < 0)
          open = x;
        else if (!drawn && open >= 0)
        {
          runs.Add(row, open, x);
          open = -1;
        }
      }
      if (open >= 0)
        runs.Add(row, open, end);
    }
  }

  // Where the center of screen pixel (x, y), counted from the top left, falls in the image.
  private static Vector2 UvAt(ShapeGraphic graphic, Matrix4x4 toLocal, float x, float y, float height)
  {
    Vector3 local = toLocal.MultiplyPoint3x4(new Vector3(x + .5f, height - (y + .5f), 0));
    return graphic.ImageUv(local);
  }
}
