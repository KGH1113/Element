using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// One storage's card: its head (mark, name, what it holds now, and its ✕
/// while pointed at), the types to change it to while they are listed, 처음,
/// its conditions, and "+ 조건".
/// </summary>
internal sealed class StorageCardView : View<StorageCardViewModel>
{
  public StorageCardView(ItemSlot<StorageCardViewModel> slot)
    : base(slot) { }

  public override View Body =>
    VStack(
        spacing: StorageLook.Gap,
        HAlignment.Leading,
        Head(),
        If(
          () => VM.TypeMenuOpen.Value,
          () =>
            StorageTypeMenu
              .Of("Storage " + VM.Key + " types", type => VM.PickType(type))
              .Padding(new Insets(0, 0, 4, 0))
        ),
        HStack(
          spacing: 6,
          Label(L("처음", "First")).Frame(width: StorageLook.LabelWidth, alignment: Alignment.Leading),
          Switch(() => VM.Initial, initial => new StorageFieldView(initial))
        ),
        ForEach(() => VM.Rules, rule => rule.Id, rule => new StorageRuleView(rule)),
        AddRule()
      )
      .Padding(new Insets(StorageLook.CardPadding, StorageLook.CardPadding, 8, StorageLook.CardPadding))
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
      .Background(RoundedRectangle(StorageLook.CardRadius).Fill(StorageLook.CardFill).Named("Storage card " + VM.Key))
      .Overlay(RoundedRectangle(StorageLook.CardRadius).Stroke(() => StorageLook.CardEdge, 1).AllowsHitTesting(false))
      .OnHover(hovered => VM.Hovered.Value = hovered);

  // The mark (a press lists the types), the name (a press renames it), what it holds now, and the ✕.
  private View Head() =>
    HStack(
        spacing: 8,
        Button(TypeMarks.Mark(() => VM.Type, 24), () => VM.ToggleTypes, ButtonStyle.Plain)
          .ButtonStyle(new ButtonSurfaceStyle(StorageLook.Clear, 8, hovered: StorageLook.Raised))
          .Named("Storage " + VM.Key + " type")
          .Frame(width: 28, height: 28),
        If(
          () => VM.Renaming.Value,
          () =>
            TextField(Bind(() => VM.RenameText))
              .CharacterLimit(40)
              .OnEditEnded((_, cancelled) => VM.EndRename(cancelled))
              .FocusOn(() => VM.Renaming.Value ? 1 : 0)
              .Named("Storage " + VM.Key + " rename")
              .Frame(maxWidth: float.PositiveInfinity, height: StorageLook.HeaderHeight),
          () =>
            Button(
                Text(() => VM.Name).Font(StorageLook.Name).Foreground(UiPalette.Foreground).LineLimit(1),
                () => VM.StartRename,
                ButtonStyle.Plain
              )
              .Named("Storage " + VM.Key + " name")
              .Frame(maxWidth: float.PositiveInfinity, height: StorageLook.HeaderHeight, alignment: Alignment.Leading)
        ),
        Text(() => VM.Now.Value)
          .Font(StorageLook.Name)
          .Foreground(UiPalette.SoftAccent)
          .LineLimit(1)
          .Frame(maxWidth: 136, alignment: Alignment.Trailing)
          .Named("Storage " + VM.Key + " now"),
        Button(
            Image(ElementIcons.Of(UiIconKind.Close), 12).Foreground(UiPalette.Muted),
            () => VM.Remove,
            ButtonStyle.Plain
          )
          .ButtonStyle(
            new ButtonSurfaceStyle(StorageLook.Raised, StorageLook.Remove / 2, hovered: StorageLook.MenuEdge)
          )
          .Named("Storage " + VM.Key + " remove")
          .Frame(width: StorageLook.Remove, height: StorageLook.Remove)
          // Its place is kept, so what the head holds doesn't move when it shows.
          .Opacity(() => VM.Hovered.Value ? 1f : 0f)
          .Disabled(() => !VM.Hovered.Value)
      )
      .Frame(maxWidth: float.PositiveInfinity, height: StorageLook.HeaderHeight);

  private View AddRule() =>
    Button(
        HStack(
            spacing: 6,
            Image(ElementIcons.Of(UiIconKind.Add), 14).Foreground(UiPalette.Muted),
            Text(L("조건", "Condition")).Font(StorageLook.Label).Foreground(UiPalette.Muted).LineLimit(1)
          )
          .Padding(new Insets(0, 9, 0, 12))
          .Frame(height: 32),
        () => VM.AddRule,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(StorageLook.Clear, 9, hovered: StorageLook.FieldFill))
      .Named("Storage " + VM.Key + " add rule")
      .Padding(new Insets(0, StorageLook.LabelWidth + 4, 0, 0));

  private static View Label(string text) =>
    Text(text).Font(StorageLook.Label).Foreground(UiPalette.Muted).LineLimit(1);
}
