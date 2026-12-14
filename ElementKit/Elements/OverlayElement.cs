using System;
using ElementUI;
using UnityEngine;

namespace ElementKit;

/// <summary>
/// What Element knows of every overlay element a mod adds. Mods derive from
/// <see cref="OverlayElement{TSettings}"/>.
/// </summary>
public abstract class OverlayElement
{
  // Only OverlayElement<TSettings> derives from it, so an element is always
  // drawn by its Body and saved as its settings class.
  internal OverlayElement() { }

  /// <summary>Only a placed element that draws outside Unity needs screen updates.</summary>
  internal ScreenSurfaceState Surface { get; set; }

  /// <summary>Set by Element for a placed element: <see cref="ElementContext{TSettings}.Keep"/> goes here.</summary>
  internal Action<float?> Kept { get; set; }

  /// <summary>The element as players see it, written with ElementUI; made again whenever Element draws it anew.</summary>
  internal abstract View RunBody();

  /// <summary>
  /// The editing screen as ElementUI views and the view model they read, or
  /// null when the element has none (it has no settings to change).
  /// </summary>
  internal abstract View RunEditor(bool korean, out ViewModel model);

  internal abstract View RunToolbar(bool korean, out ViewModel model);

  /// <summary>Once a frame while the element shows: what its body polls is read again.</summary>
  internal abstract void RunPolls();

  /// <summary>Where the element shows now: in an Element editor or not, in which language.</summary>
  internal abstract void RunShow(bool preview, bool korean);

  /// <summary>Element loaded other settings into it or a player changed them: what reads them follows.</summary>
  internal abstract void RunSettingsChanged();

  internal abstract string RunSave();

  internal abstract void RunLoad(string data);
}

/// <summary>
/// An overlay element your mod draws and Element places. Players add it from
/// Add Element → More, move and align it like Element's own elements, and
/// change it on an editing screen. You write both with ElementUI: what players
/// see in <see cref="Body"/>, the editing screen in <see cref="Editor"/>.
/// </summary>
/// <typeparam name="TSettings">
/// What players change, as a <c>[Serializable]</c> class with public fields,
/// as Unity's <c>JsonUtility</c> saves it: numbers, bools, strings,
/// <c>Color</c>, <see cref="Paint"/>, <c>Vector2</c>, lists and nested
/// serializable classes. Field initializers are the defaults; a field added in
/// a later version starts at its default in saved elements. Element saves them
/// per element with the layout, so moving, undo, profiles and several copies
/// of the element just work. Use <c>object</c> for an element with nothing to change.
/// </typeparam>
/// <remarks>
/// <para>
/// Element makes one instance per placed element (and one more for the editing
/// screen's preview) with the constructor that takes nothing, loads its
/// settings and shows its <see cref="Body"/>. The body is built once and
/// follows what its expressions read: the element's settings and state
/// (<see cref="ElementContext{TSettings}"/>), your mod's values
/// (<c>MyValues.Streak.Number</c>), your mod's plain state read once a frame
/// (<see cref="ElementContext{TSettings}.Poll"/>) and objects of your own that
/// tell their readers (ElementUI's <c>Observable</c>). Element draws it in the
/// overlay's font and sizes the element to it.
/// </para>
/// <para>
/// Everything players see is ElementUI views and the parts Element gives
/// (<see cref="Painting"/>, <see cref="EditorParts"/>); Element keeps how they
/// are drawn its own, so <c>Configure</c> and native views of your own draw
/// nothing here (ElementUI reports UI031).
/// </para>
/// <para>
/// Element doesn't have to be installed. Without it nothing makes your
/// element, so keep the rest of your mod from touching this class: let the
/// element read your mod's state, not the other way round. Mark the class with
/// <see cref="ElementAttribute"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [Serializable]
/// public sealed class StreakSettings
/// {
///     public Paint Fill = Paint.HighlightColor();
///     public float Width = 320;
/// }
///
/// [Element("streak-bar", "연속 막대", "Streak bar")]
/// public sealed class StreakBar : OverlayElement&lt;StreakSettings&gt;
/// {
///     protected override View Body(ElementContext&lt;StreakSettings&gt; e) =&gt;
///         VStack(spacing: 6,
///             Text(() =&gt; MyValues.Streak.Number, "{0}").Font(Font.Custom("", 25)),
///             Capsule().Fill(() =&gt; e.Settings.Fill).Frame(width: () =&gt; e.Settings.Width, height: () =&gt; 12));
///
///     protected override View Editor(EditorViewModel&lt;StreakSettings&gt; vm) =&gt;
///         VStack(spacing: 12,
///             ColorPicker(vm.L("색", "Color"), Bind(() =&gt; vm.Settings.Fill)),
///             Slider(vm.L("너비", "Width"), Bind(() =&gt; vm.Settings.Width), 80, 960, step: 1));
/// }
/// </code>
/// </example>
public abstract class OverlayElement<TSettings> : OverlayElement
  where TSettings : class, new()
{
  private readonly ElementContext<TSettings> _context;
  private bool _noToolbar;

  /// <summary>Element makes the element with your constructor that takes nothing; keep it light, the body does the drawing.</summary>
  protected OverlayElement() => _context = new ElementContext<TSettings>(this);

  // Read through the context in a body and through the view model on the
  // editing screen, which both tell their readers when Element replaces it.
  internal TSettings Settings { get; private set; } = new();

  /// <summary>
  /// What players see, written with ElementUI: stacks, texts, shapes and
  /// images whose expressions read <paramref name="element"/>'s settings and
  /// your mod's state. Element calls it when it draws the element anew (it is
  /// placed, its mod comes back, the overlay's font or highlight changes), so
  /// build the views here and keep nothing between calls.
  /// </summary>
  /// <param name="element">The element's settings and where it shows; see <see cref="ElementContext{TSettings}"/>.</param>
  protected abstract View Body(ElementContext<TSettings> element);

  /// <summary>
  /// The editing screen written with ElementUI: controls bound to
  /// <c>vm.Settings</c> (<c>Slider(vm.L("너비", "Width"), Bind(() =&gt; vm.Settings.Width), 80, 960)</c>)
  /// and Element's own pickers from <see cref="EditorParts"/>. Element shows it
  /// in the property column right of the preview, where its text editor keeps
  /// its own, and draws its controls as that column's rows: a card is a heading
  /// over its rows, a slider a row with a short track, a choice that doesn't
  /// fit side by side a row that opens the list. It scrolls when it is taller
  /// than the screen; Element records each change for undo, shows it on the
  /// preview and saves it when the player is done. Without it, as by default,
  /// the element has no editing screen: players still place it and pick where
  /// it grows from.
  /// </summary>
  /// <param name="vm">The settings the screen edits; see <see cref="EditorViewModel{TSettings}"/>.</param>
  protected virtual View Editor(EditorViewModel<TSettings> vm) => null;

  /// <summary>
  /// Quick controls shown when this element alone is selected. Return an
  /// ElementUI view such as an HStack of a Picker and a Button. Bind to
  /// <c>vm.Settings</c> as in <see cref="Editor"/>. Each action takes effect
  /// immediately and is one layout undo step. <see cref="EditorParts"/> are
  /// for the editing screen only. By default there is no toolbar.
  /// </summary>
  /// <param name="vm">The placed element's settings and language.</param>
  protected virtual View Toolbar(EditorViewModel<TSettings> vm) => null;

  internal sealed override View RunBody()
  {
    _context.ClearPolls();
    return Body(_context);
  }

  internal sealed override void RunPolls() => _context.RunPolls();

  internal sealed override View RunEditor(bool korean, out ViewModel model) => Controls(korean, false, out model);

  internal sealed override View RunToolbar(bool korean, out ViewModel model)
  {
    // The layout editor checks each frame when the selection has no toolbar.
    model = null;
    if (_noToolbar)
      return null;
    View toolbar = Controls(korean, true, out model);
    _noToolbar = toolbar == null;
    return toolbar;
  }

  private View Controls(bool korean, bool toolbar, out ViewModel model)
  {
    EditorViewModel<TSettings> vm = new(this, korean);
    View view;
    try
    {
      view = toolbar ? Toolbar(vm) : Editor(vm);
    }
    catch
    {
      vm.Dispose();
      throw;
    }
    if (view == null)
    {
      vm.Dispose();
      model = null;
      return null;
    }
    model = vm;
    return view;
  }

  internal sealed override void RunShow(bool preview, bool korean) => _context.Show(preview, korean);

  internal sealed override void RunSettingsChanged() => _context.SettingsChanged();

  internal sealed override string RunSave() =>
    typeof(TSettings) == typeof(object) ? string.Empty : JsonUtility.ToJson(Settings);

  /// <summary>Fresh defaults, then what <paramref name="data"/> holds over them.</summary>
  internal sealed override void RunLoad(string data)
  {
    TSettings settings = new();
    if (!string.IsNullOrEmpty(data) && typeof(TSettings) != typeof(object))
      JsonUtility.FromJsonOverwrite(data, settings);
    Settings = settings;
    _noToolbar = false;
    _context.SettingsChanged();
  }
}
