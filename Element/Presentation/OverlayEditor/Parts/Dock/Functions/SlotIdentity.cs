using System;
using System.Runtime.CompilerServices;
using Element.Domain.Overlay.Variables;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// Which slot of which function: the same slot drawn in the function's whole
/// input method, opened up around a slot or folded into a strip is one thing,
/// which moves from one shape to the other (<c>MatchedGeometry</c>). Two
/// functions alike are two things: the piece is compared by reference.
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
