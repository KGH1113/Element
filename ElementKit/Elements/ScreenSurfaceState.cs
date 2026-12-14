using System;
using System.Collections.Generic;
using ElementUI;
using UnityEngine;

namespace ElementKit;

/// <summary>Each part of the screen placement wakes only the expressions that read it.</summary>
internal sealed class ScreenSurfaceState
{
  public readonly State<Rect> Bounds = new();
  public readonly State<bool> Shown = new();
  public readonly State<IReadOnlyList<Rect>> Covers = new(Array.Empty<Rect>());

  // The host reuses its scratch list. Readers keep a snapshot until the rectangles change.
  // A null list means the host already knows that the covers are unchanged.
  public bool Update(Rect bounds, bool shown, List<Rect> covers)
  {
    bool changed = !Bounds.Value.Equals(bounds) || Shown.Value != shown;
    Bounds.Value = bounds;
    Shown.Value = shown;
    if (!shown)
    {
      if (Covers.Value.Count == 0)
        return changed;
      Covers.Value = Array.Empty<Rect>();
    }
    else
    {
      if (covers == null || Same(Covers.Value, covers))
        return changed;
      Covers.Value = covers.Count == 0 ? Array.Empty<Rect>() : Array.AsReadOnly(covers.ToArray());
    }
    return true;
  }

  private static bool Same(IReadOnlyList<Rect> before, List<Rect> after)
  {
    if (before.Count != after.Count)
      return false;
    for (int i = 0; i < after.Count; i++)
      if (!before[i].Equals(after[i]))
        return false;
    return true;
  }
}
