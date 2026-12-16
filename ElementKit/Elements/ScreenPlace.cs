using System.Collections.Generic;
using UnityEngine;

namespace ElementKit;

/// <summary>Where an element drawn on its own layer shows now; see <see cref="ElementContext{TSettings}.OnScreenChanged"/>.</summary>
public readonly struct ScreenPlace
{
  internal ScreenPlace(Rect rect, bool shown, IReadOnlyList<Rect> covers)
  {
    Rect = rect;
    Shown = shown;
    Covers = covers;
  }

  /// <summary>The element's place in screen pixels from the top left, its scale included.</summary>
  public Rect Rect { get; }

  /// <summary>Whether to show the layer now.</summary>
  public bool Shown { get; }

  /// <summary>What to leave uncovered for elements in front and editor panels; empty while hidden.</summary>
  public IReadOnlyList<Rect> Covers { get; }
}
