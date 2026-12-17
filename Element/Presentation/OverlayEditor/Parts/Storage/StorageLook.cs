using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// How the storage panel is drawn: a card for each storage a little lighter
/// than the dimmed editor, its fields lighter again, as the property column's.
/// </summary>
internal static class StorageLook
{
  public const float CardRadius = 14,
    CardPadding = 10,
    FieldRadius = 10,
    FieldHeight = 36,
    LabelWidth = 58,
    Gap = 5,
    HeaderHeight = 30,
    Remove = 22,
    MenuWidth = 344,
    MenuRow = 32;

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
