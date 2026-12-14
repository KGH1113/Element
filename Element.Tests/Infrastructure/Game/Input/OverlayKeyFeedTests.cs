using System;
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
}
