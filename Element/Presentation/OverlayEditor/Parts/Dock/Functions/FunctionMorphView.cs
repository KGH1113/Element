using System;
using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// Inside a function's slot, the function's own input method stays and
/// opens up: its rows, drawn low and in their order (<see cref="FunctionMorphBands"/>),
/// part under the row that holds the slot, and the slot's input method, laid
/// out as it always is, fills the room between. Over them a key back out
/// and the function's name. Another slot is a press on it; the layout opens
/// under that one instead.
/// </summary>
internal sealed class FunctionMorphView : View<FunctionFormViewModel>
{
  /// <summary>The key back out and the function's name, over its rows.</summary>
  public const float HeadHeight = 24,
    Spacing = 6;

  private readonly Func<float, View> _opening;
  private readonly Func<float> _natural;
  private readonly UiColor _keyHover = UiPalette.Wash(UiPalette.EditorDim, .21f);

  /// <param name="opening">The slot's input method, given the height it has.</param>
  /// <param name="natural">How tall that input method is on its own; infinity for one that fills what it has.</param>
  public FunctionMorphView(FunctionFormViewModel vm, Func<float, View> opening, Func<float> natural)
    : base(vm)
  {
    _opening = opening;
    _natural = natural;
  }

  public override View Body =>
    // Made again only when the function, the slot it is in, how many slots it has or the slot's input method change.
    Switch(() => VM.Key.Value + "|" + VM.In.Value + "|" + VM.Slots.Value.Length + "|" + VM.Opening.Value, _ => Layout().Shape(VM))
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Frame(width: Width, height: KeypadView.MethodHeight, alignment: Alignment.Top)
      .Named("Function morph");

  private View Layout()
  {
    MorphBand[] bands = FunctionMorphBands.Of(VM);
    int open = VM.In.Value;
    // The input method opens under the row that holds the slot; under the last when none does.
    int under = bands.Length - 1;
    for (int i = 0; i < bands.Length; i++)
      if (bands[i].Holds(open))
      {
        under = i;
        break;
      }
    float taken = HeadHeight;
    foreach (MorphBand band in bands)
      taken += Spacing + band.Height;
    // As much room as the input method takes on its own; one that fills its place has all there is. What is left
    // stays under the function's last row.
    float room = Math.Min(_natural(), Math.Max(120, KeypadView.MethodHeight - taken - Spacing));
    View[] rows = new View[bands.Length + 2];
    rows[0] = Head();
    int at = 1;
    for (int i = 0; i < bands.Length; i++)
    {
      rows[at++] = bands[i].View.Frame(width: Width, height: bands[i].Height);
      if (i == under)
        rows[at++] = _opening(room).Frame(width: Width, height: room, alignment: Alignment.Top);
    }
    return VStack(spacing: Spacing, HAlignment.Center, rows).Frame(width: Width, height: KeypadView.MethodHeight, alignment: Alignment.Top);
  }

  // Back out to the whole function, and what it is.
  private View Head()
  {
    string name = OverlayFunctions.TryGet(VM.Key.Value, out OverlayFunction function) ? FunctionNames.Name(function) : "";
    return HStack(
        spacing: 8,
        Button(
            Image(ElementIcons.Of(UiIconKind.Back), 12).Foreground(Colors.Foreground).Frame(width: HeadHeight, height: HeadHeight),
            () => VM.Leave,
            ButtonStyle.Plain
          )
          .ButtonStyle(new ButtonSurfaceStyle(FieldLook.Chip, HeadHeight / 2, hovered: _keyHover))
          .Named("Function back")
          .Frame(width: HeadHeight, height: HeadHeight),
        Switch(() => VM.Gives.Value, type => TypeMarks.FunctionMark(type, 16)),
        Text(name).Font(Font.Caption.Sized(13).Bolded()).Foreground(Muted).LineLimit(1),
        Spacer()
      )
      .Frame(width: Width, height: HeadHeight);
  }
}
