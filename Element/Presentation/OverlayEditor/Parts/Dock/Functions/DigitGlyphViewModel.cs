using System;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// One place of the number digits writes, in its input method: a whole digit
/// (a padding zero among them), the point, or a decimal. Solid as far as the
/// number is written, faint past it; pressed, the number is written up to
/// it, on that side. Under the pointer it lights.
/// </summary>
internal sealed class DigitGlyphViewModel : ViewModel
{
  private readonly Action<DigitGlyphViewModel> _press;

  /// <param name="name">Names the drawn place, for the checks: "Digit whole 3", "Digit point", "Digit decimal 2".</param>
  /// <param name="press">The place was pressed.</param>
  public DigitGlyphViewModel(string name, Action<DigitGlyphViewModel> press)
  {
    Name = name;
    _press = press;
    Pick = Command(() => _press(this));
  }

  public readonly string Name;

  /// <summary>What it writes: a digit (a comma after it where thousands part), or the point.</summary>
  public readonly State<string> Text = new("");

  /// <summary>The number is written this far: drawn solid, not faint.</summary>
  public readonly State<bool> Solid = new(false);

  /// <summary>It stands in the number now; a place past the ones offered isn't drawn.</summary>
  public readonly State<bool> Shown = new(false);

  /// <summary>Under the pointer: drawn in the highlight color.</summary>
  public readonly State<bool> Hot = new(false);

  /// <summary>The slot pressing it sets, and to what; −1 for none.</summary>
  public int Slot = -1;

  public double Number;

  public Command Pick { get; }

  public void Hover(bool over) => Hot.Value = over && Shown.Value;
}
