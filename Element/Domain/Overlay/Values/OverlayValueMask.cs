using System;

namespace Element.Domain.Overlay.Values;

/// <summary>
/// A set of values by catalog id: the values a formula uses, or the values
/// that changed. Four words wide, so values other mods add and the elements'
/// storages fit beside the built-in ones; testing a set against another
/// stays a few word comparisons.
/// </summary>
internal readonly struct OverlayValueMask : IEquatable<OverlayValueMask>
{
  public const int Capacity = 256;

  private readonly ulong _a;
  private readonly ulong _b;
  private readonly ulong _c;
  private readonly ulong _d;

  private OverlayValueMask(ulong a, ulong b, ulong c, ulong d)
  {
    _a = a;
    _b = b;
    _c = c;
    _d = d;
  }

  public static OverlayValueMask None => default;

  /// <summary>The set holding only <paramref name="id"/>; empty for an id outside the catalog's room.</summary>
  public static OverlayValueMask Of(OverlayValueId id)
  {
    int index = (int)id;
    if (index < 0 || index >= Capacity)
      return default;
    ulong bit = 1UL << (index & 63);
    return (index >> 6) switch
    {
      0 => new OverlayValueMask(bit, 0, 0, 0),
      1 => new OverlayValueMask(0, bit, 0, 0),
      2 => new OverlayValueMask(0, 0, bit, 0),
      _ => new OverlayValueMask(0, 0, 0, bit),
    };
  }

  public bool IsEmpty => (_a | _b | _c | _d) == 0;

  public bool Overlaps(OverlayValueMask other) =>
    ((_a & other._a) | (_b & other._b) | (_c & other._c) | (_d & other._d)) != 0;

  public bool Contains(OverlayValueId id) => Overlaps(Of(id));

  public static OverlayValueMask operator |(OverlayValueMask a, OverlayValueMask b) =>
    new(a._a | b._a, a._b | b._b, a._c | b._c, a._d | b._d);

  public static OverlayValueMask operator &(OverlayValueMask a, OverlayValueMask b) =>
    new(a._a & b._a, a._b & b._b, a._c & b._c, a._d & b._d);

  public static bool operator ==(OverlayValueMask a, OverlayValueMask b) => a.Equals(b);

  public static bool operator !=(OverlayValueMask a, OverlayValueMask b) => !a.Equals(b);

  public bool Equals(OverlayValueMask other) => _a == other._a && _b == other._b && _c == other._c && _d == other._d;

  public override bool Equals(object obj) => obj is OverlayValueMask other && Equals(other);

  public override int GetHashCode() => (_a ^ (_b * 31) ^ (_c * 961) ^ (_d * 29791)).GetHashCode();
}
