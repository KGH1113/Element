using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 자릿수: on top the value it writes, as a field row; under it the number it
/// writes now, place by place, on a quiet card. Each place is pressed where
/// it stands: a faint zero in front pads the number to it, a digit of its
/// own pads none, the point writes it whole, a decimal writes it to that
/// place; under the pointer a place lights. Under the number one of three
/// is chosen, rounding, down or up, and last the commas, a row like the
/// value's on top.
/// </summary>
internal sealed class RoundView : View<FunctionFormViewModel>
{
  private const float ValueHeight = InspectorRowStyle.Height,
    ChoiceHeight = 36,
    CommasHeight = InspectorRowStyle.Height,
    Spacing = 10,
    // What a place is beyond what is written: there, but plainly not taken.
    FaintPlace = .28f;


  private readonly float Height,
    _number,
    _size;
  // In the language shown when it is drawn.
  private readonly string[] _ways = Names();
  private readonly UiColor _ink = UiPalette.Foreground;
  private readonly UiColor _hot = UiPalette.SoftAccent;

  public RoundView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm)
  {
    Height = height;
    _number = height - ValueHeight - ChoiceHeight - CommasHeight - Spacing * 3;
    _size = _number < 140 ? 32 : 38;
  }

  public override View Body =>
    VStack(
        spacing: Spacing,
        HAlignment.Center,
        Row(VM.Slot(OverlayFunctions.DigitsValue)),
        Number(),
        UI.Picker("", _ways, Binding.Create(() => VM.FamilyIndex, value => VM.FamilyIndex = value))
          .Frame(width: Width, height: ChoiceHeight)
          .Named("Digits way"),
        Row(VM.Slot(OverlayFunctions.DigitsCommas))
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Top);

  // The number, place by place, in the middle of a quiet card: the whole places (the ones last), the point, the decimals.
  private View Number()
  {
    View[] places = new View[VM.Whole.Length + 1 + VM.Decimals.Length];
    int at = 0;
    for (int place = VM.Whole.Length - 1; place >= 0; place--)
      places[at++] = Place(VM.Whole[place]);
    places[at++] = Place(VM.Point);
    foreach (DigitGlyphViewModel glyph in VM.Decimals)
      places[at++] = Place(glyph);
    return ZStack(
        RoundedRectangle(Radius).Fill(UiPalette.Wash(UiPalette.EditorDim, .04f)).Named("Digits number"),
        // Laid out at its size, then drawn smaller when more places than fit are offered.
        HStack(spacing: 0, places).FixedSize().ScaleEffect(() => VM.PlacesScale.Value)
      )
      .Frame(width: Width, height: _number, alignment: Alignment.Center);
  }

  // One place, pressed where it stands, as tall as the card so it is easy to hit.
  private View Place(DigitGlyphViewModel glyph) =>
    If(
      () => glyph.Shown.Value,
      () =>
        Button(
            Text(() => glyph.Text.Value)
              .Font(Font.Body.Sized(_size).Bolded())
              .Foreground(() => glyph.Hot.Value ? _hot : _ink)
              .Opacity(() => glyph.Solid.Value ? 1f : FaintPlace)
              .LineLimit(1)
              // Room for each glyph's drawn edge, so neighbours never sit on each other.
              .Padding(0, 2.5f)
              .Frame(height: _number, alignment: Alignment.Center),
            () => glyph.Pick,
            ButtonStyle.Plain
          )
          // No fill behind a place, hovered or pressed: the digit itself turns the highlight color.
          .ButtonStyle(new ButtonSurfaceStyle(NoEdge, 0, hovered: NoEdge, pressed: NoEdge))
          .OnHover(glyph.Hover)
          .Named(glyph.Name)
    );

  // The three ways, in their family's order: round, round down, round up.
  private static string[] Names()
  {
    System.Collections.Generic.List<OverlayFunction> family = OverlayFunctions.Family(OverlayFunctions.Round);
    string[] names = new string[family.Count];
    for (int i = 0; i < names.Length; i++)
      names[i] = Formula.FunctionNames.Name(family[i]);
    return names;
  }
}
