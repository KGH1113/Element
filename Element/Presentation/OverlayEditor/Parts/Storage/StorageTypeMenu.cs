using System;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// The list of what a storage can hold, each its mark and name, standing
/// over the panel under what opened it: "+" for a new storage, a card's
/// mark to change what it holds. A press picks one and closes it.
/// </summary>
internal static class StorageTypeMenu
{
  /// <param name="name">Names the menu, and each row after it ("Storage types number"): the checks find them by this.</param>
  public static View Of(string name, Action<OverlayValueType> pick)
  {
    View[] rows = new View[OverlayStorageTypes.Offered.Length];
    for (int i = 0; i < rows.Length; i++)
    {
      OverlayValueType type = OverlayStorageTypes.Offered[i];
      rows[i] = Button(
          HStack(
              spacing: 9,
              TypeMarks.Mark(type, 18),
              Text(Label(type)).Font(Font.Body.Sized(14)).Foreground(UiPalette.Foreground).LineLimit(1),
              Spacer()
            )
            .Padding(new Insets(0, 8, 0, 8))
            .Frame(maxWidth: float.PositiveInfinity, height: StorageLook.MenuRow),
          () => pick(type),
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(StorageLook.Clear, 8, hovered: StorageLook.Raised))
        .Named(name + " " + OverlayStorageTypes.Name(type));
    }
    // The stack draws nothing: its fill carries the name.
    return Grid(2, 2, rows)
      .Padding(new Insets(5, 5, 5, 5))
      .Frame(width: StorageLook.MenuWidth, height: ((rows.Length + 1) / 2) * (StorageLook.MenuRow + 2) + 8)
      .Background(RoundedRectangle(12).Fill(StorageLook.Menu).Named(name))
      .Overlay(RoundedRectangle(12).Stroke(() => StorageLook.MenuEdge, 1).AllowsHitTesting(false));
  }

  /// <summary>What the list calls <paramref name="type"/>.</summary>
  public static string Label(OverlayValueType type) =>
    type switch
    {
      OverlayValueType.Text => L("글자", "Text"),
      OverlayValueType.Bool => L("참·거짓", "True or false"),
      OverlayValueType.Color => L("색", "Color"),
      OverlayValueType.Time => L("시각", "Time"),
      OverlayValueType.Key => L("키", "Key"),
      OverlayValueType.List => L("리스트", "List"),
      _ => L("숫자", "Number"),
    };
}
