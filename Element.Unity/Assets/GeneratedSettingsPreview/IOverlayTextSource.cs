using System.Text;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;

namespace Element.Domain.Overlay.Variables
{

/// <summary>
/// What a value is as words, and the highlight color, for functions that
/// work with words (shortening a song title, comparing judgments) and
/// colors. A source of numbers that is also one of these lets them work;
/// without it they give nothing.
/// </summary>
internal interface IOverlayTextSource
{
  /// <summary>Appends what value <paramref name="id"/> reads as words now; false when it has nothing.</summary>
  bool TryAppendText(OverlayValueId id, StringBuilder output);

  /// <summary>The highlight color now.</summary>
  OverlayRgba Highlight { get; }
}

}
