using System;
using System.Collections.Generic;
using System.Text;
using Element.Application.Input;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// "눌린 키": the keys held down, in the order they went down, as a list of
/// keys. Each key event is put in on its own, so a storage watching it sees
/// every press and release, also several in one frame.
/// </summary>
internal sealed class KeyValues : IOverlayKeySubscriber
{
  private readonly OverlayValues _values;
  private readonly List<string> _held = new(16);
  private readonly OverlayDatum _list = new();
  private readonly StringBuilder _shown = new(64);

  private readonly Action _after;

  public KeyValues(OverlayValues values, Action after)
  {
    _values = values;
    _after = after;
    Publish();
  }

  public void OnKey(in OverlayKeyEvent key)
  {
    if (key.Down)
      _held.Add(key.Key);
    else
      _held.Remove(key.Key);
    Publish();
    _after?.Invoke();
  }

  private void Publish()
  {
    _list.SetList();
    _shown.Clear();
    for (int i = 0; i < _held.Count; i++)
    {
      _list.AddItem().SetWords(OverlayValueType.Key, _held[i]);
      if (i > 0)
        _shown.Append(' ');
      _shown.Append(OverlayKeyLabels.Label(_held[i]));
    }
    _values.SetDatum(OverlayValueId.PressedKeys, _list, _shown, _held.Count);
  }
}
