using System;
using System.IO;
using System.Xml.Serialization;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.KeyViewer;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>
/// A stat's graph: its saved settings (old files read unchanged), the samples it
/// remembers by play time (ring, speed, jumps and seeks), the cut to the
/// box's rounded corners and the mesh it draws.
/// </summary>
internal static class KeyViewerGraphTests
{
  [Suite("a graph has ElementNote's defaults and copies and compares every field")]
  public static void Settings()
  {
    KeyViewerGraph graph = new();
    Check(
      !graph.Bars && graph.ShowAverage && graph.Animated && !graph.LegacyCombined,
      "a line, with the average, moving"
    );
    Equal(1000f, graph.Speed);
    Check(KeyViewerCopy.Same(graph.Color, new Color(134 / 255f, 239 / 255f, 172 / 255f, 1)), "ElementNote's green");
    Check(
      new KeyViewerStat().Graph != null && new KeyViewerStat().Visual.Kind == KeyViewerVisualKind.Statistic,
      "a new stat is a stat with a default graph"
    );

    Action<KeyViewerGraph>[] changes =
    {
      g => g.Animated = false,
      g => g.Bars = true,
      g => g.ShowAverage = false,
      g => g.Speed = 2000,
      g => g.Color = new Color(1, 0, 0, 1),
      g => g.Color = new Color(134 / 255f, 239 / 255f, 172 / 255f, .5f),
    };
    for (int i = 0; i < changes.Length; i++)
    {
      KeyViewerGraph changed = graph.Clone();
      Check(changed.SameAs(graph) && graph.SameAs(changed), "a copy is the same");
      changes[i](changed);
      Check(!changed.SameAs(graph) && !graph.SameAs(changed), "graph change " + i + " is noticed");
      Check(changed.Clone().SameAs(changed) && !ReferenceEquals(changed.Clone(), changed), "a copy stands alone");
    }
    Check(!graph.SameAs(null), "nothing is not a graph");

    KeyViewerStat stat = new() { Kind = KeyViewerStatKind.KpsMax };
    stat.Visual.Kind = KeyViewerVisualKind.Graph;
    stat.Graph.Speed = 3000;
    KeyViewerStat copy = stat.Clone();
    Check(
      copy.SameAs(stat) && copy.Visual.Kind == KeyViewerVisualKind.Graph && copy.Graph.Speed == 3000,
      "a graph box copies its graph and its metric"
    );
    copy.Graph.Bars = true;
    Check(!stat.Graph.Bars && !copy.SameAs(stat), "a box's graph is its own, and a change in it is noticed");

    KeyViewerStat broken = new() { Graph = null };
    Check(
      broken.Clone().Graph != null && broken.Clone().Graph.SameAs(new KeyViewerGraph()),
      "a missing graph copies as the default one"
    );
    Check(new KeyViewerStat { Graph = null }.SameAs(broken), "two missing graphs are the same");
    Check(
      !new KeyViewerStat().SameAs(broken) && !broken.SameAs(new KeyViewerStat()),
      "a missing graph is not a default one"
    );
  }

  [Suite("a graph's speed is kept between 500 and 5000 and shows a sample for every 100")]
  public static void Speeds()
  {
    Equal(1000f, KeyViewerGraph.NormalizeSpeed(0));
    Equal(1000f, KeyViewerGraph.NormalizeSpeed(-5));
    Equal(1000f, KeyViewerGraph.NormalizeSpeed(float.NaN));
    Equal(1000f, KeyViewerGraph.NormalizeSpeed(float.PositiveInfinity));
    Equal(500f, KeyViewerGraph.NormalizeSpeed(10));
    Equal(5000f, KeyViewerGraph.NormalizeSpeed(99999));
    Equal(1235f, KeyViewerGraph.NormalizeSpeed(1234.5f));
    Equal(5, KeyViewerGraphHistory.SamplesFor(500));
    Equal(10, KeyViewerGraphHistory.SamplesFor(1000));
    Equal(11, KeyViewerGraphHistory.SamplesFor(1001));
    Equal(15, KeyViewerGraphHistory.SamplesFor(1500));
    Equal(50, KeyViewerGraphHistory.SamplesFor(5000));
    Equal(50, KeyViewerGraphHistory.SamplesFor(100000));
    Equal(5, KeyViewerGraphHistory.SamplesFor(1));
    Equal(10, KeyViewerGraphHistory.SamplesFor(float.NaN));
    Equal(10, new KeyViewerGraphHistory().Count);
    Equal(26, new KeyViewerGraphHistory(2550).Count);
  }

  [Suite("a stat saves no graph, a graph box saves what is set, and an old combined stat reads its switch")]
  public static void Saving()
  {
    KeyViewerStat plain = new() { Id = "kps", Label = "KPS" };
    Check(!plain.ShouldSerializeGraph(), "a stat's default graph is left out");
    string xml = Xml(plain);
    Check(!xml.Contains("<Graph>"), "a stat adds no graph to the file");
    KeyViewerStat old = (KeyViewerStat)new XmlSerializer(typeof(KeyViewerStat)).Deserialize(new StringReader(xml));
    Check(
      old.Graph != null && old.Graph.SameAs(new KeyViewerGraph()),
      "a stat saved without a graph reads a default one"
    );

    // A stat with graph settings that is not a graph box does not save them.
    KeyViewerStat leftover = new() { Id = "kps" };
    leftover.Graph.Bars = true;
    Check(!leftover.ShouldSerializeGraph() && !Xml(leftover).Contains("<Graph"), "a stat never saves a graph");

    KeyViewerStat partial = (KeyViewerStat)
      new XmlSerializer(typeof(KeyViewerStat)).Deserialize(
        new StringReader("<KeyViewerStat><Id>x</Id><Graph><Enabled>true</Enabled></Graph></KeyViewerStat>")
      );
    Check(
      partial.Graph.LegacyCombined
        && partial.Graph.ShowAverage
        && partial.Graph.Animated
        && partial.Graph.Speed == 1000,
      "an old combined stat reads its switch, and a half-written graph keeps defaults"
    );
    Check(KeyViewerCopy.Same(partial.Graph.Color, KeyViewerGraph.DefaultColor), "and the default color");
    partial.Visual.Kind = KeyViewerVisualKind.Graph;
    partial.Graph.Bars = true;
    var document = new System.Xml.XmlDocument();
    document.LoadXml(Xml(partial));
    Check(
      document.SelectSingleNode("/KeyViewerStat/Graph") != null
        && document.SelectSingleNode("/KeyViewerStat/Graph/Enabled") == null,
      "the old graph switch is never written"
    );
    Check(!new KeyViewerGraph { LegacyCombined = true }.ShouldSerializeLegacyCombined(), "not even when set");

    Action<KeyViewerGraph>[] sets =
    {
      g => g.Animated = false,
      g => g.Bars = true,
      g => g.ShowAverage = false,
      g => g.Speed = 1500,
      g => g.Color = new Color(.1f, .2f, .3f, .4f),
    };
    for (int i = 0; i < sets.Length; i++)
    {
      KeyViewerStat stat = new() { Id = "kps" };
      stat.Visual.Kind = KeyViewerVisualKind.Graph;
      sets[i](stat.Graph);
      Check(stat.ShouldSerializeGraph(), "set " + i + " is saved by a graph box");
      ElementSettings settings = new();
      settings.KeyViewers.Tabs.Add(new KeyViewerTab { Id = "hand", Stats = { stat, plain.Clone() } });
      ElementSettings read = SettingsXml.Clone(settings);
      Check(read.KeyViewers.SameAs(settings.KeyViewers), "set " + i + " comes back whole from a settings file");
      Check(read.KeyViewers.Tabs[0].Stats[0].Graph.SameAs(stat.Graph), "set " + i + " keeps its graph");
      Check(read.KeyViewers.Tabs[0].Stats[0].Visual.Kind == KeyViewerVisualKind.Graph, "and stays a graph box");
      Check(read.KeyViewers.Tabs[0].Stats[1].Graph.SameAs(new KeyViewerGraph()), "the next stat keeps none");
    }

    KeyViewerStat none = new() { Graph = null };
    none.Visual.Kind = KeyViewerVisualKind.Graph;
    Check(!none.ShouldSerializeGraph(), "a missing graph is left out");
    Check(SettingsXml.Clone(none).Graph.SameAs(new KeyViewerGraph()), "and reads as a default one");

    KeyViewerStat full = new() { Kind = KeyViewerStatKind.Total };
    full.Visual.Kind = KeyViewerVisualKind.Graph;
    full.Graph = new KeyViewerGraph
    {
      Animated = false,
      Bars = true,
      ShowAverage = false,
      Speed = 4300,
      Color = Color.red,
    };
    KeyViewerStat roundTrip = SettingsXml.Clone(full);
    Check(
      roundTrip.SameAs(full)
        && roundTrip.Graph.Speed == 4300
        && roundTrip.Graph.Color == Color.red
        && roundTrip.Kind == KeyViewerStatKind.Total,
      "every field comes back"
    );
  }

  [Suite("a graph takes a sample every 50 ms of play time and keeps the newest ones in a ring")]
  public static void Ring()
  {
    KeyViewerGraphHistory history = new(1000);
    Equal(10, history.Count);
    for (int i = 0; i < 10; i++)
      Equal(0f, history[i]);
    Equal(1f, history.Max);
    Equal(0f, history.Average);

    Check(history.Tick(0, 3), "the first number is a sample");
    Equal(3f, history[9]);
    Equal(0f, history[8]);
    Check(!history.Tick(.01, 9) && !history.Tick(.0499, 9), "the rest of the same 50 ms is not");
    Equal(3f, history[9]);
    Check(history.Tick(.05, 4), "the next 50 ms is");
    Equal(4f, history[9]);
    Equal(3f, history[8]);
    Equal(4f, history.Max);
    Equal(4f, history.Average, 0, "3 and 4 average 3.5, which rounds up");

    // An exact multiple of 50 ms belongs to its own sample, not the one before.
    KeyViewerGraphHistory exact = new();
    exact.Tick(0, 1);
    exact.Tick(.15, 2);
    Equal(2f, exact[9]);
    Equal(1f, exact[6]);

    // Ten more samples push the first ones out.
    for (int i = 2; i < 12; i++)
      history.Tick(i * .05, i);
    for (int i = 0; i < 10; i++)
      Equal((float)(i + 2), history[i]);
    Equal(11f, history.Max);

    // Whole numbers; nothing broken reaches the graph.
    KeyViewerGraphHistory odd = new();
    odd.Tick(0, 2.9);
    odd.Tick(.05, -4);
    odd.Tick(.1, double.NaN);
    odd.Tick(.15, double.PositiveInfinity);
    Equal(2f, odd[6]);
    Equal(0f, odd[7]);
    Equal(0f, odd[8]);
    Equal(0f, odd[9]);
    Check(!odd.Tick(double.NaN, 5) && !odd.Tick(double.PositiveInfinity, 5), "a broken time is ignored");
    Equal(2f, odd.Average);

    // The graph's top never drops below 1, and only the samples above zero count in the average.
    KeyViewerGraphHistory quiet = new();
    quiet.Tick(0, 0);
    quiet.Tick(.05, 0);
    Equal(1f, quiet.Max);
    Equal(0f, quiet.Average);
    quiet.Tick(.1, 1);
    quiet.Tick(.15, 2);
    quiet.Tick(.2, 0);
    Equal(2f, quiet.Average, 0, "1 and 2 average 1.5, which rounds up; the zeros stay out");
  }

  [Suite("a graph's samples follow the play time, not the frames, and keep jumps and seeks apart")]
  public static void Time()
  {
    // Slow or fast frames, the same play draws the same graph.
    KeyViewerGraphHistory slow = new(),
      fast = new();
    for (int i = 0; i < 30; i++)
    {
      double value = i % 7;
      slow.Tick(i * .05, value);
      for (int frame = 0; frame < 5; frame++)
        fast.Tick(i * .05 + frame * .008, frame == 0 ? value : 99);
    }
    Check(Same(slow, fast), "the first number in each 50 ms is the sample, however many frames follow");
    Equal(slow.Max, fast.Max);
    Equal(slow.Average, fast.Average);

    // A slow frame misses samples; they hold the last number.
    KeyViewerGraphHistory held = new();
    held.Tick(0, 5);
    held.Tick(.05, 4);
    Check(held.Tick(.2, 7), "a slow frame");
    Equal(7f, held[9]);
    Equal(4f, held[8]);
    Equal(4f, held[7]);
    Equal(4f, held[6]);
    Equal(5f, held[5]);
    Equal(7f, held.Max);
    // 5, 4, 4, 4, 7.
    Equal(5f, held.Average, 0, "held samples count as the samples they stand for");

    // A jump past all it remembers leaves only the new number; what was biggest stays.
    Check(held.Tick(30, 2), "a jump forward");
    Equal(2f, held[9]);
    for (int i = 0; i < 9; i++)
      Equal(0f, held[i]);
    Equal(7f, held.Max);
    Check(held.Tick(30.05, 1), "it goes on from there");
    Equal(2f, held[8]);

    // Exactly as far as it remembers keeps the held numbers; one more empties it.
    KeyViewerGraphHistory edge = new();
    edge.Tick(0, 3);
    edge.Tick(10 * .05, 6);
    Equal(6f, edge[9]);
    Equal(3f, edge[8]);
    Equal(3f, edge[0]);
    KeyViewerGraphHistory past = new();
    past.Tick(0, 3);
    past.Tick(11 * .05, 6);
    Equal(6f, past[9]);
    Equal(0f, past[8]);
    Equal(0f, past[0]);

    // Going back a little is the same moment; going back further is a seek that starts over.
    KeyViewerGraphHistory seek = new();
    for (int i = 0; i < 20; i++)
      seek.Tick(10 + i * .05, 9);
    Equal(9f, seek.Max);
    int version = seek.Version;
    Check(!seek.Tick(10 + 19 * .05 - .04, 1) && !seek.Tick(10 + 18 * .05, 1), "a step back is ignored");
    Equal(version, seek.Version);
    Equal(9f, seek[9]);
    Check(seek.Tick(10 + 10 * .05, 2), "a seek back is a new start");
    Equal(2f, seek[9]);
    for (int i = 0; i < 9; i++)
      Equal(0f, seek[i]);
    Equal(2f, seek.Max, 0, "its biggest number and average start over too");
    Equal(2f, seek.Average);
    Check(seek.Tick(10 + 11 * .05, 3), "and goes on");
    Equal(3f, seek[9]);

    // Time may start anywhere, and a pause is no time passing.
    KeyViewerGraphHistory late = new();
    Check(late.Tick(123.456, 4), "play may start late");
    Equal(4f, late[9]);
    Check(!late.Tick(123.456, 5) && !late.Tick(123.47, 5), "a pause adds nothing");
    Equal(4f, late[9]);
  }

  [Suite("a graph changes speed keeping its newest samples, and starts over on request")]
  public static void Resizing()
  {
    KeyViewerGraphHistory history = new(1000);
    for (int i = 0; i < 10; i++)
      history.Tick(i * .05, i + 1);
    int version = history.Version;
    history.Resize(1000);
    Equal(version, history.Version);

    history.Resize(500);
    Equal(5, history.Count);
    for (int i = 0; i < 5; i++)
      Equal((float)(i + 6), history[i]);
    Check(history.Version != version, "a new length is a change");
    Equal(10f, history.Max);

    history.Resize(1500);
    Equal(15, history.Count);
    for (int i = 0; i < 10; i++)
      Equal(0f, history[i]);
    for (int i = 10; i < 15; i++)
      Equal((float)(i - 4), history[i]);
    Equal(10f, history.Max);

    Check(history.Tick(10 * .05, 11), "it goes on after a resize");
    Equal(11f, history[14]);
    Equal(10f, history[13]);

    history.Resize(float.NaN);
    Equal(10, history.Count);
    Equal(11f, history[9]);

    int before = history.Version;
    history.Reset();
    Check(history.Version != before, "a reset is a change");
    for (int i = 0; i < history.Count; i++)
      Equal(0f, history[i]);
    Equal(1f, history.Max);
    Equal(0f, history.Average);
    Check(history.Tick(500, 6), "play can start anywhere after a reset");
    Equal(6f, history[9]);
  }

  [Suite("a graph keeps playing without allocating")]
  public static void NoAllocation()
  {
    KeyViewerGraphHistory history = new(5000);
    for (int i = 0; i < 2000; i++)
      history.Tick(i * .016, i % 13);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 100000; i++)
      history.Tick(40 + i * .016, i % 17);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "playing allocated " + allocated + " bytes");
  }

  [Suite("a box cuts shapes to its rounded corners and lets the ones in the middle pass")]
  public static void Clipping()
  {
    KeyViewerGraphClip clip = new();
    clip.Set(100, 50, 10);
    Equal(10f, clip.Radius);
    Check(!clip.Touches(20, 20, 80, 30), "the middle");
    Check(!clip.Touches(40, 0, 60, 5), "along an edge between the corners");
    Check(!clip.Touches(0, 10, 5, 40), "down the side between the corners");
    Check(clip.Touches(0, 0, 5, 5), "a corner");
    Check(clip.Touches(95, 45, 100, 50), "the opposite corner");
    Check(clip.Touches(-1, 10, 5, 20), "past the left");
    Check(clip.Touches(10, 10, 20, 51), "past the bottom");
    Check(clip.Touches(10, 10, 101, 20), "past the right");

    Vector2[] result = new Vector2[KeyViewerGraphClip.Capacity];
    Vector2[] huge = { new(-500, -500), new(500, -500), new(500, 500), new(-500, 500) };
    int count = clip.Cut(huge, 4, result);
    float area = Area(result, count);
    Check(area > 4900 && area < 4915, "everything is cut to the rounded box: area " + area);
    for (int i = 0; i < count; i++)
      Check(Inside(result[i], 100, 50, 10), "the cut shape stays inside at " + result[i]);

    Vector2[] inside = { new(20, 20), new(40, 20), new(30, 30) };
    count = clip.Cut(inside, 3, result);
    Equal(3, count);
    Equal(100f, Area(result, count), .01f, "a shape inside is as it was");

    Vector2[] outside = { new(200, 0), new(300, 0), new(250, 40) };
    Equal(0, clip.Cut(outside, 3, result));
    Vector2[] cornerOnly = { new(0, 0), new(2, 0), new(0, 2) };
    Equal(0, clip.Cut(cornerOnly, 3, result));
    Vector2[] corner = { new(0, 0), new(10, 0), new(0, 10) };
    count = clip.Cut(corner, 3, result);
    Check(count >= 3 && Area(result, count) < 50 && Area(result, count) > 0, "the rounded corner takes its bite");
    Equal(0, clip.Cut(inside, 2, result));

    Throws<ArgumentException>(
      () => clip.Cut(new Vector2[KeyViewerGraphClip.MaxShape + 1], KeyViewerGraphClip.MaxShape + 1, result),
      "a shape too big for the cut"
    );

    clip.Set(100, 50, 0);
    Check(!clip.Touches(0, 0, 100, 50) && clip.Touches(-.1f, 0, 100, 50), "a plain box only cuts past its sides");
    Vector2[] square = { new(-10, -10), new(60, -10), new(60, 60), new(-10, 60) };
    count = clip.Cut(square, 4, result);
    Equal(4, count);
    Equal(60f * 50, Area(result, count), .01f, "cut to a plain box");

    clip.Set(20, 10, 100);
    Equal(5f, clip.Radius);
    clip.Set(-5, 10, 4);
    Equal(0f, clip.Width);
    Equal(0, clip.Cut(huge, 4, result));
  }

  [Suite("a line graph fills, strokes and dashes the average, newest on the right, inside its box")]
  public static void Line()
  {
    KeyViewerGraphHistory history = Filled(0, 2, 4, 0, 8, 8, 4, 2, 0, 1);
    Equal(8f, history.Max);
    Equal(4f, history.Average);
    KeyViewerGraphMesh mesh = new();
    Rect box = new(0, 0, 100, 50);
    mesh.Build(history, box, 0, false, true, Color.white);
    Check(mesh.Positions.Count > 0 && mesh.Positions.Count == mesh.Colors.Count, "a vertex has a color");
    Check(mesh.Triangles.Count > 0 && mesh.Triangles.Count % 3 == 0, "triangles");
    foreach (int index in mesh.Triangles)
      Check(index >= 0 && index < mesh.Positions.Count, "every triangle points at a vertex");
    foreach (Vector3 p in mesh.Positions)
      Check(p.x >= -.001f && p.x <= 100.001f && p.y >= -.001f && p.y <= 50.001f && p.z == 0, "inside the box at " + p);

    // 25 dashes of 2 along the 100, each a 1-high box on the line a half of the way up, at half opacity.
    Equal(25 * 4, Count(mesh, color => color.a == 128, p => Near(p.y, 24.5f, .001f) || Near(p.y, 25.5f, .001f)));
    // The fill is a faint wash under the line, the stroke reaches full opacity at the newest end.
    byte top = 0;
    byte faint = 255;
    foreach (Color32 color in mesh.Colors)
    {
      top = (byte)Math.Max(top, color.a);
      if (color.a > 0 && color.a < faint)
        faint = color.a;
    }
    Check(top >= 250, "the line is opaque at its newest end: " + top);
    Check(faint <= 14, "the fill starts at 5%: " + faint);
    Check(AllWhite(mesh), "the graph's color is every vertex's color");

    mesh.Build(history, box, 0, false, false, Color.white);
    Equal(0, Count(mesh, color => color.a == 128, p => Near(p.y, 24.5f, .001f) || Near(p.y, 25.5f, .001f)));

    // Only the newest number is above zero: the fill begins at the second-newest sample.
    history = Filled(0, 0, 0, 0, 0, 0, 0, 0, 0, 5);
    mesh.Build(history, box, 0, false, false, Color.white);
    float least = float.MaxValue,
      highest = 0;
    for (int i = 0; i < mesh.Positions.Count; i++)
    {
      if (mesh.Colors[i].a <= 40)
        least = Mathf.Min(least, mesh.Positions[i].x);
      highest = Mathf.Max(highest, mesh.Positions[i].y);
    }
    // The step starts a hair under the box (a zero sits at 101%), so its cut edge is a little to the right.
    Equal(100f * 8 / 9, least, .2f, "the fill left of the last step is nothing");
    Equal(50f, highest, .001f, "the biggest number is the top of the box");

    // Nothing but zeros draws no fill and no line: only the dashed average lies along the bottom.
    mesh.Build(Filled(0, 0, 0, 0, 0, 0, 0, 0, 0, 0), box, 0, false, false, Color.white);
    Equal(0, mesh.Positions.Count);
    mesh.Build(Filled(0, 0, 0, 0, 0, 0, 0, 0, 0, 0), box, 0, false, true, Color.white);
    Check(mesh.Positions.Count > 0, "the average still shows");
    foreach (Color32 color in mesh.Colors)
      Equal((byte)128, color.a);
  }

  [Suite("a bar graph draws rounded bars with gaps, fading in across the bars it draws")]
  public static void Bars()
  {
    KeyViewerGraphHistory history = Filled(0, 2, 4, 0, 8, 8, 4, 2, 0, 1);
    KeyViewerGraphMesh mesh = new();
    Rect box = new(0, 0, 100, 50);
    mesh.Build(history, box, 0, true, true, Color.white);
    // Seven bars of eight corners; the average is a line graph's.
    Equal(7 * 8, mesh.Positions.Count);
    float bottom = float.MaxValue,
      top = 0,
      left = float.MaxValue,
      right = 0;
    byte least = 255,
      most = 0;
    for (int i = 0; i < mesh.Positions.Count; i++)
    {
      Vector3 p = mesh.Positions[i];
      bottom = Mathf.Min(bottom, p.y);
      top = Mathf.Max(top, p.y);
      left = Mathf.Min(left, p.x);
      right = Mathf.Max(right, p.x);
      least = (byte)Math.Min(least, mesh.Colors[i].a);
      most = (byte)Math.Max(most, mesh.Colors[i].a);
    }
    Equal(0f, bottom, .001f, "bars stand on the bottom");
    Equal(50f, top, .001f, "the biggest number is as tall as the box");
    // Ten bars and nine 1-wide gaps in 100: 9.1 each. The first bar drawn is the second sample's.
    Equal(10.1f, left, .001f, "a zero draws no bar");
    Equal(100f, right, .01f, "the last bar ends at the right");
    Check(least >= 76 && least <= 78, "the first bar drawn is at 30%: " + least);
    Check(most >= 254, "the last is opaque: " + most);

    // Half of the biggest number is half as tall; a tall bar's top is flat between its rounded corners.
    KeyViewerGraphHistory one = Filled(0, 0, 0, 0, 0, 0, 0, 0, 4, 8);
    mesh.Build(one, box, 0, true, false, Color.white);
    Equal(16, mesh.Positions.Count);
    float shortTop = 0;
    for (int i = 0; i < 8; i++)
      shortTop = Mathf.Max(shortTop, mesh.Positions[i].y);
    Equal(25f, shortTop, .001f, "half of the biggest number is half as tall");
    int corners = 0;
    for (int i = 8; i < 16; i++)
      if (Near(mesh.Positions[i].y, 50f, .001f))
        corners++;
    Equal(2, corners, 0, "a tall bar's top is flat between its rounded corners");

    mesh.Build(Filled(0, 0, 0, 0, 0, 0, 0, 0, 0, 0), box, 0, true, true, Color.white);
    Equal(0, mesh.Positions.Count);
    // Too narrow for ten bars with their gaps.
    mesh.Build(history, new Rect(0, 0, 9, 50), 0, true, true, Color.white);
    Equal(0, mesh.Positions.Count);
  }

  [Suite("a graph is cut to the styled box, wherever its rect sits, and draws nothing without a size or color")]
  public static void Placing()
  {
    KeyViewerGraphHistory history = Filled(3, 9, 2, 8, 8, 1, 6, 9, 9, 9);
    KeyViewerGraphMesh mesh = new();
    foreach (bool bars in new[] { false, true })
    foreach (float radius in new[] { 0f, 6f, 15f, 100f })
    {
      Rect box = new(-50, -25, 100, 50);
      mesh.Build(history, box, radius, bars, true, new Color(.2f, .6f, .4f, .8f));
      float r = Mathf.Min(radius, 25);
      Check(mesh.Positions.Count > 0, "something is drawn");
      foreach (Vector3 p in mesh.Positions)
        Check(
          Inside(new Vector2(p.x - box.xMin, box.yMax - p.y), 100, 50, r),
          (bars ? "bars" : "line") + " at radius " + radius + " spills at " + p
        );
      foreach (Color32 color in mesh.Colors)
      {
        Check(color.r == 51 && color.g == 153 && color.b == 102, "the color");
        Check(color.a <= 204, "the color's own opacity is a top");
      }
    }

    mesh.Build(history, new Rect(0, 0, 100, 50), 0, false, true, Color.clear);
    Equal(0, mesh.Positions.Count);
    mesh.Build(history, new Rect(0, 0, 0, 50), 0, false, true, Color.white);
    Equal(0, mesh.Positions.Count);
    mesh.Build(history, new Rect(0, 0, 100, 0), 0, true, true, Color.white);
    Equal(0, mesh.Positions.Count);
    mesh.Build(null, new Rect(0, 0, 100, 50), 0, true, true, Color.white);
    Equal(0, mesh.Positions.Count);
    mesh.Build(new KeyViewerGraphHistory(), new Rect(0, 0, 100, 50), 0, true, true, Color.white);
    Equal(0, mesh.Positions.Count);
  }

  [Suite("a graph draws the same every time and builds without allocating")]
  public static void Building()
  {
    KeyViewerGraphHistory history = Filled(3, 9, 2, 8, 8, 1, 6, 9, 9, 9);
    KeyViewerGraphMesh a = new(),
      b = new();
    Rect box = new(0, 0, 160, 70);
    foreach (bool bars in new[] { false, true })
    {
      a.Build(history, box, 12, bars, true, Color.green);
      b.Build(Filled(3, 9, 2, 8, 8, 1, 6, 9, 9, 9), box, 12, bars, true, Color.green);
      Check(a.Positions.Count == b.Positions.Count && a.Triangles.Count == b.Triangles.Count, "the same shapes");
      for (int i = 0; i < a.Positions.Count; i++)
        Check(a.Positions[i] == b.Positions[i] && a.Colors[i].Equals(b.Colors[i]), "the same vertex " + i);
      for (int i = 0; i < a.Triangles.Count; i++)
        Equal(a.Triangles[i], b.Triangles[i]);
    }

    KeyViewerGraphHistory big = new(5000);
    for (int i = 0; i < 80; i++)
      big.Tick(i * .05, (i * 7) % 11);
    foreach (bool bars in new[] { false, true })
    {
      a.Build(big, box, 12, bars, true, Color.white);
      long before = GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 200; i++)
        a.Build(big, box, 12, bars, true, Color.white);
      long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
      Check(allocated == 0, (bars ? "bars" : "line") + " allocated " + allocated + " bytes building");
      Check(a.Positions.Count < KeyViewerGraphMesh.MaxVertices, "a long graph fits one mesh");
    }
  }

  [Suite("a new sample glides in over 150 ms with a cubic ease-out, then stays")]
  public static void Gliding()
  {
    KeyViewerGraphHistory history = new(1000);
    KeyViewerGraphMotion motion = new(history);
    Equal(10, motion.Count);
    Check(!motion.Moving, "a new graph is at rest");

    history.Tick(0, 8);
    Check(motion.Retarget(0), "a sample that differs sets it off, and the top has moved");
    Check(motion.Moving, "gliding");
    Equal(0f, motion[9], 0, "it begins where it was drawn");
    Equal(8f, motion.Max, 0, "the top is the history's and does not glide");
    Equal(8f, motion.Average, 0, "nor does the average");

    Check(motion.Advance(.075), "halfway in time");
    Equal(8 * .875f, motion[9], 1e-4f, "cubic ease-out: 1 - (1 - .5)^3");
    Check(motion.Advance(.1125), "three quarters of the way");
    Equal(8 * (1 - .25f * .25f * .25f), motion[9], 1e-4f, "1 - (1 - .75)^3");
    Equal(0f, motion[8], 0, "the others stay");
    Check(motion.Advance(.15), "the end of the move");
    Equal(8f, motion[9], 0, "exactly there");
    Check(!motion.Moving, "and at rest");
    for (int i = 0; i < 100; i++)
      Check(!motion.Advance(.2 + i * .05), "nothing changes once it has arrived");
    Equal(8f, motion[9], 0, "still there");

    // A late first look still arrives exactly.
    KeyViewerGraphHistory late = new(1000);
    KeyViewerGraphMotion lateMotion = new(late);
    late.Tick(0, 3);
    lateMotion.Retarget(0);
    Check(lateMotion.Advance(5) && lateMotion[9] == 3 && !lateMotion.Moving, "a long wait is simply there");
  }

  [Suite("a sample that comes in mid-glide sets off from what is drawn, without a jump")]
  public static void Interrupting()
  {
    KeyViewerGraphHistory history = new(1000);
    KeyViewerGraphMotion motion = new(history);
    history.Tick(0, 8);
    motion.Retarget(0);
    motion.Advance(.05);
    float drawn = motion[9];
    Equal(8 * (1 - (2f / 3) * (2f / 3) * (2f / 3)), drawn, 1e-4f, "a third of the way in");

    history.Tick(.05, 4);
    motion.Retarget(.05);
    Equal(0f, motion[8], 0, "the numbers keep what was drawn, place for place");
    Equal(drawn, motion[9], 1e-6f, "nothing jumps when the next sample comes in");
    Check(motion.Moving, "gliding again");

    float before = motion[8];
    motion.Advance(.1);
    Check(motion[8] > before && motion[8] < 8, "the older one goes on to its number");
    motion.Advance(.2);
    Equal(8f, motion[8], 0, "it arrives");
    Equal(4f, motion[9], 0, "and so does the newest");
    Check(!motion.Moving, "at rest");

    // Interrupted again and again, a new sample never moves what is drawn.
    KeyViewerGraphHistory busy = new(1000);
    KeyViewerGraphMotion busyMotion = new(busy);
    float[] drawnBefore = new float[busyMotion.Count];
    for (int tick = 0; tick < 60; tick++)
    {
      double now = tick * .05;
      for (int i = 0; i < drawnBefore.Length; i++)
        drawnBefore[i] = busyMotion[i];
      busy.Tick(now, tick % 2 == 0 ? 9 : 1);
      busyMotion.Retarget(now);
      for (int i = 0; i < drawnBefore.Length; i++)
        Equal(drawnBefore[i], busyMotion[i], 0, "tick " + tick + " leaves place " + i + " as drawn");
      for (double step = 0; step < .05; step += 1 / 144.0)
        busyMotion.Advance(now + step);
    }
  }

  [Suite("a move takes at most 60 steps a second however fast the frames come, and none when nothing changes")]
  public static void Ceiling()
  {
    KeyViewerGraphHistory history = new(1000);
    KeyViewerGraphMotion motion = new(history);
    history.Tick(0, 8);
    motion.Retarget(0);
    Check(!motion.Advance(.005) && motion[9] == 0, "too soon");
    Check(!motion.Advance(.0166) && motion[9] == 0, "still under a 60th of a second");
    Check(motion.Advance(.0167), "a 60th of a second on");

    int steps = 0;
    for (int ms = 17; ms <= 400; ms++)
      if (motion.Advance(ms / 1000.0))
        steps++;
    Check(steps <= 10, "a move is about nine steps and an arrival: " + steps);
    Check(steps >= 8, "and not fewer: " + steps);
    Equal(8f, motion[9], 0, "arrived");

    // Nothing to glide to: no step, no change, nothing to redraw.
    KeyViewerGraphHistory idle = new(1000);
    KeyViewerGraphMotion quiet = new(idle);
    for (int i = 0; i < 40; i++)
    {
      Check(idle.Tick(i * .05, 0), "a sample");
      Check(!quiet.Retarget(i * .05), "of nothing new: nothing to redraw");
      Check(!quiet.Moving && !quiet.Advance(i * .05 + .1), "and nothing to glide");
    }
    idle.Tick(2, 5);
    Check(quiet.Retarget(2), "a new number is a change");
  }

  [Suite("a seek, a reset or a new length shows at once; broken or backward time does no harm")]
  public static void Snapping()
  {
    KeyViewerGraphHistory history = new(1000);
    KeyViewerGraphMotion motion = new(history);
    int resets = history.Resets;
    for (int i = 0; i < 10; i++)
    {
      history.Tick(10 + i * .05, i + 1);
      motion.Retarget(10 + i * .05);
      motion.Advance(10 + i * .05 + .2);
    }
    Equal(10f, motion[9], 0, "arrived");
    Equal(resets, history.Resets);

    // A seek back empties the history: the drawing follows at once, with no glide from the old.
    history.Tick(5, 2);
    Check(history.Resets == resets + 1, "a seek back is a reset");
    Check(motion.Snap(), "snapped");
    Check(!motion.Moving, "no glide");
    for (int i = 0; i < 9; i++)
      Equal(0f, motion[i], 0, "emptied");
    Equal(2f, motion[9], 0, "and the new sample is there");
    Equal(2f, motion.Max, 0, "the top starts over");
    Check(!motion.Snap(), "snapping again changes nothing");

    history.Reset();
    Check(history.Resets == resets + 2, "a reset counts");
    Check(motion.Snap() && motion[9] == 0 && motion.Max == 1, "a reset draws the empty graph");

    // Broken time does nothing; time going back a little carries on from the drawing.
    history.Tick(20, 6);
    motion.Retarget(20);
    Check(
      !motion.Retarget(double.NaN) && !motion.Advance(double.NaN) && !motion.Advance(double.PositiveInfinity),
      "broken time"
    );
    Check(motion.Moving, "the move is still there");
    motion.Advance(20.1);
    float drawn = motion[9];
    Check(drawn > 0 && drawn < 6, "part way");
    Check(!motion.Advance(19.9), "time went back: nothing jumps");
    Equal(drawn, motion[9], 0, "and it stays where it was");
    Check(motion.Advance(20.2), "then carries on from there");
    Check(motion[9] > drawn, "forward");
    motion.Advance(20.4);
    Equal(6f, motion[9], 0, "and arrives");

    // A new length: the look is kept, nearest place to place, and it glides to the new numbers.
    KeyViewerGraphHistory ten = new(1000);
    KeyViewerGraphMotion shown = new(ten);
    for (int i = 0; i < 10; i++)
      ten.Tick(i * .05, i + 1);
    shown.Retarget(.45);
    shown.Advance(1);
    ten.Resize(500);
    Check(shown.Retarget(1), "a new length is a change");
    Equal(5, shown.Count);
    Equal(1f, shown[0], 0, "the old first");
    Equal(3f, shown[1], 0, "nearest of the old");
    Equal(6f, shown[2], 0, "nearest of the old");
    Equal(8f, shown[3], 0, "nearest of the old");
    Equal(10f, shown[4], 0, "the old last");
    Check(shown.Moving, "gliding to the new numbers");
    shown.Advance(1.15);
    for (int i = 0; i < 5; i++)
      Equal((float)(i + 6), shown[i], 0, "the newest five");
    ten.Resize(1500);
    Check(shown.Snap() && shown.Count == 15, "snapped to a longer one");
    for (int i = 0; i < 15; i++)
      Equal(ten[i], shown[i], 0, "as the history has it");
  }

  [Suite("the glide is the same for the same play, and builds the same mesh as the history once it has arrived")]
  public static void Replaying()
  {
    static float[] Run(double[] frames)
    {
      KeyViewerGraphHistory history = new(1000);
      KeyViewerGraphMotion motion = new(history);
      foreach (double now in frames)
      {
        if (history.Tick(now, Math.Floor(now * 7) % 5))
          motion.Retarget(now);
        motion.Advance(now);
      }
      float[] result = new float[motion.Count];
      for (int i = 0; i < result.Length; i++)
        result[i] = motion[i];
      return result;
    }
    double[] sixty = new double[120];
    for (int i = 0; i < sixty.Length; i++)
      sixty[i] = i / 60.0;
    float[] a = Run(sixty);
    float[] b = Run(sixty);
    for (int i = 0; i < a.Length; i++)
      Equal(a[i], b[i], 0, "the same play, the same drawing");

    KeyViewerGraphHistory history = Filled(0, 2, 4, 0, 8, 8, 4, 2, 0, 1);
    KeyViewerGraphMotion motion = new(history);
    KeyViewerGraphMesh fromHistory = new(),
      fromMotion = new();
    Rect box = new(0, 0, 100, 50);
    motion.Retarget(1);
    motion.Advance(2);
    fromHistory.Build(history, box, 6, false, true, Color.white);
    fromMotion.Build(motion, box, 6, false, true, Color.white);
    Check(
      fromHistory.Positions.Count == fromMotion.Positions.Count && fromHistory.Positions.Count > 0,
      "the same shapes"
    );
    for (int i = 0; i < fromHistory.Positions.Count; i++)
      Check(fromHistory.Positions[i] == fromMotion.Positions[i], "the same vertex " + i);
    fromHistory.Build(history, box, 6, true, true, Color.white);
    fromMotion.Build(motion, box, 6, true, true, Color.white);
    Equal(fromHistory.Positions.Count, fromMotion.Positions.Count);
  }

  [Suite("gliding allocates nothing")]
  public static void GlidingNoAllocation()
  {
    KeyViewerGraphHistory history = new(5000);
    KeyViewerGraphMotion motion = new(history);
    KeyViewerGraphMesh mesh = new();
    Rect box = new(0, 0, 160, 70);
    double now = 0;
    void Frame()
    {
      now += 1 / 144.0;
      if (history.Tick(now, Math.Floor(now * 20) % 9))
        motion.Retarget(now);
      if (motion.Advance(now))
        mesh.Build(motion, box, 12, false, true, Color.white);
    }
    for (int i = 0; i < 3000; i++)
      Frame();
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 50000; i++)
      Frame();
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "gliding allocated " + allocated + " bytes");
  }

  [Suite("a graph covers the screen where its mesh is opaque enough, as notes do, and nowhere else")]
  public static void Covering()
  {
    KeyViewerGraphMesh mesh = new();
    Rect box = new(0, 0, 100, 50);
    mesh.Build(Filled(0, 2, 4, 0, 8, 8, 4, 2, 0, 1), box, 0, false, false, Color.white);
    ViewerCoverRuns runs = new();
    runs.Reset(0, 0, 100, 50);
    ViewerDrawingCover.Trace(mesh, Matrix4x4.identity, 50, runs);
    Check(runs.Count > 0, "the fill and the line cover something");
    Check(Covered(runs, 50, 45), "under the line");
    Check(Covered(runs, 45, 30), "inside the fill");
    Check(!Covered(runs, 5, 10), "above the line the box shows through");

    // Placed lower on the screen, it covers there.
    runs.Reset(0, 0, 100, 80);
    ViewerDrawingCover.Trace(mesh, Matrix4x4.Translate(new Vector3(0, -20, 0)), 80, runs);
    Check(Covered(runs, 50, 65), "moved down by 20");
    Check(!Covered(runs, 50, 40), "and no longer where it was");

    // Faint enough to be see-through is no cover: the cut is the notes' (8 of 255).
    mesh.Build(Filled(0, 2, 4, 0, 8, 8, 4, 2, 0, 1), box, 0, false, false, new Color(1, 1, 1, .02f));
    runs.Reset(0, 0, 100, 50);
    ViewerDrawingCover.Trace(mesh, Matrix4x4.identity, 50, runs);
    Equal(0, runs.Count);

    // A graph that has nothing to draw covers nothing, and tracing allocates nothing once warm.
    mesh.Build(Filled(0, 0, 0, 0, 0, 0, 0, 0, 0, 0), box, 0, false, false, Color.white);
    runs.Reset(0, 0, 100, 50);
    ViewerDrawingCover.Trace(mesh, Matrix4x4.identity, 50, runs);
    Equal(0, runs.Count);

    mesh.Build(Filled(0, 2, 4, 0, 8, 8, 4, 2, 0, 1), box, 12, true, true, Color.white);
    for (int i = 0; i < 200; i++)
    {
      runs.Reset(0, 0, 100, 50);
      ViewerDrawingCover.Trace(mesh, Matrix4x4.identity, 50, runs);
    }
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 2000; i++)
    {
      runs.Reset(0, 0, 100, 50);
      ViewerDrawingCover.Trace(mesh, Matrix4x4.identity, 50, runs);
    }
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "tracing allocated " + allocated + " bytes");
  }

  private static bool Covered(ViewerCoverRuns runs, int x, int y)
  {
    for (int i = 0; i < runs.Count; i++)
    {
      runs.Run(i, out int row, out int start, out int end);
      if (row == y && x >= start && x < end)
        return true;
    }
    return false;
  }

  private static string Xml(KeyViewerStat stat)
  {
    using StringWriter writer = new();
    new XmlSerializer(typeof(KeyViewerStat)).Serialize(writer, stat);
    return writer.ToString();
  }

  // A graph that has been given the numbers 50 ms apart, the last one the newest.
  private static KeyViewerGraphHistory Filled(params double[] values)
  {
    KeyViewerGraphHistory history = new(values.Length * 100);
    for (int i = 0; i < values.Length; i++)
      history.Tick(i * .05, values[i]);
    return history;
  }

  private static bool Same(KeyViewerGraphHistory a, KeyViewerGraphHistory b)
  {
    if (a.Count != b.Count)
      return false;
    for (int i = 0; i < a.Count; i++)
      if (a[i] != b[i])
        return false;
    return true;
  }

  private static int Count(KeyViewerGraphMesh mesh, Func<Color32, bool> color, Func<Vector3, bool> place)
  {
    int count = 0;
    for (int i = 0; i < mesh.Positions.Count; i++)
      if (color(mesh.Colors[i]) && place(mesh.Positions[i]))
        count++;
    return count;
  }

  private static bool AllWhite(KeyViewerGraphMesh mesh)
  {
    foreach (Color32 color in mesh.Colors)
      if (color.r != 255 || color.g != 255 || color.b != 255)
        return false;
    return true;
  }

  // Shoelace: the shape's area whichever way round it goes.
  private static float Area(Vector2[] shape, int count)
  {
    float sum = 0;
    for (int i = 0; i < count; i++)
    {
      Vector2 a = shape[i],
        b = shape[(i + 1) % count];
      sum += a.x * b.y - b.x * a.y;
    }
    return Math.Abs(sum) * .5f;
  }

  // Whether a point lies in a width by height box with corners of the radius (y down from its top left).
  private static bool Inside(Vector2 point, float width, float height, float radius)
  {
    float x = Mathf.Clamp(point.x, radius, width - radius);
    float y = Mathf.Clamp(point.y, radius, height - radius);
    return point.x >= -.001f
      && point.y >= -.001f
      && point.x <= width + .001f
      && point.y <= height + .001f
      && (point - new Vector2(x, y)).magnitude <= radius + .001f;
  }
}
