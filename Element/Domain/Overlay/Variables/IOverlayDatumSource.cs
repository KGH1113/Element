using System.Text;
using Element.Domain.Overlay.Values;

namespace Element.Domain.Overlay.Variables;

/// <summary>
/// Values a number or words can't hold: the keys held down (a list), a
/// storage holding a key, a color or a list, and how a key shows. A source of
/// numbers that is also one of these lets them be read; without it they
/// give nothing.
/// </summary>
internal interface IOverlayDatumSource
{
  /// <summary>What value <paramref name="id"/> holds now, kept whole; false while it has nothing.</summary>
  bool TryGetDatum(OverlayValueId id, out OverlayDatum datum);

  /// <summary>Appends how the key named <paramref name="name"/> shows: "K", ";", "Shift".</summary>
  void AppendKey(string name, StringBuilder output);
}
