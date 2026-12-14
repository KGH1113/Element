using Element.Application.Input;
using Element.Domain.Overlay.Values;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.Overlay;

internal static class KeyValuesTests
{
  [Suite("pressed key storages see every transition under its Unity name")]
  public static void Changes()
  {
    var values = new OverlayValues();
    int steps = 0;
    var keys = new KeyValues(values, () => steps++);
    keys.OnKey(new OverlayKeyEvent("RightAlt", "21", true, 1));
    Check(values.TryGetDatum(OverlayValueId.PressedKeys, out var held), "pressed keys missing");
    Equal("RightAlt", held.Item(0).Words.ToString());
    keys.OnKey(new OverlayKeyEvent("RightAlt", "21", false, 1));
    Equal(2, steps);
    Check(values.TryGetDatum(OverlayValueId.PressedKeys, out held), "released keys missing");
    Equal(0, held.Count);
  }
}
