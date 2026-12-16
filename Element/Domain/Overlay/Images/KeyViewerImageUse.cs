using System.Collections.Generic;
using Element.Configuration.KeyViewer;

namespace Element.Domain.Overlay.Images;

/// <summary>
/// The images the key viewers name: the idle and active picture of every key,
/// of every key's ghost (shown or not, since turning the ghost on needs the
/// picture) and of every other box (stat, image, knob, graph). All saved
/// viewers count, not only the ones an overlay element shows now.
/// </summary>
internal static class KeyViewerImageUse
{
  /// <summary>Adds every image <paramref name="viewers"/> name to <paramref name="names"/>.</summary>
  public static void Collect(KeyViewerSettings viewers, ISet<string> names)
  {
    if (names == null)
      return;
    foreach (KeyViewerKeyStyle style in Styles(viewers))
    {
      Add(names, style.IdleImage);
      Add(names, style.ActiveImage);
    }
  }

  /// <summary>
  /// Names every image <paramref name="viewers"/> hold that <paramref name="renames"/> gives a new
  /// name. Each name is looked up once in the dictionary as it was, so a rename never
  /// lands on a name another rename is about to change.
  /// </summary>
  public static void Rename(KeyViewerSettings viewers, IReadOnlyDictionary<string, string> renames)
  {
    if (renames == null || renames.Count == 0)
      return;
    foreach (KeyViewerKeyStyle style in Styles(viewers))
    {
      if (!string.IsNullOrEmpty(style.IdleImage) && renames.TryGetValue(style.IdleImage, out string idle))
        style.IdleImage = idle;
      if (!string.IsNullOrEmpty(style.ActiveImage) && renames.TryGetValue(style.ActiveImage, out string active))
        style.ActiveImage = active;
    }
  }

  private static void Add(ISet<string> names, string name)
  {
    if (!string.IsNullOrEmpty(name))
      names.Add(name);
  }

  // Every style that can hold a picture, whatever shows it.
  private static IEnumerable<KeyViewerKeyStyle> Styles(KeyViewerSettings viewers)
  {
    if (viewers?.Tabs == null)
      yield break;
    foreach (KeyViewerTab tab in viewers.Tabs)
    {
      if (tab == null)
        continue;
      if (tab.Keys != null)
        foreach (KeyViewerKey key in tab.Keys)
        {
          if (key == null)
            continue;
          if (key.Style != null)
            yield return key.Style;
          if (key.Ghost?.Style != null)
            yield return key.Ghost.Style;
        }
      if (tab.Stats != null)
        foreach (KeyViewerStat stat in tab.Stats)
          if (stat?.Style != null)
            yield return stat.Style;
    }
  }
}
