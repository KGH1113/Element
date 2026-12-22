using System;
using ElementUI;
using UnityEngine;

namespace ElementKit;

/// <summary>
/// The pieces Element draws for your toolbar and editing screen, as ElementUI
/// views: its bar, buttons, live preview, property column and pickers. Place
/// them anywhere among your own views; each looks and acts as it does in
/// Element's own editors. Bring them in with
/// <c>using static ElementKit.EditorParts;</c> beside <c>using static ElementUI.UI;</c>.
/// </summary>
/// <remarks>
/// <para>
/// Where each works: <see cref="Grip"/> and <see cref="EditButton"/> in a
/// <see cref="OverlayElement{TSettings}.Toolbar"/>; the preview, the property
/// column and the screen's buttons in an
/// <see cref="OverlayElement{TSettings}.Editor"/>; <see cref="Bar"/>,
/// <see cref="Separator"/>, <see cref="GrowFromButton"/> and the pickers in
/// both. A part used elsewhere stops with a message that says where it belongs.
/// </para>
/// <para>
/// The pickers take a label and a binding, like ElementUI's own controls:
/// <c>ColorPicker(vm.L("색", "Color"), Bind(() =&gt; vm.Settings.Fill))</c>.
/// In the property column they are its rows and open their tool in it;
/// anywhere else on the screen they open it in a popover beside them; in a
/// toolbar they are a small button that opens it over the bar.
/// </para>
/// </remarks>
public static class EditorParts
{
  // ---- Both ----

  /// <summary>
  /// Element's bar look around <paramref name="content"/>: its panel color,
  /// rounded corners and padding, the items in a row 8 apart. A toolbar
  /// without it floats its controls on the canvas.
  /// </summary>
  public static View Bar(params View[] content) => Parts.Bar(content ?? Array.Empty<View>());

  /// <summary>The short upright line between groups of controls in a row.</summary>
  public static View Separator() => Parts.Separator();

  /// <summary>
  /// Element's Grow from button: which point of the element stays put when
  /// it changes size. It names the point and opens the nine points beside it.
  /// In a toolbar a pick is one layout undo step; on the editing screen it is
  /// saved with Done.
  /// </summary>
  public static View GrowFromButton() => Parts.GrowFromButton();

  // ---- Toolbar ----

  /// <summary>The dots players drag the bar by. The bar drags from anywhere but its controls; these say so.</summary>
  public static View Grip() => Parts.Grip();

  /// <summary>
  /// Element's Edit element button: it opens your <see cref="OverlayElement{TSettings}.Editor"/>,
  /// as a double-click and Enter do. Without an editing screen it draws nothing
  /// and takes no room.
  /// </summary>
  public static View EditButton() => Parts.EditButton();

  // ---- Editing screen ----

  /// <summary>
  /// Element's own editing screen around <paramref name="rows"/>: the header
  /// along the top, Grow from over the live preview, and the property column
  /// on the right holding <paramref name="rows"/>. Return it from
  /// <see cref="OverlayElement{TSettings}.Editor"/> for a screen like Element's
  /// text and shape editors.
  /// </summary>
  public static View StandardEditor(params View[] rows) => Parts.StandardEditor(rows ?? Array.Empty<View>());

  /// <summary>
  /// The header of Element's editors: what is edited, a notice when there is
  /// one, Cancel and Done. It takes the width it is given.
  /// </summary>
  public static View Header() => Parts.Header();

  /// <summary>What is edited, as the header says it: "Edit Streak bar".</summary>
  public static View Title() => Parts.Title();

  /// <summary>Leaves without saving; with anything changed it asks first.</summary>
  public static View CancelButton() => Parts.CancelButton();

  /// <summary>Saves and leaves. Esc and ⌘/Ctrl+Enter do the same.</summary>
  public static View DoneButton() => Parts.DoneButton();

  /// <summary>Takes back the last change. ⌘/Ctrl+Z does the same.</summary>
  public static View UndoButton() => Parts.UndoButton();

  /// <summary>Puts back what Undo took. ⌘/Ctrl+Shift+Z does the same.</summary>
  public static View RedoButton() => Parts.RedoButton();

  /// <summary>
  /// The element as players will see it, following each change: its body at
  /// its in-game size, made smaller only to fit the room it is given. It
  /// takes all the room it is offered, so give it a frame or let it fill
  /// what is left. One per screen.
  /// </summary>
  public static View Preview() => Parts.Preview();

  /// <summary>
  /// Element's property column with <paramref name="rows"/> in it, as the
  /// text editor has its own: controls drawn as its rows, a picker's tool
  /// opening in place of the rows, scrolling when they are taller than the
  /// column. As wide as Element's column, as tall as it is given.
  /// </summary>
  public static View Inspector(params View[] rows) => Parts.Inspector(rows ?? Array.Empty<View>());

  // ---- Pickers: both ----

  /// <summary>A color swatch that opens Element's color picker.</summary>
  /// <param name="label">What it is, left of the swatch.</param>
  /// <param name="color">The color it shows and the picker changes.</param>
  /// <param name="opacity">Whether players can pick the color's opacity too.</param>
  public static View ColorPicker(string label, Binding<Color> color, bool opacity = true) =>
    Parts.ColorPicker(label, color, opacity);

  /// <summary>
  /// A color swatch that opens Element's color picker with all it offers: the
  /// player's highlight color, a color of their own with opacity, or a gradient.
  /// </summary>
  public static View ColorPicker(string label, Binding<Paint> paint) => Parts.PaintPicker(label, paint, true);

  /// <summary>
  /// Pass <c>gradient: false</c> for a text foreground or outline. It keeps
  /// highlight and opacity controls and only offers the single color the text uses.
  /// </summary>
  public static View ColorPicker(string label, Binding<Paint> paint, bool gradient) =>
    Parts.PaintPicker(label, paint, gradient);

  /// <summary>
  /// A font from the ones on this PC or added to Element; empty for the
  /// overlay's default font. Draw words in it in a body with
  /// <c>.Font(() =&gt; Font.Custom(e.Settings.Font, 25))</c>.
  /// </summary>
  public static View FontPicker(string label, Binding<string> font) => Parts.FontPicker(label, font);

  /// <summary>One of nine points of a box, picked on a grid like Element's Grow from.</summary>
  public static View AnchorPicker(string label, Binding<Anchor> anchor) => Parts.AnchorPicker(label, anchor);

  /// <summary>
  /// A shortcut, set the way Element's own are: click, then press a key with at
  /// most one modifier; Esc cancels and the × clears it.
  /// </summary>
  public static View ShortcutField(string label, Binding<Shortcut> shortcut) => Parts.ShortcutField(label, shortcut);

  // A preview of other settings (EditorViewModel.Preview): the JSON of those settings, made again after each edit.
  internal static View VariantPreview(Func<string> settings) => Parts.VariantPreview(settings);

  // Element draws the parts of the toolbar or editing screen being made; it
  // sets this while either is shown.
  internal static IEditorParts Host { get; set; }

  private static IEditorParts Parts =>
    Host
    ?? throw new InvalidOperationException(
      "Element's parts are made only inside OverlayElement<T>.Toolbar and OverlayElement<T>.Editor, while Element shows them."
    );
}

/// <summary>
/// Draws <see cref="EditorParts"/> for one toolbar or editing screen; only
/// Element implements it. A part that doesn't belong there throws an
/// <see cref="InvalidOperationException"/> saying where it does.
/// </summary>
internal interface IEditorParts
{
  View Bar(View[] content);

  View Separator();

  View GrowFromButton();

  View Grip();

  View EditButton();

  View StandardEditor(View[] rows);

  View Header();

  View Title();

  View CancelButton();

  View DoneButton();

  View UndoButton();

  View RedoButton();

  View Preview();

  View VariantPreview(Func<string> settings);

  View Inspector(View[] rows);

  View ColorPicker(string label, Binding<Color> color, bool opacity);

  View PaintPicker(string label, Binding<Paint> paint, bool gradient);

  View FontPicker(string label, Binding<string> font);

  View AnchorPicker(string label, Binding<Anchor> anchor);

  View ShortcutField(string label, Binding<Shortcut> shortcut);
}
