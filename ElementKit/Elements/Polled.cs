using System;
using System.Collections.Generic;
using ElementUI;

namespace ElementKit;

/// <summary>
/// Something of your mod's an element reads once a frame while it shows
/// (<see cref="ElementContext{TSettings}.Poll"/>): the body follows
/// <see cref="Value"/> when it changes, and nothing happens when it doesn't.
/// </summary>
/// <typeparam name="T">
/// What is read. A number, a string or a version number compares cheaply; a
/// new list each frame would count as a change every frame.
/// </typeparam>
public sealed class Polled<T> : Observable
{
  private readonly Func<T> _read;
  private T _value;

  internal Polled(Func<T> read)
  {
    _read = read;
    _value = read();
  }

  /// <summary>What was read last; reading it in a body follows it.</summary>
  public T Value
  {
    get
    {
      Reading();
      return _value;
    }
  }

  /// <summary>Reads again; readers follow only a different answer.</summary>
  internal void Poll()
  {
    T value = _read();
    if (EqualityComparer<T>.Default.Equals(value, _value))
      return;
    _value = value;
    Changed();
  }
}
