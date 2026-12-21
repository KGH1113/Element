using System;
using ElementUI;

namespace Element.Presentation.Overlay.Mods;

/// <summary>
/// How many screen (or video) pixels one unit of a mod's element takes, handed
/// down its body so painted shapes keep their edges one pixel soft as the
/// element is scaled, previewed smaller or rendered into a replay.
/// </summary>
internal sealed class ModBodyScale
{
  public static readonly EnvironmentKey<ModBodyScale> Key = new(null);

  public float PixelsPerUnit { get; private set; } = 1;

  /// <summary>The scale moved enough to redraw edges.</summary>
  public event Action Changed;

  public void Set(float pixelsPerUnit)
  {
    if (!(pixelsPerUnit > 0) || Math.Abs(pixelsPerUnit - PixelsPerUnit) <= .01f)
      return;
    PixelsPerUnit = pixelsPerUnit;
    Changed?.Invoke();
  }
}
