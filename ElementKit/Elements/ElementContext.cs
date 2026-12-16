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
  private readonly List<Action<ScreenPlace>> _screenChanged = new();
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

  /// <summary>
  /// Where the placed element is, in screen pixels from the top left, including
  /// its scale. With <see cref="ElementAttribute.ScreenSurface"/> Element
  /// keeps it up to date even as players drag it in the layout editor.
  /// Read on the main thread. Empty before the first layout.
  /// </summary>
  public Rect ScreenRect => _element.Surface?.Bounds.Value ?? default;

  /// <summary>
  /// Whether to show your own layer now. False when the overlay or this
  /// element is hidden, the settings window is open, or this is a separate
  /// editing preview. Only for <see cref="ElementAttribute.ScreenSurface"/>.
  /// Read on the main thread.
  /// </summary>
  public bool Shown => _element.Surface?.Shown.Value ?? false;

  /// <summary>
  /// The rectangles to leave uncovered for elements in front and layout
  /// editor panels, in the same screen pixels as <see cref="ScreenRect"/>.
  /// The list stays the same until its contents change. Read on the main
  /// thread. Empty without <see cref="ElementAttribute.ScreenSurface"/>.
  /// </summary>
  public IReadOnlyList<Rect> Covers => _element.Surface?.Covers.Value ?? Array.Empty<Rect>();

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

  /// <summary>
  /// Keeps settings you changed in code rather than through the editor, such
  /// as values from an older version of your mod worked out again, and, with
  /// <paramref name="scale"/>, the element's own scale (1 is its natural
  /// size). They are saved with the layout as if the player had made them,
  /// though not as an undo step. Element takes them after this frame's polls;
  /// while an editor shows the element it waits until the editor closes.
  /// Main thread; nothing happens in a preview Element made.
  /// </summary>
  /// <example>
  /// <code>
  /// // In a poll, once the page's size is known:
  /// e.Settings.LegacyScale = 0;
  /// e.Keep(scale: worked);
  /// </code>
  /// </example>
  public void Keep(float? scale = null) => _element.Kept?.Invoke(scale);

  /// <summary>
  /// Runs <paramref name="changed"/> whenever where the element shows changes:
  /// its <see cref="ScreenRect"/>, whether it is <see cref="Shown"/>, or its
  /// <see cref="Covers"/>. Once after the first placement, and once more when
  /// it is hidden for the last time. Only for
  /// <see cref="ElementAttribute.ScreenSurface"/>; make it in the body, as a
  /// poll. Main thread.
  /// </summary>
  /// <example>
  /// <code>
  /// e.OnScreenChanged(screen =&gt; MyLayer.Place(screen.Rect, screen.Shown, screen.Covers));
  /// </code>
  /// </example>
  public void OnScreenChanged(Action<ScreenPlace> changed)
  {
    if (changed == null)
      throw new ArgumentNullException(nameof(changed));
    _screenChanged.Add(changed);
  }

  /// <summary>A new body is built: the old one's polls go with it.</summary>
  internal void ClearPolls()
  {
    _polls.Clear();
    _screenChanged.Clear();
  }

  /// <summary>The screen placement changed: those who asked hear it.</summary>
  internal void RunScreenChanged()
  {
    if (_screenChanged.Count == 0)
      return;
    ScreenPlace place = new(ScreenRect, Shown, Covers);
    for (int i = 0; i < _screenChanged.Count; i++)
      _screenChanged[i](place);
  }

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
