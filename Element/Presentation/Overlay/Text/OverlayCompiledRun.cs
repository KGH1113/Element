using Element.Configuration.Overlay;
using Element.Domain.Overlay.Variables;

namespace Element.Presentation.Overlay.Text;

// A run with its formulas parsed once, when the text's settings change.
internal sealed class OverlayCompiledRun
{
  public OverlayTextRun Run;
  public OverlayVariable Value;
  public OverlayVariable Size;
  public float ResolvedSize;
  public OverlayVariable Alpha;

  // The run's OverlayFontKey in saved form; empty follows the default font.
  public string Font;

  // A function that gives the run's font from values (a condition, steps, pick); null for a plain font.
  public OverlayVariable FontCases;

  // The run's slot in the text's OverlayTextGradients; -1 for a solid color.
  public int Gradient = -1;

  // Cases that give the run another color while they hold; null for none.
  public OverlayVariable Cases;

  // Whether a value run grows, worked out from values; null while the run's plain Animate says it.
  public OverlayVariable Animate;
}
