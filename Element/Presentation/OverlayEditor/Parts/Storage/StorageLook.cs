using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// How the storage panel is drawn: a card for each storage a little lighter
/// than the dimmed editor, its fields lighter again, as the property column's.
/// Its words are as big as the order panel's, the other panel on the canvas:
/// its head, names and types at 16, the labels beside the fields at 15. The
/// canvas is drawn smaller than the editors, so its fields grow with their
/// labels, from the property column's 13 to 15.
/// </summary>
internal static class StorageLook
{
  /// <summary>How much bigger than the property column's its fields are: their labels are 15 to the column's 13.</summary>
  public const float FieldScale = 15f / 13f;

  public const float CardRadius = 14,
    CardPadding = 10,
    LabelWidth = 60,
    Gap = 6,
    HeaderHeight = 32,
    Remove = 24,
    MenuWidth = 360,
    MenuRow = 36;

  /// <summary>A field as the property column draws it, 36 tall with corners of 10, at <see cref="FieldScale"/>.</summary>
  public static readonly float FieldHeight = FieldChipView.Scaled(36, FieldScale),
    FieldRadius = FieldChipView.Scaled(10, FieldScale);

  /// <summary>The panel's name at its head, as the order panel's.</summary>
  public static readonly Font Title = Font.Body.Sized(16);

  /// <summary>A storage's name and what it holds now, at the head of its card.</summary>
  public static readonly Font Name = Font.Body.Sized(16).Bolded();

  /// <summary>A row of the list of types, and what the panel says.</summary>
  public static readonly Font Row = Font.Body.Sized(16);

  /// <summary>처음, 만약 and → beside the fields, and + 조건.</summary>
  public static readonly Font Label = Font.Callout.Sized(15);

  /// <summary>A condition's number, on its round mark.</summary>
  public static readonly Font Number = Font.Caption.Sized(12).Bolded();

  public static readonly UiColor CardFill = UiPalette.Wash(UiPalette.EditorDim, .05f);
  public static readonly UiColor CardEdge = UiPalette.Wash(UiPalette.EditorDim, .09f);
  public static readonly UiColor FieldFill = UiPalette.Wash(UiPalette.EditorDim, .085f);
  public static readonly UiColor Raised = UiPalette.Wash(UiPalette.EditorDim, .13f);
  public static readonly UiColor RuleHover = UiPalette.Wash(UiPalette.EditorDim, .07f);
  public static readonly UiColor Menu = UiPalette.Wash(UiPalette.EditorDim, .1f);
  public static readonly UiColor MenuEdge = UiPalette.Wash(UiPalette.EditorDim, .17f);
  public static readonly UiColor Clear = new Color(0, 0, 0, 0);

  /// <summary>Dark letters on a light mark.</summary>
  public static readonly UiColor Ink = new Color(.06f, .06f, .06f);
}
