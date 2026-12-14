using System;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>
/// The list to pick another element's storage from, drawn as the order
/// panel lists elements: each element by its mark and name, its storages as
/// rows under it with their type, name and what they hold now. The dock's
/// input method presses them; the function's card draws the same list,
/// small. With no other element keeping a storage, the layers mark and a
/// few words.
/// </summary>
internal static class StorageParts
{
  private const float RowHeight = 36,
    Indent = 18;

  private static readonly UiColor RowFill = UiPalette.Wash(UiPalette.EditorDim, .085f);
  private static readonly UiColor RowHover = UiPalette.Wash(UiPalette.EditorDim, .13f);
  private static readonly UiColor MarkFill = UiPalette.Wash(UiPalette.EditorDim, .12f);

  /// <param name="groups">The elements and their storages, read again as they change.</param>
  /// <param name="pick">Puts the storage pressed in.</param>
  public static View List(State<StorageGroup[]> groups, Action<OverlayValueDefinition> pick, float height) =>
    ZStack(
        Alignment.Top,
        ScrollView(
            VStack(
              spacing: 4,
              HAlignment.Leading,
              ForEach(() => groups.Value, group => group.Element, group => Group(group.Value, pick))
            )
          )
          .Named("Storage list")
          .Frame(width: KeypadView.Width, height: height, alignment: Alignment.Top),
        Empty().Opacity(() => groups.Value.Length == 0 ? 1f : 0f).AllowsHitTesting(false)
      )
      .Frame(width: KeypadView.Width, height: height, alignment: Alignment.Top);

  private static View Empty() =>
    VStack(
        spacing: 10,
        Image(ElementIcons.Of(UiIconKind.Layers), 26).Foreground(UiPalette.Muted),
        Text(L("저장공간 없음", "No storages"))
          .Font(Font.Body.Sized(15))
          .Foreground(UiPalette.Muted)
          .LineLimit(1)
          .Named("Storage list empty")
      )
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity);

  private static View Group(StorageGroup group, Action<OverlayValueDefinition> pick)
  {
    View[] rows = new View[group.Storages.Length + 1];
    rows[0] = HStack(
        spacing: 8,
        Image(ElementIcons.Of(IconOf(group.Kind)), 12)
          .Foreground(UiPalette.Muted)
          .Frame(width: 20, height: 20)
          .Background(MarkFill, 6),
        Text(group.Name).Font(Font.Caption.Sized(13).Bolded()).Foreground(UiPalette.Muted).LineLimit(1)
      )
      .Padding(new Insets(6, 8, 2, 8))
      .Frame(maxWidth: float.PositiveInfinity, height: 32, alignment: Alignment.Leading);
    for (int i = 0; i < group.Storages.Length; i++)
      rows[i + 1] = Row(group.Storages[i], group.Readings[i], pick);
    return VStack(spacing: 4, HAlignment.Leading, rows).Frame(width: KeypadView.Width, alignment: Alignment.TopLeading);
  }

  private static View Row(OverlayValueDefinition storage, string reading, Action<OverlayValueDefinition> pick) =>
    Button(
        HStack(
            spacing: 8,
            TypeMarks.Mark(OverlayVariableTypes.TypeOf(storage), 18),
            Text(storage.KoreanName).Font(Font.Body.Sized(14)).Foreground(UiPalette.Foreground).LineLimit(1),
            Spacer(),
            Text(reading).Font(Font.Body.Sized(14).Bolded()).Foreground(UiPalette.SoftAccent).LineLimit(1)
          )
          .Padding(new Insets(0, 10, 0, 12))
          .Frame(maxWidth: float.PositiveInfinity, height: RowHeight),
        () => pick?.Invoke(storage),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(RowFill, 10, hovered: RowHover))
      .Named("Storage " + storage.Key)
      .Padding(new Insets(0, Indent, 0, 0));

  private static UiIconKind IconOf(string kind) =>
    kind switch
    {
      Configuration.Overlay.OverlayElementKinds.Text => UiIconKind.Text,
      Configuration.Overlay.OverlayElementKinds.Shape => UiIconKind.Shape,
      _ => UiIconKind.Layers,
    };
}
