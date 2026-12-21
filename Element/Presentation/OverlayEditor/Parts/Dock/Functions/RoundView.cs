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
  private static readonly UiColor Ink = UiPalette.Foreground;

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

  private View Number() => Number(VM, _number, _size);

  /// <summary>
  /// The number, place by place, in the middle of a quiet card <paramref name="height"/>
  /// tall, its digits <paramref name="size"/>: the whole places (the ones last), the point, the decimals.
  /// </summary>
  internal static View Number(FunctionFormViewModel vm, float height, float size)
  {
    // The highlight color as it is now: the dock is made again when it changes.
    UiColor hot = UiPalette.SoftAccent;
    View[] places = new View[vm.Whole.Length + 1 + vm.Decimals.Length];
    int at = 0;
    for (int place = vm.Whole.Length - 1; place >= 0; place--)
      places[at++] = Place(vm.Whole[place], height, size, hot);
    places[at++] = Place(vm.Point, height, size, hot);
    foreach (DigitGlyphViewModel glyph in vm.Decimals)
      places[at++] = Place(glyph, height, size, hot);
    return ZStack(
        RoundedRectangle(Radius).Fill(UiPalette.Wash(UiPalette.EditorDim, .04f)).Named("Digits number"),
        // Laid out at its size, then drawn smaller when more places than fit are offered.
        HStack(spacing: 0, places).FixedSize().ScaleEffect(() => vm.PlacesScale.Value)
      )
      .MovingPart(vm, FunctionMotion.Preview)
      .Frame(width: Width, height: height, alignment: Alignment.Center);
  }

  // One place, pressed where it stands, as tall as the card so it is easy to hit.
  private static View Place(DigitGlyphViewModel glyph, float height, float size, UiColor hot) =>
    If(
      () => glyph.Shown.Value,
      () =>
        Button(
            Text(() => glyph.Text.Value)
              .Font(Font.Body.Sized(size).Bolded())
              .Foreground(() => glyph.Hot.Value ? hot : Ink)
              .Opacity(() => glyph.Solid.Value ? 1f : FaintPlace)
              .LineLimit(1)
              // Room for each glyph's drawn edge, so neighbours never sit on each other.
              .Padding(0, 2.5f)
              .Frame(height: height, alignment: Alignment.Center),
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
