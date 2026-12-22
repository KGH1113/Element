using System;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.EditorBar;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementKit;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Strings = Element.Presentation.Localization.Strings;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// Element's parts on a mod's editing screen (<see cref="EditorParts"/>),
/// bound to the element being edited: the header and its buttons, undo, Grow
/// from, the live preview, property columns, the pickers, and Element's own
/// screen made of them. The toolbar's grip and Edit belong in a toolbar and say so.
/// </summary>
internal sealed class ModEditorParts : IEditorParts
{
  // From the last row to the screen's bottom, under the column.
  private const float BottomGap = 16;

  private readonly IModEditorSurface _surface;

  public ModEditorParts(IModEditorSurface surface) => _surface = surface;

  public View Bar(View[] content) => EditorControls.BarPanel(content);

  public View Separator() => EditorControls.Separator();

  // The capsule bar the text and shape editors float over their preview, with Grow from in it.
  public View GrowFromButton() =>
    HStack(new PropertyButtonView(_surface.Grow))
      .Padding((EditorBarPanel.Height - PropertyButtonView.Height) * .5f)
      .Background(Capsule().Fill(UiPalette.Bar).Named("Element bar"));

  public View Grip() => throw ToolbarOnly(nameof(Grip));

  public View EditButton() => throw ToolbarOnly(nameof(EditButton));

  /// <summary>
  /// The screen as Element's own editors lay it out: the header along the
  /// top as wide as the content, Grow from over the preview, and the column
  /// at the content's right end from under the header to the bottom.
  /// </summary>
  public View StandardEditor(View[] rows)
  {
    float left = _surface.ContentLeft,
      content = _surface.ContentWidth,
      margin = EditorFramePanel.Margin;
    float columnY = EditorFramePanel.TopBar + InspectorPanel.Gap,
      barY = EditorFramePanel.TopBar + 8,
      previewY = barY + EditorBarPanel.Height + 24;
    float previewHeight = Mathf.Max(80, _surface.Height - previewY - margin);
    return ZStack(
        Alignment.TopLeading,
        Header().Frame(width: content).Padding(new Insets(0, left, 0, 0)),
        HStack(
            24,
            VAlignment.Top,
            ZStack(
                Alignment.TopLeading,
                GrowFromButton().Frame(maxWidth: float.PositiveInfinity).Padding(new Insets(barY, 0, 0, 0)),
                Preview().Frame(height: previewHeight).Padding(new Insets(previewY, 0, 0, 0))
              )
              .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading),
            Inspector(rows)
              .Frame(height: Mathf.Max(80, _surface.Height - columnY - BottomGap))
              .Padding(new Insets(columnY, 0, 0, 0))
          )
          .Frame(width: left + content - margin, alignment: Alignment.TopLeading)
          .Padding(new Insets(0, margin, 0, 0))
      )
      .Frame(width: _surface.Width, height: _surface.Height, alignment: Alignment.TopLeading);
  }

  // Named by a clear backdrop: a stack draws nothing of its own to name.
  public View Header() =>
    new EditorFrameView(_surface.Header)
      .Background(Rectangle().Fill(Color.clear).Named("Header"))
      .OnAppear(() => _surface.HeaderShown(true))
      .OnDisappear(() => _surface.HeaderShown(false));

  public View Title() => EditorFrameView.TitleText(_surface.Header);

  public View CancelButton() => EditorFrameView.CancelButton(_surface.Header);

  public View DoneButton() => EditorFrameView.DoneButton(_surface.Header);

  // The view model read straight, so the buttons follow whether there is anything to take back.
  public View UndoButton()
  {
    ModHistoryViewModel history = _surface.Commands;
    return EditorControls.IconButton(UiIconKind.Undo, "Undo", Strings.Common.Undo, () => history.Undo, 36);
  }

  public View RedoButton()
  {
    ModHistoryViewModel history = _surface.Commands;
    return EditorControls.IconButton(UiIconKind.Redo, "Redo", Strings.Common.Redo, () => history.Redo, 36);
  }

  public View Preview() =>
    new ModPreviewView(_surface).Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity);

  public View VariantPreview(System.Func<string> settings) =>
    new ModPreviewView(_surface, settings).Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity);

  // One view is the column's content as the mod wrote it; several stand one under another.
  public View Inspector(View[] rows) =>
    new ModInspectorView(_surface, rows.Length == 1 ? rows[0] : VStack(rows)).Frame(maxHeight: float.PositiveInfinity);

  public View ColorPicker(string label, Binding<Color> color, bool opacity) =>
    ModParts.ColorPicker(label, color, opacity, _surface.Pickers);

  public View PaintPicker(string label, Binding<ElementKit.Paint> paint, bool gradient) =>
    ModParts.PaintPicker(label, paint, _surface.Pickers, gradient);

  public View FontPicker(string label, Binding<string> font) => ModParts.FontPicker(label, font, _surface.Pickers);

  public View AnchorPicker(string label, Binding<Anchor> anchor) =>
    ModParts.AnchorPicker(label, anchor, _surface.Pickers);

  public View ShortcutField(string label, Binding<ElementKit.Shortcut> shortcut) =>
    ModParts.ShortcutField(label, shortcut, _surface.Pickers);

  private static InvalidOperationException ToolbarOnly(string part) =>
    new(
      "EditorParts."
        + part
        + "() belongs in a toolbar: use it inside OverlayElement<T>.Toolbar, not on the editing screen."
    );
}
