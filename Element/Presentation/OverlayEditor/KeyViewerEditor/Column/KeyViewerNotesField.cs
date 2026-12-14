using System;
using Element.Configuration.KeyViewer;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>One setting of a viewer's notes (speed, height, fades): how to read it and write it.</summary>
internal sealed class KeyViewerNotesField<T>
{
  private readonly Func<KeyViewerNoteSettings, T> _get;
  private readonly Action<KeyViewerNoteSettings, T> _set;

  public KeyViewerNotesField(string name, Func<KeyViewerNoteSettings, T> get, Action<KeyViewerNoteSettings, T> set)
  {
    Name = name;
    _get = get;
    _set = set;
  }

  public string Name { get; }

  public T Get(KeyViewerNoteSettings notes) => _get(notes);

  public void Set(KeyViewerNoteSettings notes, T value) => _set(notes, value);

  public override string ToString() => Name;
}
