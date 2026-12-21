using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// 방금 바뀜: the value it watches and what that reads now, a lamp that is
/// lit only for the moment a change happens, and a strip of moments going by
/// (now on the right) with the ones that saw a change lit. In the editor
/// nothing changes, so the lamp and the strip show it with changes of their
/// own going by; with less motion they stand still on one.
/// </summary>
internal sealed class ChangedView : View<FunctionFormViewModel>
{
  internal const int Cells = 12,
    Every = 6;
  private const float Lamp = 72;

  private static readonly UiColor Cell = UiPalette.Wash(UiPalette.EditorDim, .1f);
  private readonly float Height;

  // The highlight color as it is now: the dock is made again when it changes.
  private readonly UiColor _accent = UiPalette.SoftAccent;
  private readonly UiColor _on = Color.Lerp(UiPalette.Wash(UiPalette.EditorDim, .12f), UiPalette.SoftAccent, .3f);
  private readonly UiColor _ring = FunctionParts.Line;

  // The word for true in the language shown: the dock is made again when it changes.
  private readonly string _yes = FormulaWords.Current.Yes;

  public ChangedView(FunctionFormViewModel vm, float height = KeypadView.MethodHeight)
    : base(vm) => Height = height;

  public override View Body =>
    VStack(
        spacing: 16,
        HAlignment.Center,
        Card(VM.Slot(0), 62, 0, true, Width - 40),
        Text(() => VM.Solid.Value).Font(Font.Caption.Sized(13)).Foreground(Muted).LineLimit(1).Named("Changed reading"),
        Text(() => Seen(VM.Still.Value ? 0 : VM.Moments.Tick, 0) ? _yes : "")
          .Font(Font.Body.Sized(17).Bolded())
          .LineLimit(1)
          .TextAlignment(TextAlign.Center)
          .Frame(width: Lamp, height: Lamp)
          .Background(
            Circle()
              .Fill(() => Seen(VM.Still.Value ? 0 : VM.Moments.Tick, 0) ? _on : FieldLook.Chip)
              .Named("Changed lamp")
          )
          .Overlay(
            Circle()
              .Stroke(() => Seen(VM.Still.Value ? 0 : VM.Moments.Tick, 0) ? _accent : _ring, 2)
              .AllowsHitTesting(false)
          )
          .MovingPart(VM, FunctionMotion.Result),
        Strip().MovingPart(VM, FunctionMotion.Preview)
      )
      .Frame(width: Width, height: Height, alignment: Alignment.Center);

  // The moments, oldest on the left; a lit one saw a change.
  private View Strip()
  {
    View[] cells = new View[Cells];
    for (int i = 0; i < Cells; i++)
    {
      int ago = Cells - 1 - i;
      cells[i] = RoundedRectangle(5)
        .Fill(() => Seen(VM.Still.Value ? 0 : VM.Moments.Tick, ago) ? _accent : Cell)
        .Frame(width: 16, height: 22);
    }
    return HStack(spacing: 4, cells);
  }

  // Whether the moment <paramref name="ago"/> moments before <paramref name="tick"/> saw a change: one every few
  // moments. With less motion the moments stand still at 0.
  [Pure]
  internal static bool Seen(long tick, int ago) => ((tick - ago) % Every + Every) % Every == 0;
}
