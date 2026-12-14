using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Declarative.Controls;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// A list drawn as a list: its items in [ ], one after another, wrapping
/// when long. 포함 lights the items that are the value it looks for; 개수
/// numbers them.
/// </summary>
internal static class ListParts
{
  public const float ItemHeight = 38;

  private static readonly UiColor ItemFill = UiPalette.Wash(UiPalette.EditorDim, .12f);
  private static readonly UiColor Badge = UiPalette.Wash(UiPalette.EditorDim, .2f);

  /// <summary>The items of the list in the function's first slot now, in [ ].</summary>
  public static View Strip(FunctionFormViewModel vm, bool numbered)
  {
    // The highlight color as it is now: the dock is made again when it changes.
    UiColor accent = UiPalette.SoftAccent,
      hit = Color.Lerp(ItemFill.Literal, UiPalette.SoftAccent, .25f);
    return HStack(
        spacing: 6,
        Bracket("[").Named("List open"),
        Flow(
            8,
            ForEach(() => vm.Listed.Value, item => item.Index, item => Item(item, numbered, accent, hit))
          )
          .Frame(maxWidth: KeypadView.Width - 64),
        Bracket("]")
      );
  }

  /// <summary>A bracket around the items, light and tall.</summary>
  public static View Bracket(string text) =>
    Text(text).Font(Font.Body.Sized(40)).Foreground(UiPalette.Wash(UiPalette.EditorDim, .35f)).LineLimit(1);

  private static View Item(ItemSlot<ListedItem> item, bool numbered, UiColor accent, UiColor hit)
  {
    View face = Text(() => item.Value.Text)
      .Font(Font.Body.Sized(16).Bolded())
      .Foreground(() => item.Value.Hit ? (UiColor)new Color(1, .85f, .68f) : (UiColor)UiPalette.Foreground)
      .LineLimit(1)
      .Padding(new Insets(0, 11, 0, 11))
      .Frame(minWidth: ItemHeight, height: ItemHeight)
      .Background(RoundedRectangle(10).Fill(() => item.Value.Hit ? hit : ItemFill))
      .Overlay(RoundedRectangle(10).Stroke(() => item.Value.Hit ? accent : FieldLook.Clear, 2).AllowsHitTesting(false));
    if (!numbered)
      return face;
    return face.Overlay(
      Text(() => (item.Value.Index + 1).ToString())
        .Font(Font.Caption.Sized(10).Bolded())
        .Foreground(Muted)
        .TextAlignment(TextAlign.Center)
        .Frame(width: 17, height: 17)
        .Background(Circle().Fill(Badge))
        .Offset(-6, -7),
      Alignment.TopLeading
    );
  }
}
