using System;
using System.Collections.Generic;
using ElementKit.Hosting;
using ElementUI;
using UnityEngine;

namespace ElementKit;

/// <summary>
/// What an element's <see cref="OverlayElement{TSettings}.Body"/> reads: its
/// settings and where it shows. Read it in the body's expressions,
/// <c>Text(() =&gt; e.Settings.Title)</c>, and they follow every change:
/// a player's edit, undo, Cancel, a profile switched.
/// </summary>
/// <remarks>
/// Undo and Cancel put back another copy of the settings, so read them through
/// <see cref="Settings"/> every time rather than keeping the object.
/// </remarks>
/// <typeparam name="TSettings">The element's settings class.</typeparam>
public sealed class ElementContext<TSettings> : Observable
  where TSettings : class, new()
{
  private readonly OverlayElement<TSettings> _element;
  private readonly List<Action> _polls = new();
  private bool _preview;
  private bool _korean = true;

  internal ElementContext(OverlayElement<TSettings> element) => _element = element;

  /// <summary>The settings as they are now.</summary>
  public TSettings Settings
  {
    get
    {
      Reading();
      return _element.Settings;
    }
  }

  /// <summary>
  /// True while an Element editor shows the element: the layout editor or the
  /// editing screen's preview. Show sample data when you have nothing to show,
  /// so players can see, place and style the element outside a level.
  /// </summary>
  public bool IsPreview
  {
    get
    {
      Reading();
      return _preview;
    }
  }

  /// <summary>Whether players see Element in Korean.</summary>
  public bool Korean
  {
    get
    {
      Reading();
      return _korean;
    }
  }

  /// <summary>The highlight color players picked, which Element's own values are drawn in.</summary>
  public Color Highlight => KitTheme.Current.Highlight;

  /// <summary><paramref name="korean"/> or <paramref name="english"/>, as players see Element.</summary>
  [Pure]
  public string L(string korean, string english) => Korean ? korean : english;

  /// <summary>
  /// Reads <paramref name="read"/> once a frame while the element shows, so the
  /// body follows your mod's plain state the way it follows settings:
  /// <c>Polled&lt;int&gt; combo = e.Poll(() =&gt; MyMod.Combo);</c> in
  /// <see cref="OverlayElement{TSettings}.Body"/>, then
  /// <c>Text(() =&gt; combo.Value.ToString())</c>. The body changes only when
  /// the answer does. Make polls in the body; each new body starts without the
  /// last one's.
  /// </summary>
  public Polled<T> Poll<T>(Func<T> read)
  {
    if (read == null)
      throw new ArgumentNullException(nameof(read));
    Polled<T> polled = new(read);
    _polls.Add(polled.Poll);
    return polled;
  }

  /// <summary>A new body is built: the old one's polls go with it.</summary>
  internal void ClearPolls() => _polls.Clear();

  /// <summary>Once a frame while the element shows, on the main thread.</summary>
  internal void RunPolls()
  {
    for (int i = 0; i < _polls.Count; i++)
      _polls[i]();
  }

  internal void Show(bool preview, bool korean)
  {
    if (_preview == preview && _korean == korean)
      return;
    _preview = preview;
    _korean = korean;
    Changed();
  }

  internal void SettingsChanged() => Changed();
}
