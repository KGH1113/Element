using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using SkyHook;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game.Input;

// A hook giving only the first six keys of a chord, against the keyboard's own state (OverlayKeyFeed's `physical`).
// Assumed: only bound keys are read, never on replay or unfocused frames; a key it reports down that the pump lacks is pressed
// at the frame's time unless a hook edge touched it under 50 ms ago; a key it reports up is released once 50 ms past the hook's
// edge and after it once agreed; keys already held when a reset or test began are not imported until released; null is unknown.
internal sealed class ViewerKeyRecoveryTests : IOverlayKeySubscriber, IOverlayKeyBindings
{
  private const long Now = TimeSpan.TicksPerSecond;
  private static readonly KeyLabel[] Labels = new KeyLabel[20];
  private readonly List<string> _got = new();
  private readonly string[] _binds;

  static ViewerKeyRecoveryTests()
  {
    for (int i = 0; i < Labels.Length; i++)
      Labels[i] = SkyHookKeyMapper.UnityKeyToSkyHookKey(K(i));
  }

  private ViewerKeyRecoveryTests(params string[] binds) => _binds = binds;

  public void OnKey(in OverlayKeyEvent key) => _got.Add(key.Binding + (key.Down ? "+" : "-"));

  public void CollectBindings(ISet<string> target) => target.UnionWith(_binds);

  private static KeyCode K(int i) => KeyCode.A + i;

  private sealed class Rig
  {
    public readonly HashSet<KeyCode> Held = new(),
      Unknown = new();
    public readonly List<KeyCode> Asked = new();
    public readonly OverlayKeyPump Pump = new();
    public readonly OverlayKeyFeed Feed;
    public KeyViewerPlay Play;
    public KeyViewerInput Input;
    public bool Rendering,
      Notes;
    public int Changes;
    private KeyViewerTab _tab;
    private int _frame,
      _keys;

    public Rig() =>
      Feed = new(
        () => Rendering,
        () => true,
        () => Now,
        null,
        null,
        (k, _) =>
        {
          Asked.Add(k);
          return Unknown.Contains(k) ? null : Held.Contains(k);
        }
      );

    // A viewer of keys A, B, C... (or the tab given) and a KPS box.
    public KeyViewerPlay Keys(int count, KeyViewerTab tab = null)
    {
      tab ??= new KeyViewerTab { Stats = { new KeyViewerStat() } };
      for (int i = 0; i < count; i++)
        tab.Keys.Add(new KeyViewerKey { Binding = KeyNames.Binding(K(i)), Note = { Enabled = Notes } });
      Pump.Source = Feed;
      _keys = tab.Keys.Count;
      _tab = tab;
      Input = new KeyViewerInput(Pump);
      Input.Add(Play = new KeyViewerPlay(tab, new()));
      Frame(9, 0, 0, true); // a neutral first frame, before any press
      return Play;
    }

    // The viewer made again from the same tab, as the overlay does when it is edited: a play with nothing counted.
    public KeyViewerPlay Rebuild()
    {
      Input.Remove(Play);
      Play = new KeyViewerPlay(_tab.Clone(), new());
      Changes = 0;
      Play.CountChanged += (_, _, _) => Changes++;
      Input.Add(Play);
      return Play;
    }

    public void Hook(int from, int to, bool down, long ticks = Now)
    {
      for (int i = from; i < to; i++)
        Feed.OnHook(Labels[i], 4, down, ticks);
    }

    // One frame: hook edges for keys from..to-1, then the pump's tick.
    public void Frame(double now, int from, int to, bool down, long ticks = Now)
    {
      Hook(from, to, down, ticks);
      Pump.Tick(++_frame, now);
      Play?.Advance(now);
    }

    public void Hold(int n)
    {
      Held.Clear();
      for (int i = 0; i < n; i++)
        Held.Add(K(i));
    }

    public int Downs()
    {
      int downs = 0;
      for (int i = 0; i < _keys; i++)
        if (Play.IsDown(i))
          downs++;
      return downs;
    }
  }

  [Suite("chords of 5 to 20 keys all count, once, and release together when the hook gives only the first six")]
  public static void Chords()
  {
    foreach (int n in new[] { 5, 6, 7, 8, 9, 12, 16, 20 })
    {
      var r = new Rig();
      var play = r.Keys(n);
      if (n == 9)
        r.Unknown.Add(K(8)); // unknown: left as the hook left it
      int expected = n == 9 ? 8 : n,
        first = Math.Min(6, n);
      r.Hold(n);
      r.Hook(0, 1, true); // repeated in the frame
      r.Frame(11, 0, first, true);
      Equal(expected, r.Downs());
      Equal(expected, (int)play.Stat(0));
      for (int i = 0; i < expected; i++)
      {
        Equal(1, play.Count(i));
        Equal(11d, play.CountedAt(i));
      }
      r.Frame(11.016, first, expected, true); // the hook's own late downs
      for (int i = 0; i < expected; i++)
        Equal(1, play.Count(i));
      r.Hold(0);
      r.Frame(12, 0, first, false);
      Equal(0, r.Downs());
    }
  }

  [Suite("the 16K preset lights all sixteen with six input events and simulated macOS state in both modes")]
  public static void StockViewer()
  {
    // Caps Lock is event-only. Backslash also needs to work with the other chord keys.
    KeyCode[] edges =
    {
      KeyCode.CapsLock,
      KeyCode.Backslash,
      KeyCode.Tab,
      KeyCode.Alpha1,
      KeyCode.Backspace,
      KeyCode.C,
    };
    ushort[] usages = { 0x39, 0x31, 0x2b, 0x1e, 0x2a, 0x06 };
    // The other ten are 2, E, P, =, space, period, return and three side-specific modifiers.
    var codes = new HashSet<ushort> { 0x13, 0x0e, 0x23, 0x18, 0x31, 0x2f, 0x24, 0x2A };
    foreach (bool asyncActive in new[] { true, false })
    {
      bool held = false;
      int frame = 0;
      var feed = new OverlayKeyFeed(
        () => false,
        () => asyncActive,
        () => Now,
        key => frame == 2 && Array.IndexOf(edges, key) >= 0,
        key => frame == 4 && Array.IndexOf(edges, key) >= 0,
        (key, usage) =>
          MacViewerKeyState.TryRead(
            key,
            code => held && codes.Contains(code),
            () => held ? 0x2041UL : 0,
            out bool down,
            usage
          )
            ? down
            : null
      );
      var pump = new OverlayKeyPump { Source = feed };
      var tab = KeyViewerFirstRun.Settings().Find(KeyViewerFirstRun.HandTab);
      using var input = new KeyViewerInput(pump);
      KeyViewerPlay play = new(tab, new());
      input.Add(play);
      void Tick(double now, bool? transition)
      {
        if (transition.HasValue)
        {
          held = transition.Value;
          if (asyncActive)
            for (int i = 0; i < edges.Length; i++)
              feed.OnHook(SkyHookKeyMapper.UnityKeyToSkyHookKey(edges[i]), usages[i], held, Now);
        }
        pump.Tick(++frame, now);
        play.Advance(now);
      }
      Tick(8, null);
      Tick(9, true);
      Tick(9.1, null);
      for (int i = 0; i < tab.Keys.Count; i++)
      {
        Check(play.IsDown(i) && !play.GhostDown(i), "held once: " + tab.Keys[i].Binding);
        Equal(1, play.Count(i));
        Equal(9d, play.CountedAt(i));
      }
      Equal(16, pump.Held.Count);
      Equal(16d, play.Stat(0));
      Equal(16d, play.Stat(1));
      Tick(9.2, false);
      Equal(0, pump.Held.Count);
      for (int i = 0; i < tab.Keys.Count; i++)
        Check(!play.IsDown(i) && play.Count(i) == 1, "released once: " + tab.Keys[i].Binding);
    }
  }

  [Suite("a premature macOS backslash up keeps one continuous key, count and note until physical release")]
  public static void BackslashHold()
  {
    foreach (bool sameFrame in new[] { true, false })
    {
      var r = new Rig();
      var play = r.Keys(
        0,
        new KeyViewerTab
        {
          Keys =
          {
            new KeyViewerKey { Binding = "BACKSLASH", Note = { Enabled = true } },
          },
          Stats = { new KeyViewerStat { Kind = KeyViewerStatKind.Total } },
        }
      );
      var seen = new ViewerKeyRecoveryTests("BACKSLASH");
      r.Pump.Subscribe(seen);
      r.Held.Add(KeyCode.Backslash);
      r.Feed.OnHook(KeyLabel.BackSlash, 0x31, true, Now - 100000);
      if (!sameFrame)
        r.Frame(10, 0, 0, true);
      r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now);
      r.Frame(10.01, 0, 0, true);
      Check(play.IsDown(0), "a false backslash up must not turn off the box, even for one frame");
      r.Frame(10.15, 0, 0, true);
      Check(play.IsDown(0) && play.Count(0) == 1, "one uninterrupted backslash press");
      Equal(1d, play.Stat(0));
      Equal(1, play.NoteCount);
      Check(play.Note(0).Near == 0 && play.Note(0).Far > 60, "the note must continue growing from the first press");
      Equal("BACKSLASH+", string.Join("|", seen._got));
      r.Held.Clear();
      r.Frame(10.16, 0, 0, false);
      Check(!play.IsDown(0), "release even when the hook already sent its up");
      r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now);
      r.Frame(10.17, 0, 0, false);
      Equal("BACKSLASH+|BACKSLASH-", string.Join("|", seen._got));
    }
  }

  [Suite("a new backslash press in the same frame as a release retains both original hook times")]
  public static void BackslashRetrigger()
  {
    var r = new Rig();
    var play = r.Keys(0, new KeyViewerTab { Keys = { new KeyViewerKey { Binding = "BACKSLASH" } } });
    var seen = new ViewerKeyRecoveryTests("BACKSLASH");
    r.Pump.Subscribe(seen);
    r.Held.Add(KeyCode.Backslash);
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, true, Now - 300000);
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now - 200000);
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, true, Now - 100000);
    r.Frame(11, 0, 0, true);
    Equal("BACKSLASH+|BACKSLASH-|BACKSLASH+", string.Join("|", seen._got));
    Equal(2, play.Count(0));
    Equal(10.99, play.CountedAt(0), 1e-9);
    r.Held.Clear();
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now);
    r.Frame(11.01, 0, 0, false);
    Check(!play.IsDown(0), "an actual key-up needs no delay");
  }

  [Suite("macOS backslash aliases cannot release another position's hold or count it again")]
  public static void BackslashPositions()
  {
    foreach (var (usage, position) in new (ushort, ushort)[] { (0x31, 0x2A), (0x32, 0x2A), (0x64, 0x0A), (0x89, 0x5D) })
    {
      bool down = false;
      ushort asked = 0;
      var feed = new OverlayKeyFeed(
        () => false,
        () => true,
        () => Now,
        null,
        null,
        (key, source) =>
          MacViewerKeyState.TryRead(
            key,
            code =>
            {
              asked = code;
              return down && code == position;
            },
            () => 0,
            out bool held,
            source
          )
            ? held
            : null
      );
      var pump = new OverlayKeyPump { Source = feed };
      var seen = new ViewerKeyRecoveryTests("BACKSLASH");
      pump.Subscribe(seen);
      pump.Tick(1, 10);
      Equal((ushort)0x2A, asked);
      down = true;
      feed.OnHook(KeyLabel.BackSlash, usage, true, Now);
      pump.Tick(2, 11);
      Equal(position, asked);
      ushort other = (ushort)(usage == 0x31 ? 0x64 : 0x31);
      for (int i = 0; i < 3; i++)
      {
        feed.OnHook(KeyLabel.BackSlash, other, true, Now);
        feed.OnHook(KeyLabel.BackSlash, other, false, Now);
      }
      pump.Tick(3, 11.01);
      Equal(position, asked);
      Equal("BACKSLASH+", string.Join("|", seen._got));
      down = false;
      pump.Tick(4, 11.02);
      Equal("BACKSLASH+|BACKSLASH-", string.Join("|", seen._got));
      pump.Tick(5, 11.03);
      Equal((ushort)0x2A, asked);
    }
  }

  [Suite("a backslash recovered from a missing press respects focus, replay and loss of its binding")]
  public static void BackslashOwnership()
  {
    var r = new Rig();
    var play = r.Keys(0, new KeyViewerTab { Keys = { new KeyViewerKey { Binding = "BACKSLASH" } } });
    r.Held.Add(KeyCode.Backslash);
    r.Frame(10, 0, 0, true);
    Check(play.IsDown(0) && play.Count(0) == 1, "a press with no hook edge is recovered once");
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now);
    r.Frame(10.01, 0, 0, true);
    Check(play.IsDown(0), "the early up did not end the press");
    r.Feed.SetFocus(false);
    r.Asked.Clear();
    r.Frame(10.02, 0, 0, true);
    Check(!play.IsDown(0) && r.Asked.Count == 0, "focus loss releases without polling");
    r.Feed.SetFocus(true);
    r.Frame(10.03, 0, 0, true);
    Check(!play.IsDown(0) && play.Count(0) == 1, "a hold from another window is not imported");
    r.Rendering = true;
    r.Asked.Clear();
    r.Feed.OnReplay(KeyCode.Backslash, true, 0);
    r.Feed.OnReplay(KeyCode.Backslash, false, 0);
    r.Frame(10.04, 0, 0, true);
    Check(!play.IsDown(0) && play.Count(0) == 2 && r.Asked.Count == 0, "recorded release wins");
    r.Rendering = false;
    r.Held.Clear();
    r.Frame(10.05, 0, 0, true);
    r.Held.Add(KeyCode.Backslash);
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, true, Now);
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now);
    r.Frame(10.06, 0, 0, true);
    Equal(1, r.Pump.Held.Count);
    r.Input.Remove(play);
    r.Asked.Clear();
    r.Frame(10.07, 0, 0, true);
    Check(r.Pump.Held.Count == 0 && r.Asked.Count == 0, "removing a viewer retires its recovered key");
  }

  [Suite("repeated macOS backslash corrections keep one count and allocate nothing per frame")]
  public static void BackslashCorrections()
  {
    var r = new Rig();
    var play = r.Keys(0, new KeyViewerTab { Keys = { new KeyViewerKey { Binding = "BACKSLASH" } } });
    r.Held.Add(KeyCode.Backslash);
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, true, Now);
    for (int pass = 0; pass < 2; pass++)
    {
      long before = GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 500; i++)
      {
        r.Asked.Clear();
        r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now);
        r.Frame(10 + pass + i * .002, 0, 0, false);
      }
      if (pass == 1)
        Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }
    Check(play.Count(0) == 1 && play.IsDown(0), "one continuous hold across 1000 frames");
    r.Unknown.Add(KeyCode.Backslash);
    r.Feed.OnHook(KeyLabel.BackSlash, 0x31, false, Now);
    r.Frame(12, 0, 0, false);
    Check(!play.IsDown(0), "if the physical state becomes unavailable the hook release wins");
  }

  [Suite("polling aliases and a semicolon hook refer to the same held keys as macOS samples")]
  public static void AliasEdges()
  {
    foreach (KeyCode alias in new[] { KeyCode.Colon, KeyCode.Pipe, KeyCode.LeftWindows, KeyCode.RightWindows })
    {
      KeyCode physical = KeyNames.MacPhysicalKey(alias);
      var listener = new ViewerKeyRecoveryTests(KeyNames.Binding(physical));
      int frame = 0;
      var pump = new OverlayKeyPump();
      var feed = new OverlayKeyFeed(
        () => false,
        () => false,
        () => Now,
        key => frame == 1 && key == alias,
        key => frame == 4 && key == physical,
        (key, _) => key == physical ? frame == 1 || frame == 3 : null
      );
      pump.Source = feed;
      pump.Subscribe(listener);
      for (; frame <= 4; ++frame)
        pump.Tick(frame, frame);
      string press = listener._binds[0] + "+",
        release = listener._binds[0] + "-";
      Equal(string.Join(",", press, release, press, release), string.Join(",", listener._got));
    }
    var rig = new Rig();
    var play = rig.Keys(0, new KeyViewerTab { Keys = { new KeyViewerKey { Binding = "SEMICOLON" } } });
    rig.Held.Add(KeyCode.Semicolon);
    rig.Feed.OnHook(KeyLabel.Semicolon, 0x33, true, Now);
    rig.Frame(10, 0, 0, false);
    rig.Held.Clear();
    rig.Frame(10.08, 0, 0, false);
    Check(!play.IsDown(0) && play.Count(0) == 1, "the correcting release is for the original semicolon");
    rig.Held.Add(KeyCode.Semicolon);
    rig.Frame(10.2, 0, 0, false);
    Check(play.IsDown(0) && play.Count(0) == 2, "the next press is not held over");
  }

  [Suite("macOS polling separates folded right modifiers without losing both sides or a fast tap")]
  public static void ModifierSides()
  {
    foreach (
      var (left, right) in new[]
      {
        (KeyCode.LeftShift, KeyCode.RightShift),
        (KeyCode.LeftControl, KeyCode.RightControl),
        (KeyCode.LeftAlt, KeyCode.RightAlt),
        (KeyCode.LeftMeta, KeyCode.RightMeta),
      }
    )
    {
      int frame = 0;
      bool leftHeld = false,
        rightHeld = false,
        down = false,
        up = false;
      var listener = new ViewerKeyRecoveryTests(KeyNames.Binding(left), KeyNames.Binding(right));
      var pump = new OverlayKeyPump
      {
        Source = new OverlayKeyFeed(
          () => false,
          () => false,
          () => Now,
          key => down && key == left,
          key => up && key == left,
          (key, _) =>
            key == left ? leftHeld
            : key == right ? rightHeld
            : null
        ),
      };
      pump.Subscribe(listener);
      void Step(bool l, bool r, bool press = false, bool release = false)
      {
        (leftHeld, rightHeld, down, up) = (l, r, press, release);
        pump.Tick(++frame, frame * .01);
      }
      string l = KeyNames.Binding(left),
        r = KeyNames.Binding(right);
      Step(false, false);
      Step(false, true, press: true);
      Equal(r + "+", string.Join(",", listener._got));
      Step(false, true, press: true, release: true);
      Equal(r + "+," + l + "+," + l + "-", string.Join(",", listener._got));
      Step(false, false, release: true);
      Equal(0, pump.Held.Count);
      Equal(r + "-", listener._got[3]);

      listener._got.Clear();
      Step(true, false, press: true);
      for (int i = 0; i < 6; i++)
        Step(true, false);
      Step(true, true);
      Equal(2, pump.Held.Count);
      Step(true, false, release: true);
      Equal(1, pump.Held.Count);
      Equal(l, pump.Held[0].Binding);
      Step(false, false, release: true);
      Equal(0, pump.Held.Count);
      Equal(l + "+," + r + "+," + r + "-," + l + "-", string.Join(",", listener._got));
    }
  }

  [Suite("a chord box and a ghost box follow the keyboard's state")]
  public static void GhostAndChord()
  {
    var r = new Rig();
    var tab = new KeyViewerTab();
    tab.Keys.Add(new KeyViewerKey { Binding = "A+B", Ghost = { Enabled = true, Binding = "C" } });
    tab.Keys.Add(new KeyViewerKey { Binding = "D" });
    var play = r.Keys(0, tab);
    r.Hold(4);
    r.Hook(3, 4, true);
    r.Frame(11, 0, 1, true);
    Check(play.IsDown(0) && play.GhostDown(0) && play.IsDown(1), "the chord, its ghost and the plain key are down");
    Check(play.Count(0) == 1 && play.GhostCount(0) == 1, "each counted once");
    r.Hold(0);
    r.Hook(3, 4, false);
    r.Frame(12, 0, 1, false);
    Check(!play.IsDown(0) && !play.GhostDown(0) && !play.IsDown(1), "all let go");
  }

  [Suite("a tap inside one frame is carried as the hook saw it, and stale keyboard state never presses it again")]
  public static void SubframeTap()
  {
    var r = new Rig();
    var play = r.Keys(2);
    var seen = new ViewerKeyRecoveryTests("A", "B");
    r.Pump.Subscribe(seen);
    r.Hold(1);
    r.Hook(0, 1, true, Now - 300000);
    r.Frame(11, 0, 1, false, Now - 100000);
    Equal("A+|A-", string.Join("|", seen._got));
    Equal(10.97, play.CountedAt(0), 1e-9);
    r.Hold(2);
    r.Frame(11.016, 1, 2, true);
    Check(play.Count(0) == 1 && !play.IsDown(0) && play.IsDown(1), "A not pressed again, B down");
  }

  [Suite("only the keys a shown viewer binds, a disabled ghost's not among them, are asked of the keyboard")]
  public static void OnlyBound()
  {
    var r = new Rig();
    var tab = new KeyViewerTab();
    for (int i = 0; i < 6; i++)
      tab.Keys.Add(new KeyViewerKey { Binding = KeyNames.Binding(K(i)) });
    tab.Keys[0].Ghost = new KeyViewerGhost { Enabled = false, Binding = "G" };
    r.Keys(0, tab);
    r.Frame(11, 0, 1, true);
    Check(r.Asked.Count > 0, "the bound keys are asked");
    foreach (KeyCode key in r.Asked)
      Check(key >= KeyCode.A && key <= KeyCode.F, "asked about " + key);
  }

  [Suite("while testing the keyboard's keys go only to the tester, and its first frame invents nothing")]
  public static void Testing()
  {
    var r = new Rig();
    var play = r.Keys(6);
    var ordinary = new ViewerKeyRecoveryTests("A", "B", "C", "D", "E", "F");
    var tester = new ViewerKeyRecoveryTests("G", "H", "I", "J");
    r.Pump.Subscribe(ordinary);
    r.Pump.SetTest(tester, true, 10.5);
    r.Asked.Clear();
    r.Held.UnionWith(new[] { K(0), K(7), K(8) }); // I was already held when the test began
    r.Frame(11, 7, 8, true);
    Equal("H+", string.Join("|", tester._got));
    r.Held.Add(K(9)); // J is pressed after, and the hook misses it
    r.Frame(12, 6, 7, true);
    Check(
      tester._got.Count == 3 && tester._got.Contains("G+") && tester._got.Contains("J+"),
      "J is made up, I never: " + string.Join("|", tester._got)
    );
    Equal(0, ordinary._got.Count + play.Count(0));
    foreach (KeyCode key in r.Asked)
      Check(key >= KeyCode.G && key <= KeyCode.J, "only the tester's keys are asked: " + key);
  }

  [Suite(
    "replay and a window without focus sample nothing, and the first frame after resuming holds nothing that was down"
  )]
  public static void NoSampling()
  {
    var replay = new Rig { Rendering = true };
    replay.Keys(3);
    replay.Hold(3);
    replay.Frame(11, 0, 1, true);
    Equal(0, replay.Asked.Count + replay.Downs());
    var r = new Rig();
    var play = r.Keys(3);
    r.Hold(3);
    r.Frame(11, 0, 1, true);
    Equal(3, r.Downs());
    r.Feed.SetFocus(false);
    r.Asked.Clear();
    r.Frame(12, 1, 2, false);
    Equal(0, r.Asked.Count + r.Downs());
    r.Feed.SetFocus(true);
    r.Pump.Resume();
    r.Frame(13, 2, 3, true);
    Check(play.IsDown(2) && r.Downs() == 1, "only the key the hook saw; A and B were held before");
  }

  [Suite(
    "a held key the keyboard says is up is let go of on a real hook edge once held 50 ms, never earlier, and once"
  )]
  public static void MissedUps()
  {
    var r = new Rig();
    var play = r.Keys(3);
    var seen = new ViewerKeyRecoveryTests("A", "B", "C");
    r.Pump.Subscribe(seen);
    r.Hold(2);
    r.Frame(11, 0, 2, true);
    r.Held.Remove(K(1));
    r.Frame(11.01, 2, 3, true);
    Check(play.IsDown(1), "too soon to say it was missed");
    r.Frame(11.08, 2, 3, false);
    Check(!play.IsDown(1) && play.IsDown(0), "the missed release is made up and the held key stays");
    r.Hold(0);
    r.Frame(11.2, 0, 2, false); // the hook's own ups, B's late
    Equal(2, seen._got.FindAll(e => e == "A-" || e == "B-").Count);
    Equal(1, play.Count(1));
  }

  [Suite("a viewer made again while keys are held shows them held, counts nothing, and counts the next real press")]
  public static void RebuiltPlayShowsHeldKeys()
  {
    var r = new Rig { Notes = true };
    var old = r.Keys(8);
    r.Hold(8);
    r.Hook(0, 1, true);
    r.Frame(11, 0, 6, true); // A to F by the hook, G and H made up from the keyboard
    Equal(8, r.Downs());
    Check(old.NoteCount > 0, "the first play made notes");

    var play = r.Rebuild();
    r.Frame(11.1, 0, 0, true); // nothing new from the hook
    Equal(8, r.Downs());
    for (int i = 0; i < 8; i++)
      Equal(0, play.Count(i));
    Equal(0, r.Changes);
    Equal(0, play.NoteCount);
    Equal(0d, play.Stat(0));

    r.Hold(0);
    r.Frame(12, 0, 6, false); // the hook's ups for A to F; G and H are let go from the keyboard
    Equal(0, r.Downs());
    Equal(0, r.Changes);
    Equal(0, play.NoteCount);

    r.Hold(8);
    r.Frame(13, 0, 6, true);
    Equal(8, r.Downs());
    for (int i = 0; i < 8; i++)
      Equal(1, play.Count(i));
    Equal(8, r.Changes);
    Equal(8, (int)play.Stat(0));
    Check(play.NoteCount > 0, "the next real press makes notes");
  }

  [Suite("a viewer made again while an any-key and a chord are held shows both held without counting")]
  public static void RebuiltPlayAnyAndChord()
  {
    var r = new Rig();
    var tab = new KeyViewerTab();
    tab.Keys.Add(new KeyViewerKey { Binding = "A|B" });
    tab.Keys.Add(new KeyViewerKey { Binding = "C+D" });
    r.Keys(0, tab);
    r.Held.UnionWith(new[] { K(0), K(2), K(3) });
    r.Hook(0, 1, true);
    r.Hook(2, 4, true);
    r.Frame(11, 0, 0, true);

    var play = r.Rebuild();
    r.Frame(11.1, 0, 0, true);
    Check(play.IsDown(0) && play.IsDown(1), "the any-key and the chord are held");
    Check(play.Count(0) == 0 && play.Count(1) == 0 && r.Changes == 0, "nothing is counted");

    r.Held.Remove(K(2));
    r.Hook(2, 3, false);
    r.Frame(12, 0, 0, true);
    Check(play.IsDown(0) && !play.IsDown(1), "half a chord is no chord, and A still holds the any-key");
    r.Held.Remove(K(0));
    r.Hook(0, 1, false);
    r.Frame(13, 0, 0, true);
    Check(!play.IsDown(0) && !play.IsDown(1), "all let go");
    Equal(0, r.Changes);

    r.Held.Add(K(1));
    r.Hook(1, 2, true);
    r.Frame(14, 0, 0, true);
    Check(play.IsDown(0) && play.Count(0) == 1 && r.Changes == 1, "B is a real press");
  }

  [Suite(
    "a key held before a reset nobody watched stays unpressed, when watched later, until it is let go and pressed again"
  )]
  public static void HeldBeforeUnwatchedReset()
  {
    var r = new Rig();
    r.Pump.Source = r.Feed;
    var input = new KeyViewerInput(r.Pump); // no viewer yet: nothing is bound, nothing is watched
    r.Frame(9, 0, 0, true);
    r.Held.Add(K(0)); // held in another window
    r.Feed.SetFocus(false);
    r.Feed.SetFocus(true);
    r.Frame(10, 0, 0, true); // the reset, with the key unwatched

    var tab = new KeyViewerTab();
    tab.Keys.Add(new KeyViewerKey { Binding = KeyNames.Binding(K(0)), Note = { Enabled = false } });
    var play = r.Play = new KeyViewerPlay(tab, new());
    input.Add(play);
    r.Frame(11, 0, 0, true);
    r.Frame(11.2, 0, 0, true);
    Check(!play.IsDown(0) && play.Count(0) == 0, "the held key is not imported when it becomes watched");

    r.Held.Clear();
    r.Frame(12, 0, 0, true);
    Check(!play.IsDown(0) && play.Count(0) == 0, "letting it go makes no event");
    r.Held.Add(K(0)); // pressed again, the hook missing it
    r.Frame(13, 0, 0, true);
    Check(play.IsDown(0) && play.Count(0) == 1, "a new press counts");
    r.Held.Clear();
    r.Frame(14, 0, 0, true);
    Check(!play.IsDown(0) && play.Count(0) == 1, "and its release is seen");
  }

  [Suite(
    "a key pressed only on the keyboard, its binding removed, let go unwatched and added again, is neither stuck nor lost"
  )]
  public static void UnwatchedReleaseThenReAdd()
  {
    var r = new Rig();
    var play = r.Keys(1);
    r.Held.Add(K(0));
    r.Frame(11, 0, 0, true); // the hook missed it; the keyboard says so
    Check(play.IsDown(0) && play.Count(0) == 1, "the keyboard press is made up");

    r.Input.Remove(play); // every binding of the key is gone
    r.Held.Clear();
    r.Frame(12, 0, 0, true);
    r.Frame(12.5, 0, 0, true); // let go while nobody watches it

    var tab = new KeyViewerTab();
    tab.Keys.Add(new KeyViewerKey { Binding = KeyNames.Binding(K(0)), Note = { Enabled = false } });
    var again = r.Play = new KeyViewerPlay(tab, new());
    r.Input.Add(again);
    r.Frame(13, 0, 0, true);
    Check(!again.IsDown(0) && again.Count(0) == 0, "nothing is stuck down");

    r.Held.Add(K(0));
    r.Frame(14, 0, 0, true);
    Check(again.IsDown(0) && again.Count(0) == 1, "the next press is not lost");
    r.Held.Clear();
    r.Frame(15, 0, 0, true);
    Check(!again.IsDown(0) && again.Count(0) == 1, "and it lets go");
  }

  [Suite("a key held during the test is never imported by a viewer made again once the test is over")]
  public static void TestKeysNotImported()
  {
    var r = new Rig();
    var play = r.Keys(1);
    var tester = new ViewerKeyRecoveryTests("A");
    r.Pump.SetTest(tester, true, 10.5);
    r.Held.Add(K(0));
    r.Hook(0, 1, true);
    r.Frame(11, 0, 0, true);
    Equal("A+", string.Join("|", tester._got));
    Check(!play.IsDown(0) && play.Count(0) == 0, "the normal viewer saw nothing of the test");

    r.Pump.SetTest(tester, false, 11.5);
    var rebuilt = r.Rebuild();
    r.Frame(12, 0, 0, true);
    r.Frame(12.2, 0, 0, true);
    Check(
      !rebuilt.IsDown(0) && rebuilt.Count(0) == 0 && r.Changes == 0,
      "the rebuilt viewer does not take the held key"
    );

    r.Held.Clear();
    r.Frame(13, 0, 0, true);
    Check(!rebuilt.IsDown(0) && rebuilt.Count(0) == 0, "its release is no event");
    r.Held.Add(K(0));
    r.Hook(0, 1, true);
    r.Frame(14, 0, 0, true);
    Check(rebuilt.IsDown(0) && rebuilt.Count(0) == 1 && r.Changes == 1, "a new press counts");
  }

  [Suite("chord frames reach the play without allocating once warmed")]
  public static void Allocations()
  {
    var r = new Rig();
    var play = r.Keys(20);
    for (int pass = 0; pass < 2; pass++)
    {
      long before = GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 500; i++)
      {
        r.Asked.Clear();
        r.Hold(i % 2 == 0 ? 20 : 0);
        r.Frame(11 + pass * 1000 + i * .1, 0, 6, i % 2 == 0);
      }
      if (pass == 1)
        Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }
    Equal(500, play.Count(19) + r.Downs());
  }
}
