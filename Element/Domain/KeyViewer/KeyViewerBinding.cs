using System;
using System.Collections.Generic;

namespace Element.Domain.KeyViewer;

/// <summary>Tracks the physical members of one key or ghost, including overlapping presses.</summary>
internal sealed class KeyViewerBinding
{
  private readonly string[] _members;
  private readonly bool[] _held;
  private readonly bool _any;
  private int _heldCount;

  public KeyViewerBinding(string binding)
  {
    binding = binding ?? string.Empty;
    _any = binding.Length > 1 && binding.Contains("|");
    _members = binding.Length <= 1 ? new[] { binding } : binding.Split(_any ? '|' : '+');
    for (int i = 0; i < _members.Length; i++)
      _members[i] = _members[i].Trim();
    _held = new bool[_members.Length];
  }

  /// <summary>Adds each key that takes part, such as both of "LEFT CTRL+J" or either of "A|B", to <paramref name="target"/>.</summary>
  public void CollectBindings(ISet<string> target)
  {
    for (int i = 0; i < _members.Length; i++)
      if (_members[i].Length > 0)
        target.Add(_members[i]);
  }

  // Built only when a play starts. Whitespace around members does not define a different shortcut.
  public string Canonical => _members.Length == 1 ? _members[0] : string.Join(_any ? "|" : "+", _members);

  public bool Down => _any ? _heldCount != 0 : _heldCount == _held.Length;

  // Another member of an any-key binding counts, but keeps the same note growing.
  public bool Change(string binding, bool down)
  {
    bool previous = Down;
    bool changed = false;
    for (int i = 0; i < _members.Length; i++)
    {
      if (_held[i] == down || !string.Equals(_members[i], binding, StringComparison.OrdinalIgnoreCase))
        continue;
      _held[i] = down;
      _heldCount += down ? 1 : -1;
      changed = true;
    }
    return changed && (previous != Down || (_any && down));
  }
}
