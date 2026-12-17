using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using UnityEngine.UI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// The movable storage panel: "저장공간" and "+" at its head,
/// then a card for each storage. Cards past the panel's height scroll, a slim
/// bar and a fading edge saying more lies beyond. The types "+" lists stand
/// over the cards under it.
/// </summary>
internal sealed class StoragePanelView : View<StoragePanelViewModel>
{
  public const float HeadHeight = 30,
    HeadGap = 8;

  private readonly float _most;

  public StoragePanelView(StoragePanelViewModel vm, float most)
    : base(vm) => _most = most;

  public override View Body =>
    ZStack(
        Alignment.TopTrailing,
        VStack(
          spacing: HeadGap,
          HAlignment.Leading,
          Head(),
          ScrollView(
              VStack(
                spacing: 10,
                If(
                  () => VM.Notice.Value.Length > 0,
                  () =>
                    Text(() => VM.Notice.Value)
                      .Font(Font.Body.Sized(14))
                      .Foreground(UiPalette.Foreground)
                      .Padding(10)
                      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
                      .Background(StorageLook.Raised, 10)
                      .Named("Storage notice")
                ),
                If(
                  () => VM.Cards.Value.Length == 0 && !VM.AddMenuOpen.Value,
                  () =>
                    Text(L("+ 버튼으로 여러 요소에서 쓸 값을 추가하세요.", "Press + to add a value for all elements."))
                      .Font(Font.Body.Sized(14))
                      .Foreground(UiPalette.Muted)
                      .Frame(maxWidth: float.PositiveInfinity, minHeight: 72, alignment: Alignment.Center)
                ),
                ForEach(() => VM.Cards.Value, card => card, card => new StorageCardView(card))
              )
            )
            .Configure<ScrollRect>(scroll =>
            {
              scroll.scrollSensitivity = 34;
              scroll.inertia = !EnvironmentValue(EditorEnvironment.ReduceMotion);
            })
            .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
            .Named("Storage rows")
            .Frame(
              maxWidth: float.PositiveInfinity,
              maxHeight: _most - HeadHeight - HeadGap,
              alignment: Alignment.TopLeading
            )
        ),
        If(
          () => VM.AddMenuOpen.Value,
          () => StorageTypeMenu.Of("Storage types", type => VM.Add(type)).Padding(new Insets(HeadHeight + 6, 0, 0, 0))
        )
      )
      .Padding(12);

  private View Head() =>
    HStack(
        spacing: 8,
        EditorControls.Grip("Drag storage panel"),
        Text(L("저장공간", "Storage")).Font(Font.Body.Sized(15).Bolded()).Foreground(UiPalette.Foreground).LineLimit(1),
        Spacer(),
        Button(
            Image(ElementIcons.Of(UiIconKind.Add), 16).Foreground(UiPalette.Foreground),
            () => VM.ToggleAdd,
            ButtonStyle.Plain
          )
          .ButtonStyle(
            new ButtonSurfaceStyle(
              () => VM.AddMenuOpen.Value ? StorageLook.Raised : StorageLook.FieldFill,
              9,
              hovered: StorageLook.Raised
            )
          )
          .Named("Storage add")
          .Frame(width: HeadHeight, height: HeadHeight),
        Button(
            Image(ElementIcons.Of(UiIconKind.Close), 13).Foreground(UiPalette.Muted),
            () => VM.Close,
            ButtonStyle.Plain
          )
          .ButtonStyle(new ButtonSurfaceStyle(StorageLook.Clear, 9, hovered: StorageLook.Raised))
          .Named("Storage close")
          .Frame(width: HeadHeight, height: HeadHeight)
      )
      .Frame(maxWidth: float.PositiveInfinity, height: HeadHeight);
}
