using System;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// One field (칸) of a storage's card: 처음, a condition's 만약 or its →.
/// It shows what it holds as chips, lights while the dock has it open, and
/// is edged in red while what it holds can't go in the storage. A click
/// opens it in the dock.
/// </summary>
internal sealed class StorageFieldViewModel : ViewModel
{
  private readonly State<bool> _active = new(false);
  private readonly State<bool> _bad = new(false);
  private static readonly UiColor Error = UiPalette.Error;
  private readonly UiColor _lit,
    _accent;

  public StorageFieldViewModel(string key, OverlayValueType type, Action open)
  {
    Key = key;
    Type = type;
    Name = "Storage " + key;
    Click = Command(open);
    // The highlight color as it is now: the editor is made again when it changes.
    _lit = Color.Lerp(StorageLook.FieldFill.Literal, UiPalette.SoftAccent, .2f);
    _accent = UiPalette.SoftAccent;
    Fill = Computed(() => _active.Value ? _lit : StorageLook.FieldFill);
    Edge = Computed(() =>
      _active.Value ? _accent
      : _bad.Value ? Error
      : FieldLook.Clear
    );
  }

  /// <summary>The dock's key for the field.</summary>
  public readonly string Key;

  /// <summary>Names the drawn field: the checks find it by this.</summary>
  public readonly string Name;

  /// <summary>What it must give.</summary>
  public readonly OverlayValueType Type;

  public readonly State<FieldChip[]> Chips = new(Array.Empty<FieldChip>());

  /// <summary>What a calculation in it works out to, after "="; empty for a plain value.</summary>
  public readonly State<string> Result = new("");

  public readonly Computed<UiColor> Fill;
  public readonly Computed<UiColor> Edge;
  public Command Click { get; }

  /// <summary>
  /// It holds <paramref name="held"/>, which works out to <paramref name="result"/>;
  /// <paramref name="active"/> while the dock has it open, <paramref name="fits"/>
  /// unless it gives something else than the storage holds.
  /// </summary>
  public void Show(OverlayVariable held, string result, bool active, bool fits)
  {
    Chips.Value = FieldChips.Of(held, Type);
    bool plain =
      held != null
      && held.Count == 1
      && held[0].Kind is not (OverlayPieceKind.Value or OverlayPieceKind.Function or OverlayPieceKind.Group);
    Result.Value = plain || string.IsNullOrEmpty(result) ? "" : "= " + result;
    _active.Value = active;
    _bad.Value = !fits;
  }
}
