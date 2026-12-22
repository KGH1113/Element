namespace Element.Domain.KeyViewer;

/// <summary>
/// One note on a key's track: the part between <see cref="Near"/> and
/// <see cref="Far"/>, measured along the track from its start line in viewer
/// units (1080p px), both within 0 and the track's height. A held key's note
/// starts at 0 and grows; a released one moves away and is gone past the far end.
/// </summary>
internal readonly struct KeyViewerNote
{
  public KeyViewerNote(int key, bool ghost, float near, float far)
  {
    Key = key;
    Ghost = ghost;
    Near = near;
    Far = far;
  }

  /// <summary>The key it rises from, as an index into the viewer's keys.</summary>
  public int Key { get; }

  /// <summary>Whether it is the ghost's note, drawn in the ghost's note style.</summary>
  public bool Ghost { get; }

  public float Near { get; }

  public float Far { get; }

  public bool SameAs(in KeyViewerNote other) =>
    Key == other.Key && Ghost == other.Ghost && Near == other.Near && Far == other.Far;
}
