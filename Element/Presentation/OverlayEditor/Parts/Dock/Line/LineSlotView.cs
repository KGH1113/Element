using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Line;

/// <summary>
/// A variable laid out on the line: its pieces side by side, in a thin
/// outline unless it is the field's own. Empty, it says what goes in it with
/// that type's mark, and a click makes it the place a value goes, its outline
/// the highlight color. What is missing is outlined in the warning color
/// once finishing was refused.
/// </summary>
internal sealed class LineSlotView : View<LineSlotViewModel>
{
  private const float Radius = 12;

  // Between the outline and what it holds.
  private static readonly Insets Around = new(2, 4, 2, 4);

  private readonly LineViewModel _line;
  private readonly UiColor _ring = UiPalette.SoftAccent;
  private readonly UiColor _edge = FieldLook.SlotEdge;
  private readonly UiColor _fill = FieldLook.Slot;
  private readonly UiColor _clear = FieldLook.Clear;
  private readonly UiColor _bad = UiPalette.Error;
  private readonly UiColor _ink = Colors.Foreground;
  private readonly UiColor _quiet = Colors.Muted;

  // A slot of a function laid out on the line: drawn a size smaller, its pieces too.
  private readonly bool _small;

  /// <param name="small">A slot of a function laid out on the line, or inside one: a size smaller.</param>
  public LineSlotView(LineSlotViewModel vm, LineViewModel line, bool small = false)
    : base(vm)
  {
    _line = line;
    _small = small;
  }

  public override View Body =>
    If(
        () => VM.Pieces.Length == 0,
        // An empty place says what goes in it: the type's mark and the place's name.
        () =>
          Button(
              HStack(
                  spacing: 6,
                  TypeMarks.Mark(() => VM.Type, _small ? 14 : 16),
                  Text(() => VM.Placeholder)
                    .Font(Font.Body.Sized(_small ? 12 : 14))
                    .Foreground(() => VM.Targeted ? _ink : _quiet)
                    .LineLimit(1)
                )
                // The whole outlined place is the button, so its light fills the outline.
                .Padding(new Insets(0, 4, 0, 8))
                .Frame(height: _small ? 22 : 26)
                .Padding(Around),
              () => _line.Pick(VM.Route, -1),
              ButtonStyle.Plain
            )
            .ButtonStyle(SurfaceHover.Of(Radius))
            .Named("Empty slot " + VM.Key),
        // A new expression can reuse the same route while the old view still holds its slots.
        () =>
          HStack(spacing: 5, ForEach(() => VM.Pieces, piece => piece, slot => new LinePieceView(slot, _line, _small)))
      )
      .Padding(() => VM.Pieces.Length == 0 || VM.Root ? new Insets(0, 0, 0, 0) : Around)
      // The field's own pieces stand on the line; a slot inside a value is a thin outline.
      .Background(() => VM.Root ? _clear : _fill, Radius)
      .Overlay(
        RoundedRectangle(Radius)
          .Stroke(
            () =>
              VM.Root && VM.Pieces.Length > 0 ? _clear
              // After finishing was refused, an empty place that must hold something says so.
              : VM.Missing && _line.Alarmed ? _bad
              : VM.Targeted ? _ring
              : _edge,
            FieldLook.Edge
          )
      );
}
