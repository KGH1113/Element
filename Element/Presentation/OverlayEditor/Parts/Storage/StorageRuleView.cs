using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using T = Element.Presentation.Localization.Strings.Storage;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// A condition in two lines: its number and 만약 over the →. Pointed at, it
/// is washed lighter, its number lights and its ✕ shows at the end of its
/// first line (the place is kept, so nothing moves); the number carries it,
/// and another condition of the storage takes it in its place.
/// </summary>
internal sealed class StorageRuleView : View<StorageRuleViewModel>
{
  public StorageRuleView(ItemSlot<StorageRuleViewModel> slot)
    : base(slot) { }

  public override View Body =>
    VStack(
        spacing: 4,
        HStack(
          spacing: 6,
          HStack(spacing: 5, Number(), Label(T.Card.IfLabel))
            .Frame(width: StorageLook.LabelWidth, alignment: Alignment.Leading),
          Switch(() => VM.When, when => new StorageFieldView(when)),
          Remove()
        ),
        HStack(
          spacing: 6,
          Label("→")
            .Padding(new Insets(0, 0, 0, 8))
            .Frame(width: StorageLook.LabelWidth, alignment: Alignment.Trailing),
          Switch(() => VM.Value, value => new StorageFieldView(value)),
          Spacer().Frame(width: StorageLook.Remove, height: StorageLook.Remove)
        )
      )
      .Padding(new Insets(3, 2, 3, 3))
      .Background(
        RoundedRectangle(StorageLook.FieldRadius + 2)
          .Fill(() => VM.Hovered.Value || VM.Targeted.Value ? StorageLook.RuleHover : StorageLook.Clear)
          .Named("Storage rule " + VM.Id)
      )
      .OnHover(hovered => VM.Hovered.Value = hovered)
      .DropDestination<StorageRuleDrag>(
        drag => VM.Over(drag),
        drag => VM.Drop(drag),
        state => VM.Targeted.Value = state == DropState.Accepts
      );

  private static View Label(string text) => Text(text).Font(StorageLook.Label).Foreground(UiPalette.Muted).LineLimit(1);

  // The order it runs in; carried, it takes the condition to another place.
  private View Number() =>
    Text(VM.Number)
      .Font(StorageLook.Number)
      .Foreground(() => VM.Hovered.Value ? StorageLook.Ink : UiPalette.Muted)
      .TextAlignment(TextAlign.Center)
      .Frame(width: 20, height: 20)
      .Background(
        Circle()
          .Fill(() => VM.Hovered.Value ? (UiColor)UiPalette.Foreground : StorageLook.Raised)
          .Named("Storage rule " + VM.Id + " number")
      )
      .Draggable(() => VM.Drag(), Carried);

  private View Remove() =>
    Button(Image(ElementIcons.Of(UiIconKind.Close), 12).Foreground(UiPalette.Muted), () => VM.Remove, ButtonStyle.Plain)
      .ButtonStyle(new ButtonSurfaceStyle(StorageLook.Raised, StorageLook.Remove / 2, hovered: StorageLook.MenuEdge))
      .Named("Storage rule " + VM.Id + " remove")
      .Frame(width: StorageLook.Remove, height: StorageLook.Remove)
      .Opacity(() => VM.Hovered.Value ? 1f : 0f)
      .Disabled(() => !VM.Hovered.Value);

  // The carried condition beside the pointer: its number on an opaque pill.
  private static View Carried(StorageRuleDrag drag) =>
    Text(T.Card.CarriedCondition(drag.Rule + 1))
      .Font(StorageLook.Row)
      .Foreground(UiPalette.Foreground)
      .LineLimit(1)
      .Padding(new Insets(0, 16, 0, 16))
      .Frame(height: 36)
      .Background(UiPalette.Wash(UiPalette.EditorDim, .16f), 10, UiPalette.Accent);
}
