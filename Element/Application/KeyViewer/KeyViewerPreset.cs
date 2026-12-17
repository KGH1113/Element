using System;
using System.Collections.Generic;
using Element.Application.Images;
using Element.Configuration.KeyViewer;
using Element.Domain.Overlay.Images;

namespace Element.Application.KeyViewer;

/// <summary>A detached set of layouts. Opening a preset writes nothing, even when it includes pictures.</summary>
internal sealed class KeyViewerPreset
{
  public readonly List<KeyViewerTab> Tabs = new();
  public readonly Dictionary<string, byte[]> Pictures = new(StringComparer.Ordinal);
  public KeyViewerTab Preferred;
  public KeyViewerPresetProblem Problem;
  public KeyViewerPresetWarning Warnings;

  /// <summary>Only the images used by the chosen copies enter the library. Nothing supplied by a preset is a path.</summary>
  public bool StorePictures(List<KeyViewerTab> copies, IOverlayImageLibrary library)
  {
    if (Pictures.Count == 0)
      return true;
    KeyViewerSettings selected = new() { Tabs = copies };
    HashSet<string> names = new(StringComparer.Ordinal);
    KeyViewerImageUse.Collect(selected, names);
    Dictionary<string, string> resolved = new(StringComparer.Ordinal);
    bool complete = true;
    foreach (string name in names)
    {
      if (!Pictures.TryGetValue(name, out byte[] bytes))
        continue;
      string stored = library?.Store(name, bytes);
      resolved[name] = stored ?? string.Empty;
      complete &= !string.IsNullOrEmpty(stored);
    }
    KeyViewerImageUse.Rename(selected, resolved);
    return complete;
  }
}
