using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>
/// A press count's little bounce, as ElementNote's counter does it: the count
/// jumps to its animation scale when it goes up and eases back to its size
/// over the duration, along the style's CSS cubic-bezier curve.
/// </summary>
internal static class KeyViewerBounce
{
  /// <summary>The count's scale at <paramref name="now"/>; 1 when it isn't bouncing.</summary>
  public static float Scale(KeyViewerCounterStyle style, double now, double countedAt)
  {
    if (style == null || !style.Animated || countedAt < 0)
      return 1;
    double duration = (style.AnimationDurationMs < 1 ? 1 : style.AnimationDurationMs) / 1000.0;
    double elapsed = now - countedAt;
    if (elapsed < 0 || elapsed >= duration)
      return 1;
    float eased = Ease((float)(elapsed / duration), style.CurveX1, style.CurveY1, style.CurveX2, style.CurveY2);
    return 1 + (style.AnimationScale - 1) * (1 - eased);
  }

  /// <summary>Whether the count is still bouncing at <paramref name="now"/>.</summary>
  public static bool Bouncing(KeyViewerCounterStyle style, double now, double countedAt) =>
    style != null
    && style.Animated
    && countedAt >= 0
    && now >= countedAt
    && now - countedAt < (style.AnimationDurationMs < 1 ? 1 : style.AnimationDurationMs) / 1000.0;

  /// <summary>
  /// CSS cubic-bezier(x1, y1, x2, y2) at <paramref name="progress"/> (0 to 1):
  /// the curve's x is solved for the progress, then its y is the eased value.
  /// </summary>
  public static float Ease(float progress, float x1, float y1, float x2, float y2)
  {
    if (progress <= 0)
      return 0;
    if (progress >= 1)
      return 1;
    // Newton's method from a straight-line guess, then halving if it strays.
    float t = progress;
    for (int i = 0; i < 8; i++)
    {
      float x = Bezier(t, x1, x2) - progress;
      if (x > -1e-6f && x < 1e-6f)
        return Bezier(t, y1, y2);
      float slope = Slope(t, x1, x2);
      if (slope > -1e-6f && slope < 1e-6f)
        break;
      t -= x / slope;
    }
    float low = 0,
      high = 1;
    t = progress;
    for (int i = 0; i < 32; i++)
    {
      float x = Bezier(t, x1, x2);
      if (x > progress - 1e-6f && x < progress + 1e-6f)
        break;
      if (x < progress)
        low = t;
      else
        high = t;
      t = (low + high) * .5f;
    }
    return Bezier(t, y1, y2);
  }

  // One coordinate of the curve from 0 to 1 through the two control values.
  private static float Bezier(float t, float a, float b)
  {
    float u = 1 - t;
    return 3 * u * u * t * a + 3 * u * t * t * b + t * t * t;
  }

  private static float Slope(float t, float a, float b)
  {
    float u = 1 - t;
    return 3 * u * u * a + 6 * u * t * (b - a) + 3 * t * t * (1 - b);
  }
}
