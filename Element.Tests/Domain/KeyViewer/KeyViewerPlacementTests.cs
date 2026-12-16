using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>
/// Where a new key viewer box goes, checked against a plain copy of ElementNote's placeNewElement that scans every
/// square of each ring instead of walking its edge.
/// </summary>
internal static class KeyViewerPlacementTests
{
  private static readonly Rect View = new(0, 0, 1000, 600);

  [Suite("an empty viewer puts a box at the middle of the view on the grid")]
  public static void Middle()
  {
    var tab = new KeyViewerTab();
    Equal(new Vector2(450, 280), KeyViewerPlacement.Find(tab, View, default, 100, 40, 1));
    Equal(new Vector2(448, 280), KeyViewerPlacement.Find(tab, View, default, 100, 40, 8));
    // A grid is a whole number of at least 1; halves round up.
    Equal(new Vector2(450, 279), KeyViewerPlacement.Find(tab, View, default, 100, 40, 2.5f));
    foreach (float grid in new[] { 0f, -4f, .4f, float.NaN, float.PositiveInfinity })
      Equal(new Vector2(450, 280), KeyViewerPlacement.Find(tab, View, default, 100, 40, grid));
    Equal(new Vector2(450, 280), KeyViewerPlacement.Find(null, View, default, 100, 40, 1));
    // A view that does not start at the origin.
    Equal(new Vector2(-300, 180), KeyViewerPlacement.Find(tab, new Rect(-700, 100, 900, 200), default, 100, 40, 1));
  }

  [Suite("the first run's viewer is gone round, and what is placed is as ElementNote places it")]
  public static void FirstRun()
  {
    KeyViewerTab hand = KeyViewerFirstRun.Settings().Find(KeyViewerFirstRun.HandTab);
    Check(hand.Keys.Count > 0 && hand.Stats.Count > 0, "keys and stats to avoid");
    foreach (Rect view in new[] { new Rect(-200, -200, 1600, 900), new Rect(0, 0, 1200, 700) })
    foreach (float grid in new[] { 1f, 8f, 20f })
    {
      Vector2 at = KeyViewerPlacement.Find(hand, view, default, 150, 60, grid);
      Equal(Reference(hand, view, default, 150, 60, grid), at);
      Check(Free(hand, view, default, at, 150, 60), "free at " + at + " in " + view);
    }
  }

  [Suite("a part of the view something lies over is kept clear, and none with no area is")]
  public static void Covered()
  {
    var tab = new KeyViewerTab();
    Rect minimap = new(400, 200, 200, 200);
    Vector2 at = KeyViewerPlacement.Find(tab, View, minimap, 100, 40, 1);
    Check(at != new Vector2(450, 280), "not under the minimap: " + at);
    Check(Free(tab, View, minimap, at, 100, 40), "clear of it");
    Equal(Reference(tab, View, minimap, 100, 40, 1), at);

    foreach (
      Rect none in new[]
      {
        default,
        new Rect(450, 280, 0, 0),
        new Rect(450, 280, 0, 90),
        new Rect(450, 280, 90, 0),
        new Rect(float.NaN, 0, 40, 40),
      }
    )
      Equal(new Vector2(450, 280), KeyViewerPlacement.Find(tab, View, none, 100, 40, 1));
  }

  [Suite("places are whole steps of the grid from the middle")]
  public static void Grid()
  {
    KeyViewerTab hand = KeyViewerFirstRun.Settings().Find(KeyViewerFirstRun.HandTab);
    foreach (float grid in new[] { 1f, 3f, 7f, 8f, 20f, 25f })
    {
      Vector2 at = KeyViewerPlacement.Find(hand, new Rect(0, 0, 1200, 700), default, 120, 50, grid);
      Check(at.x % grid == 0 && at.y % grid == 0, "on a grid of " + grid + ": " + at);
      Equal(Reference(hand, new Rect(0, 0, 1200, 700), default, 120, 50, grid), at);
    }
  }

  [Suite("where nothing is free, in a tiny or a full view, the middle is the answer")]
  public static void TinyAndFull()
  {
    var tab = new KeyViewerTab();
    Equal(new Vector2(-20, 5), KeyViewerPlacement.Find(tab, new Rect(0, 0, 60, 50), default, 100, 40, 1));
    // A box that cannot sit inside the view with the gap round it: the middle, even though it does not fit.
    Equal(new Vector2(5, 5), KeyViewerPlacement.Find(tab, View, default, 990, 590, 1));

    tab.Stats.Add(
      new KeyViewerStat
      {
        X = 0,
        Y = 0,
        Width = 1000,
        Height = 600,
      }
    );
    Equal(new Vector2(450, 280), KeyViewerPlacement.Find(tab, View, default, 100, 40, 1));
    Equal(new Vector2(448, 280), KeyViewerPlacement.Find(tab, View, default, 100, 40, 8));
    Equal(
      new Vector2(450, 280),
      KeyViewerPlacement.Find(new KeyViewerTab(), View, new Rect(-10, -10, 2000, 2000), 100, 40, 1)
    );

    // No real view: the middle of what there is, never a failure.
    Equal(
      new Vector2(-40, -10),
      KeyViewerPlacement.Find(new KeyViewerTab(), new Rect(10, 10, 0, 0), default, 100, 40, 1)
    );
    Equal(
      Vector2.zero,
      KeyViewerPlacement.Find(new KeyViewerTab(), new Rect(float.NaN, float.NaN, 5, 5), default, 100, 40, 1)
    );
    KeyViewerPlacement.Find(
      new KeyViewerTab(),
      new Rect(0, 0, float.PositiveInfinity, float.PositiveInfinity),
      default,
      100,
      40,
      1
    );
    KeyViewerPlacement.Find(new KeyViewerTab(), View, default, float.NaN, -50, 1);
  }

  [Suite("keys, ghost keys, and stat, graph, image and knob boxes all keep a new box off them")]
  public static void EveryKind()
  {
    var centre = new Vector2(450, 280);
    var makers = new Dictionary<string, Func<KeyViewerTab>>
    {
      ["key"] = () =>
        new KeyViewerTab
        {
          Keys =
          {
            new KeyViewerKey
            {
              X = 450,
              Y = 280,
              Width = 100,
              Height = 40,
            },
          },
        },
      ["key with a ghost"] = () =>
        new KeyViewerTab
        {
          Keys =
          {
            new KeyViewerKey
            {
              X = 450,
              Y = 280,
              Width = 100,
              Height = 40,
              Ghost = new KeyViewerGhost { Enabled = true, Binding = "G" },
            },
          },
        },
      ["statistic"] = () => Stat(KeyViewerVisualKind.Statistic),
      ["graph"] = () => Stat(KeyViewerVisualKind.Graph),
      ["image"] = () => Stat(KeyViewerVisualKind.Image),
      ["knob"] = () => Stat(KeyViewerVisualKind.Knob),
    };
    foreach (var pair in makers)
    {
      KeyViewerTab tab = pair.Value();
      Vector2 at = KeyViewerPlacement.Find(tab, View, default, 100, 40, 1);
      Check(at != centre, pair.Key + " is where the middle was: " + at);
      Check(Free(tab, View, default, at, 100, 40), pair.Key + " is kept off");
      Equal(Reference(tab, View, default, 100, 40, 1), at);
    }

    // The gap counts: right beside a box is too close, a gap away is not.
    var beside = new KeyViewerTab
    {
      Keys =
      {
        new KeyViewerKey
        {
          X = 340,
          Y = 280,
          Width = 100,
          Height = 40,
        },
      },
    };
    Equal(centre, KeyViewerPlacement.Find(beside, View, default, 100, 40, 1));
    var tooClose = new KeyViewerTab
    {
      Keys =
      {
        new KeyViewerKey
        {
          X = 341,
          Y = 280,
          Width = 100,
          Height = 40,
        },
      },
    };
    Check(KeyViewerPlacement.Find(tooClose, View, default, 100, 40, 1) != centre, "one unit inside the gap is blocked");
  }

  [Suite("negative coordinates place like any other")]
  public static void Negative()
  {
    var view = new Rect(-1000, -600, 800, 500);
    var tab = new KeyViewerTab
    {
      Keys =
      {
        new KeyViewerKey
        {
          X = -640,
          Y = -370,
          Width = 90,
          Height = 50,
        },
        new KeyViewerKey
        {
          X = -900,
          Y = -560,
          Width = 60,
          Height = 60,
        },
      },
      Stats =
      {
        new KeyViewerStat
        {
          X = -520,
          Y = -300,
          Width = 200,
          Height = 90,
        },
      },
    };
    foreach (float grid in new[] { 1f, 10f })
    {
      Vector2 at = KeyViewerPlacement.Find(tab, view, new Rect(-400, -200, 200, 100), 80, 40, grid);
      Equal(Reference(tab, view, new Rect(-400, -200, 200, 100), 80, 40, grid), at);
      Check(Free(tab, view, new Rect(-400, -200, 200, 100), at, 80, 40), "free at " + at);
      Check(at.x < 0 && at.y < 0, "in the negative view: " + at);
    }
  }

  [Suite("hidden keys and boxes are not in the way")]
  public static void Hidden()
  {
    var centre = new Vector2(450, 280);
    var tab = new KeyViewerTab
    {
      Keys =
      {
        new KeyViewerKey
        {
          X = 400,
          Y = 250,
          Width = 200,
          Height = 100,
          Hidden = true,
        },
      },
      Stats =
      {
        new KeyViewerStat
        {
          X = 400,
          Y = 250,
          Width = 200,
          Height = 100,
          Hidden = true,
        },
      },
    };
    Equal(centre, KeyViewerPlacement.Find(tab, View, default, 100, 40, 1));
    tab.Stats[0].Hidden = false;
    Check(KeyViewerPlacement.Find(tab, View, default, 100, 40, 1) != centre, "shown, it is in the way");
    tab.Stats[0].Hidden = true;
    tab.Keys[0].Hidden = false;
    Check(KeyViewerPlacement.Find(tab, View, default, 100, 40, 1) != centre, "a shown key too");
  }

  [Suite("a turned box takes the area it turns through")]
  public static void Turned()
  {
    var centre = new Vector2(450, 280);
    // 300 by 20 turned a quarter is 20 by 300 around its middle: it blocks above and below, not beside.
    var tab = new KeyViewerTab
    {
      Stats =
      {
        new KeyViewerStat
        {
          X = 450 - 100,
          Y = 290 - 10,
          Width = 300,
          Height = 20,
          Rotation = 90,
        },
      },
    };
    Vector2 at = KeyViewerPlacement.Find(tab, View, default, 100, 40, 1);
    Check(at != centre, "the turned box blocks the middle: " + at);
    Check(FreeOfTurned(tab, View, at, 100, 40), "clear of the turned area at " + at);
    var flat = new KeyViewerTab
    {
      Stats =
      {
        new KeyViewerStat
        {
          X = 450 - 100,
          Y = 290 - 10,
          Width = 300,
          Height = 20,
        },
      },
    };
    // A turn of 360 is no turn.
    tab.Stats[0].Rotation = 360;
    Equal(
      KeyViewerPlacement.Find(flat, View, default, 100, 40, 1),
      KeyViewerPlacement.Find(tab, View, default, 100, 40, 1)
    );
    // A turn of 45 degrees still takes the area it spans.
    tab.Stats[0].Rotation = 45;
    Check(
      FreeOfTurned(tab, View, KeyViewerPlacement.Find(tab, View, default, 100, 40, 1), 100, 40),
      "clear of a diagonal box"
    );
  }

  [Suite("every random layout is placed as ElementNote does, and a view a billion wide is not searched out")]
  public static void Random()
  {
    var random = new System.Random(11);
    for (int trial = 0; trial < 300; trial++)
    {
      var tab = new KeyViewerTab();
      int count = random.Next(0, 9);
      for (int i = 0; i < count; i++)
      {
        float x = random.Next(-400, 900),
          y = random.Next(-300, 600),
          w = random.Next(0, 250),
          h = random.Next(0, 150);
        bool hidden = random.Next(5) == 0;
        if (random.Next(2) == 0)
          tab.Keys.Add(
            new KeyViewerKey
            {
              X = x,
              Y = y,
              Width = w,
              Height = h,
              Hidden = hidden,
            }
          );
        else
          tab.Stats.Add(
            new KeyViewerStat
            {
              X = x,
              Y = y,
              Width = w,
              Height = h,
              Hidden = hidden,
            }
          );
      }
      var view = new Rect(random.Next(-600, 200), random.Next(-400, 200), random.Next(0, 1300), random.Next(0, 800));
      Rect covered =
        random.Next(2) == 0
          ? default
          : new Rect(random.Next(-200, 900), random.Next(-200, 500), random.Next(0, 300), random.Next(0, 200));
      float grid = new[] { 1f, 3f, 8f, 20f, .2f }[random.Next(5)];
      float width = random.Next(0, 300),
        height = random.Next(0, 200);
      Vector2 at = KeyViewerPlacement.Find(tab, view, covered, width, height, grid);
      Equal(Reference(tab, view, covered, width, height, grid), at);
    }

    var huge = new Rect(-5e8f, -5e8f, 1e9f, 1e9f);
    var crowded = new KeyViewerTab
    {
      Stats =
      {
        new KeyViewerStat
        {
          X = -50,
          Y = -20,
          Width = 100,
          Height = 40,
        },
      },
    };
    Vector2 near = KeyViewerPlacement.Find(crowded, huge, default, 100, 40, 1);
    Check(Free(crowded, huge, default, near, 100, 40), "free in a huge view: " + near);
    // Nothing free for as far as the search goes: the middle.
    Equal(
      Vector2.zero - new Vector2(50, 20),
      KeyViewerPlacement.Find(
        new KeyViewerTab(),
        new Rect(-1e9f, -1e9f, 2e9f, 2e9f),
        new Rect(-1e9f, -1e9f, 2e9f, 2e9f),
        100,
        40,
        1
      )
    );
  }

  private static KeyViewerTab Stat(KeyViewerVisualKind kind)
  {
    var stat = new KeyViewerStat
    {
      X = 450,
      Y = 280,
      Width = 100,
      Height = 40,
    };
    stat.Visual.Kind = kind;
    return new KeyViewerTab { Stats = { stat } };
  }

  // Whether a box at the place is inside the view with the gap, clear of covered and of every shown box with the gap.
  private static bool Free(KeyViewerTab tab, Rect view, Rect covered, Vector2 at, float width, float height)
  {
    var box = (L: (double)at.x, T: (double)at.y, R: (double)at.x + width, B: (double)at.y + height);
    if (box.L < view.xMin + 10 || box.T < view.yMin + 10 || box.R > view.xMax - 10 || box.B > view.yMax - 10)
      return false;
    foreach (var other in Occupied(tab))
      if (box.L < other.R && box.R > other.L && box.T < other.B && box.B > other.T)
        return false;
    return !(
      covered.width > 0
      && covered.height > 0
      && box.L < covered.xMax
      && box.R > covered.xMin
      && box.T < covered.yMax
      && box.B > covered.yMin
    );
  }

  // As Free for a layout of turned boxes, with a little give for the turn's rounding.
  private static bool FreeOfTurned(KeyViewerTab tab, Rect view, Vector2 at, float width, float height)
  {
    foreach (var other in Occupied(tab))
      if (
        at.x + width > other.L + .001
        && at.x < other.R - .001
        && at.y + height > other.T + .001
        && at.y < other.B - .001
      )
        return false;
    return at.x >= view.xMin + 10 - .001
      && at.y >= view.yMin + 10 - .001
      && at.x + width <= view.xMax - 10 + .001
      && at.y + height <= view.yMax - 10 + .001;
  }

  // The shown boxes, each as the rectangle holding its four turned corners, grown by the gap of 10.
  private static List<(double L, double T, double R, double B)> Occupied(KeyViewerTab tab)
  {
    var boxes = new List<(double, double, double, double)>();
    void Add(float x, float y, float w, float h, float rotation)
    {
      double cx = x + w / 2.0,
        cy = y + h / 2.0,
        turn = rotation * Math.PI / 180;
      double l = double.MaxValue,
        t = double.MaxValue,
        r = double.MinValue,
        b = double.MinValue;
      foreach (
        var (dx, dy) in new[] { (-w / 2.0, -h / 2.0), (w / 2.0, -h / 2.0), (w / 2.0, h / 2.0), (-w / 2.0, h / 2.0) }
      )
      {
        double px = cx + dx * Math.Cos(turn) - dy * Math.Sin(turn),
          py = cy + dx * Math.Sin(turn) + dy * Math.Cos(turn);
        l = Math.Min(l, px);
        r = Math.Max(r, px);
        t = Math.Min(t, py);
        b = Math.Max(b, py);
      }
      boxes.Add((l - 10, t - 10, r + 10, b + 10));
    }
    foreach (KeyViewerKey key in tab?.Keys ?? new List<KeyViewerKey>())
      if (!key.Hidden)
        Add(key.X, key.Y, key.Width, key.Height, key.Rotation);
    foreach (KeyViewerStat stat in tab?.Stats ?? new List<KeyViewerStat>())
      if (!stat.Hidden)
        Add(stat.X, stat.Y, stat.Width, stat.Height, stat.Rotation);
    return boxes;
  }

  // ElementNote's placeNewElement as it is written: every square of every ring is looked at.
  private static Vector2 Reference(KeyViewerTab tab, Rect view, Rect covered, float width, float height, float gridIn)
  {
    double grid = Math.Max(1, Math.Floor(gridIn + .5));
    double ToGrid(double value) => Math.Floor(value / grid + .5) * grid;
    double viewLeft = view.xMin,
      viewTop = view.yMin,
      viewRight = view.xMax,
      viewBottom = view.yMax;
    if (!(viewRight > viewLeft && viewBottom > viewTop))
      return new Vector2((float)ToGrid(view.center.x - width / 2.0), (float)ToGrid(view.center.y - height / 2.0));
    double centreX = ToGrid((viewLeft + viewRight) / 2 - width / 2.0),
      centreY = ToGrid((viewTop + viewBottom) / 2 - height / 2.0);
    var blocked = Occupied(tab);
    if (covered.width > 0 && covered.height > 0)
      blocked.Add((covered.xMin, covered.yMin, covered.xMax, covered.yMax));
    bool Fits(double x, double y)
    {
      if (x < viewLeft + 10 || y < viewTop + 10 || x + width > viewRight - 10 || y + height > viewBottom - 10)
        return false;
      foreach (var other in blocked)
        if (x < other.R && x + width > other.L && y < other.B && y + height > other.T)
          return false;
      return true;
    }
    double step = grid * Math.Max(1, Math.Ceiling(20 / grid));
    int reach = (int)Math.Ceiling(Math.Max(viewRight - viewLeft, viewBottom - viewTop) / 2 / step);
    for (int ring = 0; ring <= reach; ring++)
    {
      bool found = false;
      double bestX = 0,
        bestY = 0,
        bestFar = 0;
      for (int i = -ring; i <= ring; i++)
      for (int j = -ring; j <= ring; j++)
      {
        if (Math.Max(Math.Abs(i), Math.Abs(j)) != ring)
          continue;
        double x = centreX + i * step,
          y = centreY + j * step;
        if (!Fits(x, y))
          continue;
        double far = Math.Sqrt(i * i + j * j);
        if (!found || far < bestFar)
        {
          found = true;
          bestX = x;
          bestY = y;
          bestFar = far;
        }
      }
      if (found)
        return new Vector2((float)bestX, (float)bestY);
    }
    return new Vector2((float)centreX, (float)centreY);
  }
}
