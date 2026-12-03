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
internal sealed class KeyValues
{
  private readonly OverlayValues _values;
  private readonly List<string> _held = new(16);
  private readonly OverlayDatum _list = new();
  private readonly StringBuilder _shown = new(64);

  public KeyValues(OverlayValues values)
  {
    _values = values;
    Publish();
  }

  /// <summary>Where key events come from; null for none.</summary>
  public IOverlayKeyEvents Events { get; set; }

  /// <summary>Takes every key event waiting, putting each in, then calling <paramref name="after"/>.</summary>
  public void Pump(Action after)
  {
    if (Events == null)
      return;
    while (Events.TryTake(out string key, out bool down))
    {
      if (!Apply(key, down))
        continue;
      Publish();
      after?.Invoke();
    }
  }

  private bool Apply(string key, bool down)
  {
    int index = _held.IndexOf(key);
    if (down == index >= 0)
      return false;
    if (down)
      _held.Add(key);
    else
      _held.RemoveAt(index);
    return true;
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
