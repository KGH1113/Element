using System;
using System.Runtime.CompilerServices;
using Element.Domain.Overlay.Variables;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// Matches a function's input or decoration across its whole, open and
/// folded layouts. Negative indices identify the moving parts of the form.
/// Reference equality keeps two identical functions independent.
/// </summary>
internal readonly struct SlotIdentity : IEquatable<SlotIdentity>
{
  public SlotIdentity(OverlayPiece function, int slot)
  {
    Function = function;
    Slot = slot;
  }

  public readonly OverlayPiece Function;
  public readonly int Slot;

  public bool Equals(SlotIdentity other) => ReferenceEquals(Function, other.Function) && Slot == other.Slot;

  public override bool Equals(object obj) => obj is SlotIdentity other && Equals(other);

  public override int GetHashCode() => (Function == null ? 0 : RuntimeHelpers.GetHashCode(Function)) * 31 + Slot;
}
