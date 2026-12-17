using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// How the canvas is laid into the overview's small rect: everything the viewer
/// holds and everything the view shows, scaled to fit and centered. Pure math,
/// so a click in the overview and the view drawn in it always agree.
/// </summary>
internal readonly struct KeyViewerOverviewMap
{
  private readonly float _scale;
  private readonly Vector2 _offset;

  private KeyViewerOverviewMap(float scale, Vector2 offset)
  {
    _scale = scale;
    _offset = offset;
  }

  public bool Valid => _scale > 0;

  /// <summary>Fits <paramref name="content"/> and <paramref name="view"/> (canvas units) into an overview of <paramref name="size"/>.</summary>
  public static KeyViewerOverviewMap Fit(Rect content, bool hasContent, Rect view, Vector2 size, float padding)
  {
    Rect all = hasContent ? Union(content, view) : view;
    float width = Mathf.Max(1, all.width),
      height = Mathf.Max(1, all.height);
    float scale = Mathf.Min((size.x - padding * 2) / width, (size.y - padding * 2) / height);
    if (!(scale > 0) || float.IsInfinity(scale))
      return default;
    Vector2 offset = (size - new Vector2(width, height) * scale) * .5f - all.min * scale;
    return new KeyViewerOverviewMap(scale, offset);
  }

  /// <summary>A canvas point in the overview (from its top left, y down).</summary>
  public Vector2 ToOverview(Vector2 world) => world * _scale + _offset;

  /// <summary>An overview point on the canvas.</summary>
  public Vector2 ToWorld(Vector2 overview) => (overview - _offset) / _scale;

  public Rect ToOverview(Rect world) => new(ToOverview(world.min), world.size * _scale);

  private static Rect Union(Rect a, Rect b) =>
    Rect.MinMaxRect(
      Mathf.Min(a.xMin, b.xMin),
      Mathf.Min(a.yMin, b.yMin),
      Mathf.Max(a.xMax, b.xMax),
      Mathf.Max(a.yMax, b.yMax)
    );
}
