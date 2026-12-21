using System;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using Row = Element.Presentation.OverlayEditor.Parts.Inspector.InspectorRowStyle;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>Compact, aligned values, with a focus ring around just the editable part of each row.</summary>
internal sealed class KeyViewerColumnStyle : ModColumnStyle
{
  public KeyViewerColumnStyle(ModEditorColumn column, Func<string, float> measure)
    : base(column, measure) { }

  public override View TextField(TextFieldConfiguration field)
  {
    bool number = field.IsNumber;
    View input = KeyViewerField.Make(field.Field(), (number ? "Number " : "Text ") + field.Label, number ? 86 : 152);
    return Row.Of(
        number ? null : Row.Icon(UiIconKind.Edit, () => Colors.Muted),
        Row.Name(field.Label, () => Colors.Foreground),
        false,
        input
      )
      .Background(Row.Fill, Row.Radius);
  }
}
