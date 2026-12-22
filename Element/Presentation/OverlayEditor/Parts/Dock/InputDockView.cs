using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Dock.Line;
using Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.EditorParts;

namespace Element.Presentation.OverlayEditor.Parts.Dock;

/// <summary>
/// The left of the editor's lower row, under the line between the rows: the
/// line (the variable open and its pieces), then the values that fit there
/// (<see cref="ValueBrowserView"/>). As tall as the input method beside it
/// with the room it keeps over it. No card behind it. Reads only its view model.
/// </summary>
internal sealed class InputDockView : View<InputDockViewModel>
{
  /// <summary>Between the two columns of an editor.</summary>
  public const float ColumnGap = 28;

  /// <summary>Between the line across the rows and the input method under it.</summary>
  public const float MethodGap = 12;

  /// <summary>How tall the lower row is, from the line between the rows: the input method and the room over it.</summary>
  public const float Height = KeypadView.Height + MethodGap;

  private readonly float _width;

  /// <param name="width">The left column's width.</param>
  public InputDockView(InputDockViewModel vm, float width)
    : base(vm)
  {
    _width = width;
    Values = new ValueBrowserView(vm.Values, width);
  }

  /// <summary>The values under the line.</summary>
  public ValueBrowserView Values { get; }

  public override View Body =>
    ZStack(
        Alignment.TopLeading,
        VStack(spacing: 0, new FormulaLineView(VM.Line), Values),
        If(() => VM.Idle.Value, Outline)
      )
      .Frame(width: _width);

  // With nothing open, what will stand here, faint: the line, the values' sidebar and rows; over it, a field to click.
  private View Outline()
  {
    const float row = 32,
      gap = 5;
    float list = _width - ValueBrowserView.SideWidth - ValueBrowserView.SideGap;
    float cell = Mathf.Floor((list - 2 * gap) / 3);
    View[] rows = new View[4];
    for (int i = 0; i < rows.Length; i++)
      rows[i] = HStack(spacing: gap, Faint(cell, row), Faint(cell, row), Faint(cell, row));
    return ZStack(
        VStack(
            spacing: 14,
            HAlignment.Leading,
            Faint(Mathf.Round(_width * .42f), row + 4).Padding(new Insets(11, 0, 0, 0)),
            HStack(
              ValueBrowserView.SideGap,
              VAlignment.Top,
              VStack(
                spacing: 4,
                Faint(ValueBrowserView.SideWidth, row),
                Faint(ValueBrowserView.SideWidth * .7f, 22),
                Faint(ValueBrowserView.SideWidth * .7f, 22),
                Faint(ValueBrowserView.SideWidth, row)
              ),
              VStack(spacing: gap, rows)
            )
          )
          .Frame(width: _width, height: Height, alignment: Alignment.TopLeading),
        VStack(
          spacing: 8,
          HAlignment.Center,
          // The pointer is drawn, so it carries the name the checks look for.
          Image(ElementIcons.Of(UiIconKind.Pointer), 30).Foreground(Colors.Muted).Named("Dock idle"),
          UI.Text(T.Dock.Idle).Font(Font.Caption.Sized(14)).Foreground(Colors.Muted).LineLimit(1)
        )
      )
      .Frame(width: _width, height: Height)
      .AllowsHitTesting(false);
  }

  // A shape standing faintly for a part of the dock.
  private static View Faint(float width, float height) =>
    RoundedRectangle(Mathf.Min(10, height / 2)).Fill(IdleFill).Frame(width: width, height: height);

  /// <summary>What a part of the dock standing faintly in for itself is filled with.</summary>
  public static readonly UiColor IdleFill = UiPalette.Wash(UiPalette.EditorDim, .045f);
}
