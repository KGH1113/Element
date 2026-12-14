using UnityEngine;

namespace ElementKit.Hosting;

/// <summary>
/// What Element hands mods' elements once a frame, on the main thread, before
/// they are drawn: the highlight color and the values that changed.
/// </summary>
internal static class KitFrame
{
  /// <summary>
  /// Readers of the highlight color and of values that changed follow them.
  /// Each canvas and editor calls it once a frame; a call with nothing new is
  /// a comparison per value.
  /// </summary>
  public static void Publish(Color highlight)
  {
    KitThread.MarkMain();
    KitTheme.Current.SetHighlight(highlight);
    KitRegistry.PublishValues();
  }
}
