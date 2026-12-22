using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using SkyHook;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game.Input;

internal sealed class OverlayKeyFeedTests : IOverlayKeySubscriber
{
  private const long Now = TimeSpan.TicksPerSecond;
  private static readonly KeyLabel A = SkyHookKeyMapper.UnityKeyToSkyHookKey(KeyCode.A);
  private readonly OverlayKeyEvent[] _events = new OverlayKeyEvent[16];
  private int _count;

  public void OnKey(in OverlayKeyEvent key) => _events[_count++ % _events.Length] = key;

  private static OverlayKeyFeed Live() => new(() => false, () => true, () => Now, null, null);

  [Suite("each overlay sees each transition once in time order")]
  public static void OrderedKeys()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var one = new OverlayKeyFeedTests();
    var two = new OverlayKeyFeedTests();
    pump.Subscribe(one);
    pump.Subscribe(two);
    feed.OnHook(A, 4, false, Now + 100);
    feed.OnHook(A, 4, true, 0);
    feed.OnHook(A, 4, true, Now - 200000);
    feed.OnHook(A, 4, false, Now - 100000);
    feed.OnHook(A, 4, true, Now - 50000);
    pump.Tick(1, 20);
    foreach (var observer in new[] { one, two })
    {
      Equal(4, observer._count);
      Equal("A", observer._events[0].Binding);
      Equal(19.75, observer._events[0].Time);
      Equal(19.99, observer._events[1].Time, 1e-9);
      Equal(19.995, observer._events[2].Time, 1e-9);
      Equal(20d, observer._events[3].Time);
    }
    feed.OnHook(A, 4, true, Now);
    pump.Tick(1, 20);
    Equal(4, one._count);
    pump.Unsubscribe(two);
    pump.Tick(2, 21);
    Equal(5, one._count);
    Equal(4, two._count);
  }

  [Suite("hidden and unfocused windows never leave a held key behind")]
  public static void Resync()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var observer = new OverlayKeyFeedTests();
    pump.Subscribe(observer);
    feed.OnHook(A, 4, true, Now);
    pump.Tick(1, 1);
    for (int i = 0; i < 300; i++)
      feed.OnHook(A, 4, true, Now);
    pump.Tick(5, 5);
    Equal(2, observer._count);
    Equal(false, observer._events[1].Down);
    Equal(5d, observer._events[1].Time);
    feed.OnHook(A, 4, true, Now);
    pump.Tick(6, 6);
    feed.SetFocus(false);
    feed.OnHook(A, 4, true, Now);
    feed.SetFocus(true);
    pump.Tick(7, 7);
    Equal(4, observer._count);
    Equal(false, observer._events[3].Down);
    feed.OnHook(A, 4, true, Now);
    pump.Resume();
    feed.OnHook(A, 4, true, Now - 50000);
    pump.Tick(10, 10);
    Equal(5, observer._count);
    Equal(9.995, observer._events[4].Time, 1e-9);
  }

  [Suite("Unity keys follow frame time and recorded keys follow video time")]
  public static void OtherClocks()
  {
    bool render = false;
    var feed = new OverlayKeyFeed(
      () => render,
      () => false,
      null,
      k => k == KeyCode.LeftControl,
      k => k == KeyCode.LeftControl
    );
    var pump = new OverlayKeyPump { Source = feed };
    var observer = new OverlayKeyFeedTests();
    pump.Subscribe(observer);
    pump.Tick(1, 15);
    Equal(2, observer._count);
    Equal("LeftControl", observer._events[0].Key);
    Equal("LEFT CTRL", observer._events[0].Binding);
    Equal(15d, observer._events[0].Time);
    Equal(15d, observer._events[1].Time);
    feed.SetFocus(false);
    pump.Tick(2, 16);
    Equal(2, observer._count);
    render = true;
    feed.BeginReplay();
    feed.ReplayClock(3 * Now);
    feed.OnReplay(KeyCode.RightAlt, false, 3 * Now);
    feed.OnReplay(KeyCode.RightAlt, true, 3 * Now - 125000);
    pump.Tick(3, 17);
    Equal(4, observer._count);
    Equal("21", observer._events[2].Binding);
    Equal(16.9875, observer._events[2].Time, 1e-9);
    Equal(17d, observer._events[3].Time);
  }

  [Suite("quiet frames and key transitions reach two overlays without allocating")]
  public static void Allocations()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var one = new OverlayKeyFeedTests();
    pump.Subscribe(one);
    pump.Subscribe(new OverlayKeyFeedTests());
    for (int pass = 0; pass < 2; pass++)
    {
      long before = GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 2000; i++)
      {
        if (i % 2 == 0)
        {
          feed.OnHook(A, 4, true, Now);
          feed.OnHook(A, 4, false, Now);
        }
        pump.Tick(pass * 2000 + i, i);
      }
      long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
      if (pass == 1)
        Equal(0L, bytes);
    }
    Equal(4000, one._count);
  }

  // The key transition seen `back` places from the last.
  private OverlayKeyEvent Seen(int back = 1) => _events[(_count - back) % _events.Length];

  [Suite("a press the game must not see reaches only the viewer being tested, with its own timestamps")]
  public static void TestedViewerOnly()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var ordinary = new OverlayKeyFeedTests();
    var tester = new OverlayKeyFeedTests();
    pump.Subscribe(ordinary);

    // Outside a test, a press the game blocks (the editor has the keyboard) is not published, and neither is its release.
    feed.OnHook(A, 4, true, Now - 100000, passes: false);
    feed.OnHook(A, 4, false, Now - 50000);
    pump.Tick(1, 10);
    Equal(0, ordinary._count);
    Equal(0, tester._count);

    // While testing: the blocked presses and the ordinary releases come to the tester, in order, in one frame.
    pump.SetTest(tester, true, 11);
    feed.OnHook(A, 4, true, Now - 200000, passes: false);
    feed.OnHook(A, 4, false, Now - 150000);
    feed.OnHook(A, 4, true, Now - 100000, passes: false);
    feed.OnHook(A, 4, false, Now - 50000);
    pump.Tick(2, 20);
    Equal(4, tester._count);
    Equal("A", tester.Seen(4).Binding);
    Equal(true, tester.Seen(4).Down);
    Equal(19.98, tester.Seen(4).Time, 1e-9);
    Equal(false, tester.Seen(3).Down);
    Equal(19.985, tester.Seen(3).Time, 1e-9);
    Equal(true, tester.Seen(2).Down);
    Equal(19.99, tester.Seen(2).Time, 1e-9);
    Equal(false, tester.Seen(1).Down);
    Equal(19.995, tester.Seen(1).Time, 1e-9);
    Equal(0, ordinary._count);

    // A press the game does see is the tester's too, and still not the ordinary listeners'.
    feed.OnHook(A, 4, true, Now);
    pump.Tick(3, 21);
    Equal(5, tester._count);
    Equal(21d, tester.Seen().Time);
    Equal(0, ordinary._count);
  }

  [Suite("starting and stopping a test lets go of what is held, and focus loss does too")]
  public static void TestLetsGo()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var ordinary = new OverlayKeyFeedTests();
    var tester = new OverlayKeyFeedTests();
    pump.Subscribe(ordinary);

    // A key held before the test is let go of for the ordinary listeners: they never see its release.
    feed.OnHook(A, 4, true, Now);
    pump.Tick(1, 5);
    Equal(1, ordinary._count);
    pump.SetTest(tester, true, 6);
    Equal(2, ordinary._count);
    Equal(false, ordinary.Seen().Down);
    Equal(6d, ordinary.Seen().Time);
    Equal(0, tester._count);

    // Losing focus while a key is held in the test lets go of it for the tester.
    feed.OnHook(A, 4, true, Now, passes: false);
    pump.Tick(2, 7);
    Equal(1, tester._count);
    Equal(true, tester.Seen().Down);
    feed.SetFocus(false);
    feed.OnHook(A, 4, false, Now);
    feed.SetFocus(true);
    pump.Tick(3, 8);
    Equal(2, tester._count);
    Equal(false, tester.Seen().Down);
    Equal(8d, tester.Seen().Time);

    // Stopping the test lets go of what it still holds.
    feed.OnHook(A, 4, true, Now, passes: false);
    pump.Tick(4, 9);
    Equal(3, tester._count);
    pump.SetTest(tester, false, 9.5);
    Equal(4, tester._count);
    Equal(false, tester.Seen().Down);
    Equal(9.5, tester.Seen().Time);
    Equal(2, ordinary._count);
  }

  [Suite("a test that ends drops what was not yet drained, and a late end from an earlier panel does nothing")]
  public static void TestEnds()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var ordinary = new OverlayKeyFeedTests();
    var first = new OverlayKeyFeedTests();
    var second = new OverlayKeyFeedTests();
    pump.Subscribe(ordinary);

    pump.SetTest(first, true, 1);
    feed.OnHook(A, 4, true, Now, passes: false);
    pump.SetTest(first, false, 2);
    pump.Tick(1, 3);
    Equal(0, first._count);
    Equal(0, ordinary._count);
    // What was dropped does not turn up later as a release either.
    feed.OnHook(A, 4, false, Now);
    pump.Tick(2, 4);
    Equal(0, first._count);
    Equal(0, ordinary._count);

    // A new panel starts testing before the old one's end arrives: the end changes nothing.
    pump.SetTest(first, true, 5);
    pump.SetTest(second, true, 5);
    pump.SetTest(first, false, 5);
    feed.OnHook(A, 4, true, Now, passes: false);
    pump.Tick(3, 6);
    Equal(0, first._count);
    Equal(1, second._count);
    Equal(6d, second.Seen().Time);
    Equal(0, ordinary._count);
    pump.SetTest(second, false, 7);
    pump.SetTest(first, false, 7);
    pump.SetTest(second, false, 7);
    Equal(2, second._count);
    Equal(false, second.Seen().Down);

    // With no test going, ends from anywhere change nothing and keys still reach everyone.
    pump.SetTest(first, false, 8);
    feed.OnHook(A, 4, true, Now);
    pump.Tick(4, 9);
    Equal(1, ordinary._count);
    Equal(0, first._count);
    Equal(2, second._count);
  }

  [Suite("idle keyboard polling skips per-key checks but preserves taps, chords and last releases")]
  public static void QuietPolling()
  {
    int checks = 0,
      releases = 0;
    bool active = false;
    KeyCode down = KeyCode.None,
      up = KeyCode.None;
    var feed = new OverlayKeyFeed(
      () => false,
      () => false,
      null,
      k =>
      {
        checks++;
        return k == down;
      },
      k =>
      {
        checks++;
        releases++;
        return k == up;
      },
      keyboardActive: () => active
    );
    var pump = new OverlayKeyPump { Source = feed };
    var viewer = new OverlayKeyFeedTests();
    pump.Subscribe(viewer);
    for (int i = 0; i < 4096; i++)
      pump.Tick(i, i);
    Equal(0, checks);
    active = true;
    down = up = KeyCode.Space;
    pump.Tick(4096, 4096);
    Equal(2, viewer._count);
    Check(checks > 0, "a quick tap is polled");
    Equal(1, releases);
    up = KeyCode.None;
    down = KeyCode.A;
    pump.Tick(4097, 4097);
    down = KeyCode.S;
    pump.Tick(4098, 4098);
    Equal(2, pump.Held.Count);
    down = KeyCode.None;
    up = KeyCode.A;
    pump.Tick(4099, 4099);
    active = false;
    up = KeyCode.S;
    pump.Tick(4100, 4100);
    Equal(6, viewer._count);
    Equal(7, releases);
    Check(!pump.HasHeldKeys, "last chord release reaches the overlay");
    int afterRelease = checks;
    pump.Tick(4101, 4101);
    Equal(afterRelease, checks);

    var tester = new OverlayKeyFeedTests();
    pump.SetTest(tester, true, 4102);
    active = true;
    down = KeyCode.LeftControl;
    up = KeyCode.None;
    pump.Tick(4102, 4102);
    Equal(0, pump.Held.Count);
    active = false;
    down = KeyCode.None;
    up = KeyCode.LeftControl;
    pump.Tick(4103, 4103);
    Equal(2, tester._count);
    Check(!tester.Seen().Down && !pump.HasHeldKeys, "a private test has its own final release");
    pump.SetTest(tester, false, 4104);
  }

  private sealed class WatchedKeys : IOverlayKeyBindings, IOverlayKeySubscriber
  {
    public void CollectBindings(ISet<string> target)
    {
      for (int i = 0; i < 16; i++)
        target.Add(KeyNames.Binding(KeyCode.A + i));
    }

    public void OnKey(in OverlayKeyEvent key) { }
  }

  [Suite("active fallback checks releases only for possible keys and recovers remapped releases")]
  public static void HeldPolling()
  {
    foreach (bool mac in new[] { false, true })
    {
      int presses = 0,
        releases = 0,
        frame = 0;
      bool Down(KeyCode k)
      {
        presses++;
        return (k == KeyCode.W && frame == 0) || (k == KeyCode.Space && frame % 48 == 2);
      }
      bool Up(KeyCode k)
      {
        releases++;
        return (k == KeyCode.W && frame == 479) || (k == KeyCode.Space && frame % 48 == 2);
      }
      var feed = new OverlayKeyFeed(() => false, () => false, null, Down, Up, mac ? (_, _) => null : null);
      var pump = new OverlayKeyPump { Source = feed };
      var subscriber = new OverlayKeyFeedTests();
      pump.Subscribe(subscriber);
      pump.Subscribe(new WatchedKeys());
      for (int pass = 0; pass < 2; pass++)
      {
        presses = releases = 0;
        long memory = GC.GetAllocatedBytesForCurrentThread();
        for (frame = 0; frame < 480; frame++)
          pump.Tick(pass * 480 + frame, frame / 480d);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - memory;
        Equal((pass + 1) * 22, subscriber._count);
        Check(!pump.HasHeldKeys && !subscriber.Seen().Down, "All taps and last release delivered");
        Check(presses > 0 && releases < presses / 5, "Poll all presses but avoid unrelated releases");
        if (pass == 1)
        {
          Equal(0L, bytes);
          Console.WriteLine(
            $"Overlay active polling, physical recovery={mac}, 480 frames: {presses} presses + {releases} release checks vs {presses * 2} full checks"
          );
        }
      }
      if (!mac)
        Equal(490, releases);
    }
  }

  [Suite("the polling fallback, with no async input, reaches only the viewer being tested too")]
  public static void TestPolling()
  {
    var feed = new OverlayKeyFeed(
      () => false,
      () => false,
      null,
      k => k == KeyCode.LeftControl,
      k => k == KeyCode.LeftControl
    );
    var pump = new OverlayKeyPump { Source = feed };
    var ordinary = new OverlayKeyFeedTests();
    var tester = new OverlayKeyFeedTests();
    pump.Subscribe(ordinary);
    pump.SetTest(tester, true, 14);
    pump.Tick(1, 15);
    Equal(2, tester._count);
    Equal("LEFT CTRL", tester.Seen(2).Binding);
    Equal(true, tester.Seen(2).Down);
    Equal(false, tester.Seen(1).Down);
    Equal(15d, tester.Seen(1).Time);
    Equal(0, ordinary._count);
    pump.Tick(2, 16);
    Equal(4, tester._count);
    Equal(0, ordinary._count);

    pump.SetTest(tester, false, 17);
    int testerSeen = tester._count;
    pump.Tick(3, 18);
    Equal(testerSeen, tester._count);
    Equal(2, ordinary._count);
    Equal(18d, ordinary.Seen().Time);
  }

  [Suite("keys are as before once the test is over, and blocked presses are dropped again")]
  public static void NormalAfterTest()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var ordinary = new OverlayKeyFeedTests();
    var tester = new OverlayKeyFeedTests();
    pump.Subscribe(ordinary);
    pump.SetTest(tester, true, 1);
    feed.OnHook(A, 4, true, Now, passes: false);
    pump.Tick(1, 2);
    pump.SetTest(tester, false, 3);
    Equal(0, ordinary._count);

    feed.OnHook(A, 4, true, Now - 50000);
    feed.OnHook(A, 4, false, Now);
    pump.Tick(2, 4);
    Equal(2, ordinary._count);
    Equal(3.995, ordinary.Seen(2).Time, 1e-9);
    Equal(4d, ordinary.Seen().Time);
    feed.OnHook(A, 4, true, Now, passes: false);
    pump.Tick(3, 5);
    Equal(2, ordinary._count);
    Equal(2, tester._count);
  }

  [Suite("testing a viewer allocates nothing per frame")]
  public static void TestAllocations()
  {
    var feed = Live();
    var pump = new OverlayKeyPump { Source = feed };
    var ordinary = new OverlayKeyFeedTests();
    var tester = new OverlayKeyFeedTests();
    pump.Subscribe(ordinary);
    pump.SetTest(tester, true, 0);
    for (int pass = 0; pass < 2; pass++)
    {
      long before = GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 2000; i++)
      {
        if (i % 2 == 0)
        {
          feed.OnHook(A, 4, true, Now, passes: false);
          feed.OnHook(A, 4, false, Now);
        }
        pump.Tick(pass * 2000 + i + 1, i);
      }
      long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
      if (pass == 1)
        Equal(0L, bytes);
    }
    Equal(4000, tester._count);
    Equal(0, ordinary._count);
  }
}
