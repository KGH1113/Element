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
  private readonly UiColor _keyHover = UiPalette.Wash(UiPalette.EditorDim, .21f);

  /// <param name="opening">The slot's input method, given the height it has.</param>
  public FunctionMorphView(FunctionFormViewModel vm, Func<float, View> opening)
    : base(vm)
  {
    _opening = opening;
  }

  public override View Body =>
    // Focus changes reuse the same controls, including across different rows.
    Switch(() => VM.Key.Value + "|" + VM.Slots.Value.Length, _ => Layout())
      // "No" is a shake, not a sentence.
      .Offset(x: () => VM.Shake.X)
      .Frame(width: Width, height: KeypadView.MethodHeight, alignment: Alignment.Top)
      .Named("Function morph");

  private View Layout()
  {
    MorphBand[] bands = FunctionMorphBands.Of(VM);
    float taken = HeadHeight;
    float[] tops = new float[FunctionFormViewModel.MostSlots];
    int[] under = new int[tops.Length];
    for (int i = 0; i < bands.Length; i++)
    {
      taken += Spacing + bands[i].Height;
      foreach (int slot in bands[i].Slots)
      {
        if (slot < 0 || slot >= tops.Length)
          continue;
        tops[slot] = taken + Spacing;
        under[slot] = i;
      }
    }
    for (int i = 0; i < tops.Length; i++)
      if (tops[i] == 0)
      {
        tops[i] = taken + Spacing;
        under[i] = bands.Length - 1;
      }

    float room = Math.Max(120, KeypadView.MethodHeight - taken - Spacing);
    View[] rows = new View[bands.Length + 1];
    rows[0] = FunctionMotionView.Reveal(Head(), VM, FunctionMotion.Heading);
    for (int i = 0; i < bands.Length; i++)
    {
      int row = i;
      rows[i + 1] = bands[i]
        .View.Frame(width: Width, height: bands[i].Height)
        .Padding(() =>
          new Insets(
            0,
            0,
            under[FunctionFormViewModel.Index(VM.In.Value)] == row
              ? Spacing + InputMethodView.OpenHeight(VM.Opening.Value, room)
              : 0,
            0
          )
        )
        .WithoutAnimation()
        .Hidden(() => VM.Shapes.Closing.Value);
    }

    // Lay out the tool behind the cards so keys never paint over the field
    // being edited. Only a change of tool replaces the input controls.
    View input = Switch(
        () => VM.Opening.Value,
        method =>
        {
          float height = InputMethodView.OpenHeight(method, room);
          return _opening(height).Frame(width: Width, height: height, alignment: Alignment.Top);
        }
      )
      .Padding(() => new Insets(tops[FunctionFormViewModel.Index(VM.In.Value)], 0, 0, 0));
    return ZStack(Alignment.Top, input, VStack(spacing: Spacing, HAlignment.Center, rows))
      .Frame(width: Width, height: KeypadView.MethodHeight, alignment: Alignment.Top);
  }

  // Back out to the whole function, and what it is.
  private View Head()
  {
    string name = OverlayFunctions.TryGet(VM.Key.Value, out OverlayFunction function)
      ? FunctionNames.Name(function)
      : "";
    return HStack(
        spacing: 8,
        Button(
            Image(ElementIcons.Of(UiIconKind.Back), 12)
              .Foreground(Colors.Foreground)
              .Frame(width: HeadHeight, height: HeadHeight),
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
