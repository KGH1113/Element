using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// A storage's field drawn as the column's fields are, at the panel's
/// <see cref="StorageLook.FieldScale"/>: what it holds as chips, wrapping onto
/// a second line when long, then what a calculation works out to; lit with
/// its outline while open.
/// </summary>
internal sealed class StorageFieldView : View<StorageFieldViewModel>
{
  public StorageFieldView(StorageFieldViewModel vm)
    : base(vm) { }

  public override View Body =>
    Button(
        Flow(
            S(4),
            ForEach(
              () => VM.Chips.Value,
              chip => chip.Identity,
              chip => new FieldChipView(chip, scale: StorageLook.FieldScale)
            ),
            Text(() => VM.Result.Value)
              .Font(Font.Caption.Sized(S(13)).Bolded())
              .Foreground(UiPalette.SoftAccent)
              .LineLimit(1)
              .Frame(height: S(FieldChipView.Height))
              .Hidden(() => VM.Result.Value.Length == 0)
          )
          .Padding(new Insets(S(7), S(8), S(7), S(8)))
          .Frame(maxWidth: float.PositiveInfinity, minHeight: StorageLook.FieldHeight, alignment: Alignment.Leading),
        () => VM.Click,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => VM.Fill.Value, StorageLook.FieldRadius))
      .Overlay(
        RoundedRectangle(StorageLook.FieldRadius).Stroke(() => VM.Edge.Value, FieldLook.Edge).AllowsHitTesting(false)
      )
      .Named(VM.Name);

  private static float S(float size) => FieldChipView.Scaled(size, StorageLook.FieldScale);
}
