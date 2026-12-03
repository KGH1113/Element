using System;
using Element.Domain.Overlay.Variables;

namespace Element.Presentation.OverlayEditor.Parts.Formula;

/// <summary>
/// One field the dock opens as a variable: a number, a color, true or false,
/// a point, or a value in a text (Any). <see cref="Key"/> tells the same field apart
/// across redraws; <see cref="Type"/> is what it must give.
/// </summary>
internal sealed class FormulaSlot
{
  private readonly Func<OverlayVariable> _read;
  private readonly Action<OverlayVariable> _write;
  private readonly Func<OverlayValueType> _type;
  private readonly Func<bool> _gradients;

  public FormulaSlot(string key, OverlayValueType type, Func<OverlayVariable> read, Action<OverlayVariable> write)
    : this(key, () => type, read, write) { }

  /// <param name="type">What it must give now: the same slot can hold another field's color (a fill takes images, a border doesn't).</param>
  /// <param name="gradients">Whether a color field takes a gradient now; null for always (an image's tint doesn't).</param>
  public FormulaSlot(
    string key,
    Func<OverlayValueType> type,
    Func<OverlayVariable> read,
    Action<OverlayVariable> write,
    Func<bool> gradients = null
  )
  {
    Key = key;
    _type = type;
    _read = read;
    _write = write;
    _gradients = gradients;
  }

  /// <summary>A color field that can be a gradient now.</summary>
  public bool TakesGradient => _gradients?.Invoke() ?? true;

  public string Key { get; }

  /// <summary>
  /// What it must give. A number field keeps its last number while nothing
  /// valid is typed; a value in a text (Any) is removed once emptied.
  /// </summary>
  public OverlayValueType Type => _type();

  /// <summary>A value in a text: emptying it removes it.</summary>
  public bool IsText => Type == OverlayValueType.Any;

  /// <summary>
  /// Empty, it asks what type it will hold, with a key for each type (a
  /// storage's first value); what goes in then decides its type.
  /// </summary>
  public bool ChoosesType { get; set; }

  /// <summary>A storage's condition: "방금 바뀜" can go in it, as nowhere else.</summary>
  public bool Watches { get; set; }

  public OverlayVariable Read() => _read() ?? new OverlayVariable();

  public void Write(OverlayVariable variable) => _write(variable);
}
