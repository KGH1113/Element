using System;
using Element.Presentation.Localization;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using ElementKit;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.EditorControls;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.ModEditor;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>
/// Element's parts in a mod element's toolbar (<see cref="EditorParts"/>):
/// the bar's look, its grip and separator, the Edit button, Grow from and the
/// pickers, each bound to the selected element. The editing screen's parts
/// belong on the editing screen and say so.
/// </summary>
internal sealed class ModToolbarParts : IEditorParts
{
  private readonly ModBarViewModel _bar;
  private readonly ModPickerContext _pickers;

  public ModToolbarParts(ModBarViewModel bar, ModPickerContext pickers)
  {
    _bar = bar;
    _pickers = pickers;
  }

  public View Bar(View[] content) => BarPanel(content);

  public View Separator() => EditorControls.Separator();

  public View Grip() => EditorControls.Grip("Drag element toolbar");

  // Nothing to open without an editing screen: an If that never shows takes no room in a row.
  public View EditButton() =>
    _bar.Editable
      ? WideButton(T.Toolbar.EditElement, "Edit mod element", () => _bar.Edit, 172, 40, ButtonStyle.Prominent)
        .Hint(T.Toolbar.EditElementHint)
      : If(() => false, () => null);

  // As wide as its words: "Grow from  Bottom right" doesn't fit a toolbar button's usual width.
  public View GrowFromButton() =>
    Button(
        HStack(
            spacing: 6,
            Image(ElementIcons.Of(UiIconKind.GrowFrom), 18),
            Text(Strings.Common.GrowFrom).LineLimit(1),
            Text(() => _bar.Growth.Value).Foreground(Colors.Muted).LineLimit(1)
          )
          .Padding(new Insets(0, 14, 0, 14))
          .Frame(minWidth: 132),
        () => _bar.GrowFrom
      )
      .Named("Grow from")
      .Frame(height: 40);

  public View StandardEditor(View[] rows) => throw EditorOnly(nameof(StandardEditor));

  public View Header() => throw EditorOnly(nameof(Header));

  public View Title() => throw EditorOnly(nameof(Title));

  public View CancelButton() => throw EditorOnly(nameof(CancelButton));

  public View DoneButton() => throw EditorOnly(nameof(DoneButton));

  public View UndoButton() => throw EditorOnly(nameof(UndoButton));

  public View RedoButton() => throw EditorOnly(nameof(RedoButton));

  public View Preview() => throw EditorOnly(nameof(Preview));

  public View Inspector(View[] rows) => throw EditorOnly(nameof(Inspector));

  public View VariantPreview(Func<string> settings) => throw EditorOnly("vm.Preview", "");

  // In a toolbar the pickers are small buttons; their tools open over the bar (ModToolOpener).
  public View ColorPicker(string label, Binding<Color> color, bool opacity) =>
    ModParts.ColorPicker(label, color, opacity, _pickers);

  public View PaintPicker(string label, Binding<ElementKit.Paint> paint, bool gradient) =>
    ModParts.PaintPicker(label, paint, _pickers, gradient);

  public View FontPicker(string label, Binding<string> font) => ModParts.FontPicker(label, font, _pickers);

  public View AnchorPicker(string label, Binding<Anchor> anchor) => ModParts.AnchorPicker(label, anchor, _pickers);

  public View ShortcutField(string label, Binding<ElementKit.Shortcut> shortcut) =>
    ModParts.ShortcutField(label, shortcut, _pickers);

  private static InvalidOperationException EditorOnly(string part, string owner = "EditorParts.") =>
    new(owner + part + "() belongs on the editing screen: use it inside OverlayElement<T>.Editor, not in a toolbar.");
}
