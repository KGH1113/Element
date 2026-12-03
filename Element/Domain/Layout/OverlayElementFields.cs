using System;
using System.Globalization;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Layout;

/// <summary>
/// An element's 이동 (→ and ↓, in 1080p pixels on top of where it is
/// placed) and 보이기 (whether it is drawn), each a plain number or true or
/// false, or worked out from values. Read once when the settings arrive; then
/// worked out only when one of the values they read changes.
/// </summary>
internal sealed class OverlayElementFields
{
  private OverlayVariable _moveX,
    _moveY,
    _visible,
    _afterimage;
  private float _plainX,
    _plainY,
    _plainAfterimage;
  private bool _plainVisible = true;

  /// <summary>The values any of them reads: none while all are plain.</summary>
  public OverlayValueMask Mask { get; private set; }

  /// <summary>How far it is moved now, right and down, in 1080p pixels.</summary>
  public float MoveX { get; private set; }

  public float MoveY { get; private set; }

  /// <summary>Whether it is drawn now.</summary>
  public bool Shown { get; private set; } = true;

  /// <summary>How long what it draws each frame stays where it was drawn, in seconds; 0 for no 잔상.</summary>
  public float Afterimage { get; private set; }

  /// <summary>Takes what <paramref name="settings"/> keeps, then works it out with <paramref name="values"/>.</summary>
  public void Read(OverlayLayoutSettings settings, IOverlayNumberSource values)
  {
    _moveX = Parse(settings?.MoveXFormula);
    _moveY = Parse(settings?.MoveYFormula);
    _visible = Parse(settings?.VisibleFormula);
    _afterimage = Parse(settings?.AfterimageFormula);
    _plainAfterimage = settings?.Afterimage ?? 0;
    _plainX = settings?.MoveX ?? 0;
    _plainY = settings?.MoveY ?? 0;
    _plainVisible = settings == null || settings.Visible;
    Mask =
      (_moveX?.Mask ?? OverlayValueMask.None)
      | (_moveY?.Mask ?? OverlayValueMask.None)
      | (_visible?.Mask ?? OverlayValueMask.None)
      | (_afterimage?.Mask ?? OverlayValueMask.None);
    WorkOut(values);
  }

  /// <summary>
  /// Works them out with what <paramref name="values"/> read now; true when
  /// that moved or showed or hid the element. A condition that can't be
  /// worked out yet (no level) shows it; a number that can't moves it nowhere.
  /// </summary>
  public bool WorkOut(IOverlayNumberSource values)
  {
    float x = Number(_moveX, _plainX, values),
      y = Number(_moveY, _plainY, values);
    bool shown = _visible != null ? !_visible.TryBool(values, out bool holds) || holds : _plainVisible;
    bool changed = x != MoveX || y != MoveY || shown != Shown;
    MoveX = x;
    MoveY = y;
    Shown = shown;
    // How long the 잔상 lasts changes nothing drawn now.
    Afterimage = Math.Max(0, Number(_afterimage, _plainAfterimage, values));
    return changed;
  }

  /// <summary>이동 → as kept: its variable, or one number.</summary>
  public OverlayVariable MoveXVariable => _moveX?.Clone() ?? new OverlayVariable(OverlayPiece.NumberPiece(_plainX));

  /// <summary>이동 ↓ as kept: its variable, or one number.</summary>
  public OverlayVariable MoveYVariable => _moveY?.Clone() ?? new OverlayVariable(OverlayPiece.NumberPiece(_plainY));

  /// <summary>보이기 as kept: its variable, or one true or false.</summary>
  public OverlayVariable VisibleVariable =>
    _visible?.Clone() ?? new OverlayVariable(OverlayPiece.BoolPiece(_plainVisible));

  /// <summary>잔상 as kept: its variable, or one number of seconds.</summary>
  public OverlayVariable AfterimageVariable =>
    _afterimage?.Clone() ?? new OverlayVariable(OverlayPiece.NumberPiece(_plainAfterimage));

  /// <summary>Keeps <paramref name="afterimage"/> (seconds) in <paramref name="settings"/>: a number typed by hand as itself, anything else as its formula.</summary>
  public static void StoreAfterimage(OverlayLayoutSettings settings, OverlayVariable afterimage)
  {
    settings.Afterimage = Math.Max(0, Plain(afterimage, out string formula));
    settings.AfterimageFormula = formula;
  }

  /// <summary>
  /// Keeps <paramref name="moveX"/>, <paramref name="moveY"/> and
  /// <paramref name="visible"/> in <paramref name="settings"/>: a number or
  /// a true or false typed by hand as itself, anything else as its formula.
  /// </summary>
  public static void Store(
    OverlayLayoutSettings settings,
    OverlayVariable moveX,
    OverlayVariable moveY,
    OverlayVariable visible
  )
  {
    settings.MoveX = Plain(moveX, out string xFormula);
    settings.MoveXFormula = xFormula;
    settings.MoveY = Plain(moveY, out string yFormula);
    settings.MoveYFormula = yFormula;
    bool plain = visible == null || visible.IsEmpty || (visible.Count == 1 && visible[0].Kind == OverlayPieceKind.Bool);
    if (plain)
      settings.Visible = visible == null || visible.IsEmpty || visible[0].Bool;
    settings.VisibleFormula = plain ? string.Empty : visible.Serialize();
  }

  /// <summary>
  /// A move of <paramref name="moveX"/>, <paramref name="moveY"/> 1080p
  /// pixels on a viewport of that size, in its units with y up: scaled as
  /// places are (<see cref="OverlayLayoutPosition.ScreenScale"/>).
  /// </summary>
  public static (float X, float Y) InViewport(float moveX, float moveY, float viewportWidth, float viewportHeight)
  {
    float scale = OverlayLayoutPosition.ScreenScale(viewportWidth, viewportHeight);
    return (moveX * scale, -moveY * scale);
  }

  private static float Plain(OverlayVariable variable, out string formula)
  {
    formula = string.Empty;
    if (variable == null || variable.IsEmpty)
      return 0;
    if (
      variable.Count == 1
      && variable[0].Kind == OverlayPieceKind.Number
      && float.TryParse(variable[0].Text, NumberStyles.Float, CultureInfo.InvariantCulture, out float number)
    )
      return number;
    formula = variable.Serialize();
    return 0;
  }

  private static OverlayVariable Parse(string formula)
  {
    if (string.IsNullOrEmpty(formula))
      return null;
    OverlayVariable variable = OverlayVariable.Parse(formula);
    return variable.IsEmpty ? null : variable;
  }

  private static float Number(OverlayVariable variable, float plain, IOverlayNumberSource values)
  {
    if (variable == null)
      return plain;
    return variable.TryNumber(values, out double number, out _) && !double.IsNaN(number) && !double.IsInfinity(number)
      ? (float)number
      : 0;
  }
}
