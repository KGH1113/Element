using Element.Application.Input;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.KeyViewer;

internal sealed class KeyViewerInputTests : IOverlayKeyEvents
{
  [Suite("the key pump reaches each shown viewer once and releases the subscription")]
  public static void Shared()
  {
    var source = new KeyViewerInputTests();
    var pump = new OverlayKeyPump { Source = source };
    var input = new KeyViewerInput(pump);
    var tab = new KeyViewerTab { Keys = { new KeyViewerKey { Binding = "21" } } };
    var first = new KeyViewerPlay(tab, new());
    var second = new KeyViewerPlay(tab, new());
    input.Add(first);
    input.Add(second);
    pump.Tick(1, 1);
    Equal(.9, first.CountedAt(0));
    Equal(1, second.Count(0));
    Check(!first.IsDown(0), "released");
    input.Remove(first);
    pump.Tick(2, 2);
    Equal(1, first.Count(0));
    Equal(2, second.Count(0));
    input.Dispose();
    pump.Tick(3, 3);
    Equal(2, second.Count(0));
  }

  public void Resume() { }

  public void SetTest(bool active) { }

  public void Drain(OverlayKeyPump pump, double now, bool missedFrames)
  {
    pump.Accept(new OverlayKeyEvent("RightAlt", "21", true, now - .1));
    pump.Accept(new OverlayKeyEvent("RightAlt", "21", false, now));
  }
}
