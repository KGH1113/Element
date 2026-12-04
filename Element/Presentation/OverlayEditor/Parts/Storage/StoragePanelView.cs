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
/// The storage panel, left of the preview: "저장공간" and "+" at its head,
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
              ForEach(() => VM.Cards.Value, card => card.Key, card => new StorageCardView(card))
            )
          )
          .Configure<ScrollRect>(scroll =>
          {
            scroll.scrollSensitivity = 34;
            scroll.inertia = !EnvironmentValue(EditorEnvironment.ReduceMotion);
          })
          .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
          .Named("Storage rows")
          .Frame(maxWidth: float.PositiveInfinity, maxHeight: _most - HeadHeight - HeadGap, alignment: Alignment.TopLeading)
      ),
      StorageTypeMenu.Of("Storage types", type => VM.Add(type))
        .Offset(0, HeadHeight + 6)
        .Hidden(() => !VM.AddMenuOpen.Value)
    );

  private View Head() =>
    HStack(
        spacing: 8,
        Text(L("저장공간", "Storage")).Font(Font.Caption.Sized(13).Bolded()).Foreground(UiPalette.Muted).LineLimit(1),
        Spacer(),
        Button(Image(ElementIcons.Of(UiIconKind.Add), 16).Foreground(UiPalette.Foreground), () => VM.ToggleAdd, ButtonStyle.Plain)
          .ButtonStyle(
            new ButtonSurfaceStyle(
              () => VM.AddMenuOpen.Value ? StorageLook.Raised : StorageLook.FieldFill,
              9,
              hovered: StorageLook.Raised
            )
          )
          .Named("Storage add")
          .Frame(width: HeadHeight, height: HeadHeight)
      )
      .Frame(maxWidth: float.PositiveInfinity, height: HeadHeight);
}
