using System;
using System.Globalization;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts.Property;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Parts.Place;

/// <summary>
/// An edited element's 이동 and 보이기, fields like any other in the
/// column's Element group. 이동 is one row of two numbers, → and ↓, in
/// 1080p pixels on top of where the element is placed (dragging, the arrows
/// and lining up move only the place); 보이기 is true or false, and the game
/// doesn't draw the element while it is false. Either can be worked out from
/// values (a range over progress slides the element in; a condition shows
/// it only at a full combo). 잔상 is a number of seconds: what the element
/// draws each frame stays where it was drawn that long. Done saves them with
/// the element.
/// </summary>
internal sealed class ElementPlace
{
  /// <summary>The fields' keys in the dock.</summary>
  public const string MoveXKey = "move-x",
    MoveYKey = "move-y",
    VisibleKey = "visible",
    AfterimageKey = "afterimage";

  private OverlayVariable _moveX = Zero(),
    _moveY = Zero(),
    _visible = new(OverlayPiece.BoolPiece(true)),
    _afterimage = Zero();
  private string _opened = "";

  public ElementPlace()
  {
    MoveX = new FormulaSlot(MoveXKey, OverlayValueType.Number, () => _moveX, held => _moveX = held);
    MoveY = new FormulaSlot(MoveYKey, OverlayValueType.Number, () => _moveY, held => _moveY = held);
    Visible = new FormulaSlot(VisibleKey, OverlayValueType.Bool, () => _visible, held => _visible = held);
    Afterimage = new FormulaSlot(AfterimageKey, OverlayValueType.Number, () => _afterimage, held => _afterimage = held);
  }

  public FormulaSlot Afterimage { get; }

  /// <summary>The 잔상 row; made by <see cref="BuildAfterimageButton"/>.</summary>
  public PropertyButtonViewModel AfterimageButton { get; private set; }

  public FormulaSlot MoveX { get; }

  public FormulaSlot MoveY { get; }

  public FormulaSlot Visible { get; }

  /// <summary>The 이동 row: → and ↓ side by side; made by <see cref="BuildMoveButton"/>.</summary>
  public PropertyButtonViewModel MoveButton { get; private set; }

  public PropertyButtonViewModel MoveXButton { get; private set; }

  public PropertyButtonViewModel MoveYButton { get; private set; }

  /// <summary>The 보이기 row; made by <see cref="BuildVisibleButton"/>.</summary>
  public PropertyButtonViewModel VisibleButton { get; private set; }

  /// <summary>Whether <paramref name="key"/> is one of these fields.</summary>
  public static bool Owns(string key) => key == MoveXKey || key == MoveYKey || key == VisibleKey || key == AfterimageKey;

  /// <summary>The dock's way to read and write the field <paramref name="key"/>; null for another.</summary>
  public FormulaSlot Slot(string key) =>
    key == MoveXKey ? MoveX
    : key == MoveYKey ? MoveY
    : key == VisibleKey ? Visible
    : key == AfterimageKey ? Afterimage
    : null;

  /// <summary>What the dock's line calls the field <paramref name="key"/>; null for another.</summary>
  public static string Name(string key) =>
    key == MoveXKey ? L("이동 →", "Move →")
    : key == MoveYKey ? L("이동 ↓", "Move ↓")
    : key == VisibleKey ? L("보이기", "Visible")
    : key == AfterimageKey ? L("잔상", "Afterimage")
    : null;

  /// <summary>Starts from what <paramref name="element"/> has saved.</summary>
  public void Open(OverlayElementTarget element)
  {
    _moveX = element.MoveXVariable;
    _moveY = element.MoveYVariable;
    _visible = element.VisibleVariable;
    _afterimage = element.AfterimageVariable;
    _opened = Signature();
  }

  /// <summary>They hold something else than the element had when it opened.</summary>
  public bool Changed => Signature() != _opened;

  private string Signature() =>
    _moveX.Serialize() + "|" + _moveY.Serialize() + "|" + _visible.Serialize() + "|" + _afterimage.Serialize();

  /// <summary>The 이동 row; <paramref name="openX"/> and <paramref name="openY"/> open its parts in the dock.</summary>
  public PropertyButtonViewModel BuildMoveButton(Action openX, Action openY)
  {
    MoveXButton = new PropertyButtonViewModel("Move x", "→", openX, field: OverlayValueType.Number);
    MoveYButton = new PropertyButtonViewModel("Move y", "↓", openY, field: OverlayValueType.Number);
    return MoveButton = new PropertyButtonViewModel(
      "Move",
      L("이동", "Move"),
      openX,
      field: OverlayValueType.Number,
      parts: new[] { MoveXButton, MoveYButton }
    );
  }

  /// <summary>The 보이기 row; <paramref name="open"/> opens it in the dock.</summary>
  public PropertyButtonViewModel BuildVisibleButton(Action open) =>
    VisibleButton = new PropertyButtonViewModel("Visible", L("보이기", "Visible"), open, field: OverlayValueType.Bool);

  /// <summary>The 잔상 row; <paramref name="open"/> opens it in the dock.</summary>
  public PropertyButtonViewModel BuildAfterimageButton(Action open) =>
    AfterimageButton = new PropertyButtonViewModel(
      "Afterimage",
      L("잔상", "Afterimage"),
      open,
      field: OverlayValueType.Number
    );

  /// <summary>
  /// The rows show what they hold (<paramref name="typed"/> for the one the
  /// dock has open, <paramref name="open"/>) and what it works out to with
  /// <paramref name="samples"/>; the open one is lit.
  /// </summary>
  public void ShowButtons(string open, OverlayVariable typed, IOverlayNumberSource samples)
  {
    if (MoveXButton != null)
    {
      Show(MoveXButton, MoveXKey, open, typed, samples);
      Show(MoveYButton, MoveYKey, open, typed, samples);
    }
    if (VisibleButton != null)
      Show(VisibleButton, VisibleKey, open, typed, samples);
    if (AfterimageButton != null)
      Show(AfterimageButton, AfterimageKey, open, typed, samples);
  }

  private void Show(PropertyButtonViewModel button, string key, string open, OverlayVariable typed, IOverlayNumberSource samples)
  {
    bool active = open == key;
    OverlayVariable held = active && typed != null ? typed : Slot(key).Read();
    button.ShowField(held, Result(key, held, samples), active);
  }

  /// <summary>What the field <paramref name="key"/> holding <paramref name="held"/> works out to, as the line says it.</summary>
  public string Result(string key, OverlayVariable held, IOverlayNumberSource samples)
  {
    if (held == null || held.IsEmpty)
      return "";
    if (key == VisibleKey)
      return held.TryBool(samples, out bool shown) ? (shown ? FormulaWords.Current.Yes : FormulaWords.Current.No) : "";
    if (key == AfterimageKey)
      return held.TryNumber(samples, out double seconds, out _)
        ? Math.Round(Math.Max(0, seconds), 3).ToString(CultureInfo.InvariantCulture) + L("초", " s")
        : "";
    return held.TryNumber(samples, out double moved, out _)
      ? Math.Round(moved, 1).ToString(CultureInfo.InvariantCulture) + " px"
      : "";
  }

  /// <summary>Saves the fields with <paramref name="element"/>, which follows them from then on.</summary>
  public void Save(OverlayElementTarget element)
  {
    element.SetFields(_moveX, _moveY, _visible);
    element.SetAfterimage(_afterimage);
  }

  private static OverlayVariable Zero() => new(OverlayPiece.NumberPiece(0));
}
