using Element.Domain.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Inspector;

/// <summary>
/// One property's row: what leads it (a swatch, an icon or letters), its
/// name, then on the right what it holds with its unit, its switch, or a
/// chevron for a row that opens a tool. The whole row is the button and
/// lights up while its tool is open or a dragged value is over it.
/// </summary>
internal sealed class InspectorRowView : View<PropertyButtonViewModel>
{
  public InspectorRowView(ItemSlot<PropertyButtonViewModel> slot)
    : base(slot) { }

  public override View Body
  {
    get
    {
      View row =
        VM.Parts.Length > 0
          ? PartsRow()
          : Button(Content(), () => VM.Click, ButtonStyle.Plain)
            .ButtonStyle(new ButtonSurfaceStyle(() => VM.Fill.Value, InspectorRowStyle.Radius))
            .Named(VM.Name);
      if (VM.IsField && VM.Parts.Length == 0)
        row = row.Overlay(
          RoundedRectangle(InspectorRowStyle.Radius).Stroke(() => VM.Edge.Value, FieldLook.Edge).AllowsHitTesting(false)
        );
      // A row that starts a group of the column carries the group's heading.
      return VStack(
        spacing: InspectorRowStyle.Gap,
        If(() => VM.Section.Value.Length > 0, () => InspectorRowStyle.Heading(() => VM.Section.Value)),
        row
      );
    }
  }

  private View Content() => VM.IsField ? FieldContent() : ButtonContent();

  // Fields sharing a row: its mark and name, then each part as a field of its own, lit while it is open.
  private View PartsRow()
  {
    View[] parts = new View[VM.Parts.Length];
    for (int i = 0; i < parts.Length; i++)
      parts[i] = Part(VM.Parts[i]).Padding(new Insets(0, i == 0 ? 0 : 6, 0, 0));
    return InspectorRowStyle
      .Of(
        VM.Field is { } type ? TypeMarks.Mark(type, 18) : null,
        InspectorRowStyle.Name(VM.Label, () => VM.Ink.Value),
        false,
        parts
      )
      // The row's fill carries its name: the stack itself draws nothing.
      .Background(RoundedRectangle(InspectorRowStyle.Radius).Fill(InspectorRowStyle.Fill).Named(VM.Name));
  }

  // One part: its letters (none when the row's name says it), then what it holds as chips and what that works out to.
  private static View Part(PropertyButtonViewModel part) =>
    Button(
        HStack(
            spacing: 4,
            part.Label.Length > 0 ? Text(part.Label).Font(Font.Caption.Sized(13)).Foreground(Colors.Muted).LineLimit(1) : null,
            HStack(spacing: 4, ForEach(() => part.Chips.Value, chip => chip.Identity, chip => new FieldChipView(chip))),
            Text(() => part.Result.Value)
              .Font(Font.Caption.Sized(13).Bolded())
              .Foreground(UiPalette.SoftAccent)
              .LineLimit(1)
              .Hidden(() => part.Result.Value.Length == 0)
          )
          .Padding(new Insets(0, 6, 0, 4))
          .Frame(height: InspectorRowStyle.Height - 10),
        () => part.Click,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => part.Fill.Value, InspectorRowStyle.Radius - 3))
      .Overlay(
        RoundedRectangle(InspectorRowStyle.Radius - 3).Stroke(() => part.Edge.Value, FieldLook.Edge).AllowsHitTesting(false)
      )
      .Named(part.Name);

  // A field (칸): its type's mark, its name, then what it holds as chips and what that works out to.
  private View FieldContent() =>
    InspectorRowStyle.Of(
      VM.Field is { } type ? TypeMarks.Mark(type, 18) : TypeMarks.Mark(VM.FieldGlyph, 18),
      InspectorRowStyle.Name(VM.Label, () => VM.Ink.Value),
      false,
      HStack(spacing: 4, ForEach(() => VM.Chips.Value, chip => chip.Identity, chip => new FieldChipView(chip))),
      Text(() => VM.Result.Value)
        .Font(Font.Caption.Sized(13).Bolded())
        .Foreground(UiPalette.SoftAccent)
        .LineLimit(1)
        .Padding(new Insets(0, 7, 0, 0))
        .Hidden(() => VM.Result.Value.Length == 0)
    );

  private View ButtonContent() =>
    InspectorRowStyle.Of(
      Lead(),
      InspectorRowStyle.Name(VM.Label, () => VM.Ink.Value),
      VM.Toggle,
      VM.ShowsValue ? InspectorRowStyle.Value(() => VM.ValueText.Value, () => VM.ValueInk.Value) : null,
      VM.Unit != null ? InspectorRowStyle.Unit(VM.Unit) : null,
      VM.Toggle ? new SwitchIndicator(() => VM.SwitchOn.Value, () => VM.Available.Value) : null,
      VM.Opens ? InspectorRowStyle.Chevron() : null
    );

  private View Lead()
  {
    if (VM.Swatch)
      return new SwatchDot(() => VM.SwatchColor.Value, () => VM.SwatchGradient.Value);
    if (VM.Icon is { } icon)
      return InspectorRowStyle.Icon(icon, () => VM.Ink.Value);
    return VM.Glyph != null ? InspectorRowStyle.Glyph(VM.Glyph) : null;
  }
}
