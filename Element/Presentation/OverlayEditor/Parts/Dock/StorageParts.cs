using System;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>
/// The list to pick another element's storage from: each element by its
/// name, its storages as keys under it. The dock's input method presses
/// them; the function's card draws the same list, small, taking no press.
/// With no other element keeping a storage, the layers mark and a few words.
/// </summary>
internal static class StorageParts
{
  /// <param name="groups">The elements and their storages, read again as they change.</param>
  /// <param name="pick">Puts the storage pressed in.</param>
  public static View List(State<StorageGroup[]> groups, Action<OverlayValueDefinition> pick, float height) =>
    ZStack(
        Alignment.Top,
        ScrollView(
            VStack(
              spacing: 10,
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
    View[] storages = new View[group.Storages.Length];
    for (int i = 0; i < storages.Length; i++)
      storages[i] = Key(group.Storages[i], pick);
    return VStack(
        spacing: 6,
        HAlignment.Leading,
        HStack(
          spacing: 6,
          Image(ElementIcons.Of(UiIconKind.Layers), 14).Foreground(UiPalette.Muted),
          Text(group.Name).Font(Font.Caption.Sized(13).Bolded()).Foreground(UiPalette.Muted).LineLimit(1)
        ),
        Flow(6, storages)
      )
      .Padding(new Insets(10, 12, 10, 12))
      .Frame(width: KeypadView.Width, alignment: Alignment.TopLeading)
      .Background(UiPalette.Wash(UiPalette.EditorDim, .04f), 14);
  }

  private static View Key(OverlayValueDefinition storage, Action<OverlayValueDefinition> pick) =>
    Button(
        HStack(
            spacing: 6,
            TypeMarks.Mark(OverlayVariableTypes.TypeOf(storage), 16),
            Text(storage.KoreanName).Font(Font.Caption.Sized(13)).LineLimit(1)
          )
          .Padding(new Insets(0, 8, 0, 10))
          .Frame(height: 32),
        () => pick?.Invoke(storage),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(UiPalette.EditorControl, 10, hovered: UiPalette.Wash(UiPalette.EditorDim, .1f)))
      .Named("Storage " + storage.Key);
}
