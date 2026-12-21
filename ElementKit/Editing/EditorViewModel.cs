using System;
using System.Collections.Generic;
using ElementUI;
using UnityEngine;

namespace ElementKit;

/// <summary>
/// What an ElementUI toolbar or editing screen reads and changes: your
/// element's <see cref="Settings"/>. Bind controls straight to its fields,
/// <c>Bind(() =&gt; vm.Settings.Width)</c>; Element records each change for
/// undo. A toolbar changes the placed element immediately. An editing screen
/// shows the change on its preview and saves it when the player is done.
/// </summary>
/// <remarks>
/// Undo puts back an earlier copy of the settings, so read them through
/// <see cref="Settings"/> every time rather than keeping the object.
/// For a screen with logic of its own (a button that resets several fields),
/// write a view model of your own that takes this one and changes
/// <c>Settings</c> in its commands.
/// </remarks>
/// <typeparam name="TSettings">The element's settings class.</typeparam>
public sealed class EditorViewModel<TSettings> : ViewModel, IEditorPolls
  where TSettings : class, new()
{
  private readonly OverlayElement<TSettings> _element;
  private readonly List<Action> _polls = new();

  internal EditorViewModel(OverlayElement<TSettings> element, bool korean)
  {
    _element = element;
    Korean = korean;
  }

  /// <summary>The settings of the placed element (a toolbar) or of the editing screen's preview.</summary>
  public TSettings Settings
  {
    [Pure]
    get => _element.Settings;
  }

  /// <summary>Whether players see Element in Korean.</summary>
  public bool Korean { get; }

  /// <summary><paramref name="korean"/> or <paramref name="english"/>, as players see Element.</summary>
  [Pure]
  public string L(string korean, string english) => Korean ? korean : english;

  /// <summary>
  /// Reads <paramref name="read"/> once a frame while the toolbar or screen
  /// shows, as <see cref="ElementContext{TSettings}.Poll"/> does for a body:
  /// <c>Polled&lt;string&gt; state = vm.Poll(() =&gt; MyMod.State);</c>, then
  /// <c>Text(() =&gt; state.Value)</c>. Its readers follow only a different answer.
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
  /// Tells the player something for a few seconds, such as what a button
  /// did: on the layout editor's status line from a toolbar, in the editing
  /// screen's header (or at its top) from the screen. A warning reads in a
  /// warm color. Keep it to a few words that say what happened and what to do.
  /// </summary>
  public void Notice(string message, bool warning = false)
  {
    if (!string.IsNullOrEmpty(message))
      _element.Noticed?.Invoke(message, warning);
  }

  /// <summary>
  /// Another preview on the editing screen: the element drawn with a copy of
  /// the settings that <paramref name="adjust"/> changes, following every
  /// edit, such as a preset players pick by its look. Only on the editing
  /// screen, at most eight. Give it a frame; it fits the element inside.
  /// </summary>
  /// <example>
  /// <code>
  /// Button(vm.Preview(s =&gt; s.Style = 1).Frame(width: 200, height: 90), () =&gt; vm.Settings.Style = 1)
  /// </code>
  /// </example>
  public View Preview(Action<TSettings> adjust)
  {
    if (adjust == null)
      throw new ArgumentNullException(nameof(adjust));
    return EditorParts.VariantPreview(() =>
    {
      TSettings copy = new();
      if (typeof(TSettings) == typeof(object))
        return string.Empty;
      JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(_element.Settings), copy);
      adjust(copy);
      return JsonUtility.ToJson(copy);
    });
  }

  void IEditorPolls.RunPolls()
  {
    for (int i = 0; i < _polls.Count; i++)
      _polls[i]();
  }
}

/// <summary>A toolbar's or editing screen's polls; Element runs them once a frame while it shows.</summary>
internal interface IEditorPolls
{
  void RunPolls();
}
