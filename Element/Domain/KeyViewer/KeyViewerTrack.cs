using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>
/// Where a key's notes travel, in the viewer's own space (1080p px, top left
/// origin, y down, the same space as the keys' <c>X</c>/<c>Y</c> after the
/// viewer's offset): from <see cref="Start"/>, the middle of the start line,
/// along <see cref="Along"/> for <see cref="Length"/>, <see cref="Width"/>
/// across. Worked out from the key, its note style and the viewer's note
/// settings (auto start line, offsets,
/// width and alignment, rotation, reverse).
/// </summary>
internal readonly struct KeyViewerTrack
{
  public KeyViewerTrack(Vector2 start, Vector2 along, float length, float width)
  {
    Start = start;
    Along = along;
    Length = length;
    Width = width;
  }

  /// <summary>The middle of the line a note starts from.</summary>
  public Vector2 Start { get; }

  /// <summary>The unit direction notes travel: up the screen unless the key is rotated or the track reversed.</summary>
  public Vector2 Along { get; }

  // A quarter turn can leave a tiny sine or cosine after conversion to radians.
  public bool AxisAligned => Mathf.Abs(Along.x) < 1e-6f || Mathf.Abs(Along.y) < 1e-6f;

  /// <summary>How far notes go before they are gone: the viewer's track height.</summary>
  public float Length { get; }

  /// <summary>How wide notes are.</summary>
  public float Width { get; }

  /// <summary>The point <paramref name="distance"/> along the track from the start line's middle.</summary>
  public Vector2 At(float distance) => Start + Along * distance;
}
