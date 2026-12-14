using System;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// One setting the column's rows edit on every picked key, ghost or stat
/// (<see cref="KeyViewerFace"/>): how to read it and write it. A face
/// without the part it lives on (a stat's notes) is passed by. Typing or
/// dragging in one field is one undo step: the field is the step's key.
/// </summary>
internal sealed class KeyViewerFaceField<T>
{
  private readonly Func<KeyViewerFace, bool> _has;
  private readonly Func<KeyViewerFace, T> _get;
  private readonly Action<KeyViewerFace, T> _set;

  public KeyViewerFaceField(
    string name,
    Func<KeyViewerFace, bool> has,
    Func<KeyViewerFace, T> get,
    Action<KeyViewerFace, T> set
  )
  {
    Name = name;
    _has = has;
    _get = get;
    _set = set;
  }

  /// <summary>Its name, for checks and the log.</summary>
  public string Name { get; }

  public bool Has(KeyViewerFace face) => _has(face);

  public T Get(KeyViewerFace face) => _get(face);

  public void Set(KeyViewerFace face, T value) => _set(face, value);

  public override string ToString() => Name;
}
