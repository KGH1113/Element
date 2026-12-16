using System;
using System.Collections.Generic;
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

  [Suite("a play names every key its boxes and ghosts listen for, chords and any-key bindings split, and never clears")]
  public static void PlayBindings()
  {
    var tab = new KeyViewerTab
    {
      Keys =
      {
        new KeyViewerKey { Binding = "A" },
        new KeyViewerKey
        {
          Binding = "LEFT CTRL + J",
          Ghost = new KeyViewerGhost { Enabled = true, Binding = "K|L" },
        },
        new KeyViewerKey { Binding = "A" },
        new KeyViewerKey { Binding = "" },
        new KeyViewerKey
        {
          Binding = "S+",
          Ghost = new KeyViewerGhost { Enabled = true, Binding = "S+" },
        },
        new KeyViewerKey { Binding = "+" },
        new KeyViewerKey
        {
          Binding = "D",
          Ghost = new KeyViewerGhost { Enabled = false, Binding = "F" },
        },
      },
    };
    var play = new KeyViewerPlay(tab, new());
    var target = new HashSet<string> { "X" };
    play.CollectBindings(target);
    Check(
      target.SetEquals(new[] { "X", "A", "LEFT CTRL", "J", "K", "L", "S", "+", "D" }),
      "the keys: " + string.Join(", ", target)
    );
    var again = new HashSet<string>(target);
    play.CollectBindings(target);
    Check(target.SetEquals(again), "asking again adds nothing new");
  }

  [Suite("the pump counts a change in what is listened to: subscribers that name keys, tests and viewers' own say")]
  public static void BindingVersion()
  {
    var pump = new OverlayKeyPump();
    int version = pump.BindingVersion;
    var plain = new Quiet();
    var named = new Listener("A");
    var other = new Listener("B");

    pump.Subscribe(plain);
    Equal(version, pump.BindingVersion);
    pump.Subscribe(named);
    Equal(++version, pump.BindingVersion);
    pump.Subscribe(named);
    Equal(version, pump.BindingVersion);
    pump.Subscribe(other);
    Equal(++version, pump.BindingVersion);
    pump.Unsubscribe(plain);
    pump.Unsubscribe(plain);
    Equal(version, pump.BindingVersion);
    pump.Unsubscribe(other);
    Equal(++version, pump.BindingVersion);
    pump.Unsubscribe(other);
    Equal(version, pump.BindingVersion);
    pump.BindingsChanged();
    Equal(++version, pump.BindingVersion);

    // A test starting and ending changes what is listened to; one that does nothing does not.
    var tester = new Listener("T");
    pump.SetTest(tester, true, 1);
    Equal(++version, pump.BindingVersion);
    pump.SetTest(tester, true, 2);
    pump.SetTest(other, false, 2);
    pump.SetTest(null, true, 2);
    Equal(version, pump.BindingVersion);
    pump.SetTest(tester, false, 3);
    Equal(++version, pump.BindingVersion);
    pump.SetTest(tester, false, 4);
    Equal(version, pump.BindingVersion);
  }

  [Suite("the pump names the tested viewer's keys alone during a test, and every subscriber's otherwise")]
  public static void PumpBindings()
  {
    var pump = new OverlayKeyPump();
    var a = new Listener("A", "S");
    var b = new Listener("B");
    var tester = new Listener("T", "Y");
    pump.Subscribe(a);
    pump.Subscribe(new Quiet());
    pump.Subscribe(b);

    var target = new HashSet<string> { "X" };
    pump.CollectBindings(target);
    Check(target.SetEquals(new[] { "X", "A", "S", "B" }), "everyone's: " + string.Join(", ", target));

    pump.SetTest(tester, true, 1);
    target = new HashSet<string> { "X" };
    pump.CollectBindings(target);
    Check(target.SetEquals(new[] { "X", "T", "Y" }), "the tester's alone: " + string.Join(", ", target));
    tester.Names.Add("Z");
    target.Clear();
    pump.CollectBindings(target);
    Check(target.SetEquals(new[] { "T", "Y", "Z" }), "as it is now: " + string.Join(", ", target));

    // A viewer in test that does not name its keys names none, and the others still stay out.
    var silent = new Listener();
    pump.SetTest(tester, false, 2);
    pump.SetTest(silent, true, 2);
    target = new HashSet<string> { "X" };
    pump.CollectBindings(target);
    Check(target.SetEquals(new[] { "X" }), "nothing: " + string.Join(", ", target));

    pump.SetTest(silent, false, 3);
    target = new HashSet<string>();
    pump.CollectBindings(target);
    Check(target.SetEquals(new[] { "A", "S", "B" }), "everyone's again: " + string.Join(", ", target));
  }

  [Suite("the shown viewers' plays are named through their input, and adding or removing one is a change")]
  public static void InputBindings()
  {
    var pump = new OverlayKeyPump();
    int version = pump.BindingVersion;
    var input = new KeyViewerInput(pump);
    Equal(++version, pump.BindingVersion);
    var first = new KeyViewerPlay(new KeyViewerTab { Keys = { new KeyViewerKey { Binding = "A" } } }, new());
    var second = new KeyViewerPlay(
      new KeyViewerTab
      {
        Keys =
        {
          new KeyViewerKey
          {
            Binding = "S+D",
            Ghost = new KeyViewerGhost { Enabled = true, Binding = "F" },
          },
        },
      },
      new()
    );

    input.Add(first);
    Equal(++version, pump.BindingVersion);
    input.Add(first);
    Equal(version, pump.BindingVersion);
    input.Add(second);
    Equal(++version, pump.BindingVersion);
    var target = new HashSet<string> { "X" };
    pump.CollectBindings(target);
    Check(target.SetEquals(new[] { "X", "A", "S", "D", "F" }), "both plays: " + string.Join(", ", target));

    input.Remove(first);
    Equal(++version, pump.BindingVersion);
    input.Remove(first);
    Equal(version, pump.BindingVersion);
    target.Clear();
    pump.CollectBindings(target);
    Check(target.SetEquals(new[] { "S", "D", "F" }), "one play: " + string.Join(", ", target));

    input.Dispose();
    Equal(++version, pump.BindingVersion);
    input.Dispose();
    Equal(version, pump.BindingVersion);
    target.Clear();
    pump.CollectBindings(target);
    Equal(0, target.Count);
  }

  [Suite("collecting keys allocates nothing once the set holds them")]
  public static void NoAllocation()
  {
    var pump = new OverlayKeyPump();
    var input = new KeyViewerInput(pump);
    input.Add(
      new KeyViewerPlay(
        new KeyViewerTab
        {
          Keys =
          {
            new KeyViewerKey
            {
              Binding = "A",
              Ghost = new KeyViewerGhost { Enabled = true, Binding = "B|C" },
            },
            new KeyViewerKey { Binding = "LEFT CTRL+J" },
          },
        },
        new()
      )
    );
    pump.Subscribe(new Listener("Q"));
    var target = new HashSet<string>();
    pump.CollectBindings(target);
    for (int i = 0; i < 1000; i++)
      pump.CollectBindings(target);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100000; i++)
      pump.CollectBindings(target);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "collecting allocated " + allocated + " bytes");
    Equal(6, target.Count);
  }

  private sealed class Quiet : IOverlayKeySubscriber
  {
    public void OnKey(in OverlayKeyEvent key) { }
  }

  private sealed class Listener : IOverlayKeySubscriber, IOverlayKeyBindings
  {
    public Listener(params string[] names) => Names = new List<string>(names);

    public List<string> Names { get; }

    public void OnKey(in OverlayKeyEvent key) { }

    public void CollectBindings(ISet<string> target)
    {
      foreach (string name in Names)
        target.Add(name);
    }
  }
}
