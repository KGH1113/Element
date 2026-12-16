using System.Collections.Generic;
using System.Linq;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>
/// The key viewer editor canvas's sums: snapping to boxes, spacing, sizes and
/// the grid, resizing with and without the shape, several boxes at once,
/// pasting, ordering, and arrow presses that undo together.
/// </summary>
internal static class KeyViewerCanvasEditTests
{
  [Suite("key viewer canvas: snapping, resizing, pasting, ordering and nudges that undo as one")]
  public static void Run()
  {
    MoveSnaps();
    ResizeSnaps();
    ResizeKeepsShape();
    GroupResize();
    MixedArrange();
    PasteAndDelete();
    Ordering();
    NudgesMerge();
  }

  private static readonly List<LayoutBounds> Others = new() { new(100, 100, 60, 60), new(200, 100, 60, 60) };

  private static void MixedArrange()
  {
    var tab = new KeyViewerTab();
    tab.Keys.Add(
      new KeyViewerKey
      {
        X = 100,
        Y = 60,
        Width = 20,
        Height = 30,
      }
    );
    tab.Keys.Add(
      new KeyViewerKey
      {
        X = 0,
        Y = 0,
        Width = 10,
        Height = 20,
      }
    );
    tab.Keys.Add(new KeyViewerKey { X = 1, Y = 2 });
    tab.Stats.Add(
      new KeyViewerStat
      {
        X = 31,
        Y = 50,
        Width = 30,
        Height = 15,
      }
    );
    var keys = new[] { 0, 1 };
    var stats = new[] { 0 };
    bool Arrange(LayoutAlignment? a, bool horizontal = false) =>
      KeyViewerLayoutEdit.Arrange(tab, keys, stats, a, horizontal);
    Check(Arrange(null, true), "equal gaps across keys and a stat in selection-independent order");
    Equal(40f, tab.Stats[0].X);
    Equal(50f, tab.Stats[0].Y);
    Check(Arrange(null), "distribute vertically");
    Equal(32.5f, tab.Stats[0].Y);
    Check(Arrange(LayoutAlignment.Middle), "align centers");
    Equal(37.5f, tab.Stats[0].Y);
    Check(Arrange(LayoutAlignment.Right), "align right");
    Equal(90f, tab.Stats[0].X);
    Equal(110f, tab.Keys[1].X);
    Check(!Arrange(LayoutAlignment.Right), "no step for an unchanged arrangement");
    Equal(1f, tab.Keys[2].X);
    Equal(2f, tab.Keys[2].Y);
  }

  private static void MoveSnaps()
  {
    // Within 5 of another box's left edge: it lines up and the guide shows there.
    LayoutBounds moved = KeyViewerSnap.Move(
      new(103, 300, 60, 60),
      Others,
      5,
      5,
      out float x,
      out float y,
      out _,
      out _
    );
    Check(moved.X == 100 && x == 100, "edges line up: " + moved.X + " guide " + x);
    Check(float.IsNaN(y) && moved.Y == 300, "the other axis falls on the grid");
    // Middles line up too.
    moved = KeyViewerSnap.Move(new(400, 117, 30, 30), Others, 5, 5, out _, out y, out _, out _);
    Check(moved.Y == 115 && y == 130, "middles line up: " + moved.Y);
    // Far from everything: the grid, whole numbers.
    moved = KeyViewerSnap.Move(new(412.4f, 513.6f, 60, 60), Others, 5, 5, out x, out y, out _, out _);
    Check(
      moved.X == 410 && moved.Y == 515 && float.IsNaN(x) && float.IsNaN(y),
      "free boxes land on the grid: " + moved.X + "," + moved.Y
    );
    moved = KeyViewerSnap.Move(new(412.4f, 513.6f, 60, 60), Others, -1, 0, out x, out _, out _, out _);
    Check(moved.X == 412 && moved.Y == 514 && float.IsNaN(x), "without snapping only whole numbers");
    // The same gap as between the two boxes, on the right of the row.
    moved = KeyViewerSnap.Move(
      new(297, 100, 60, 60),
      Others,
      5,
      5,
      out x,
      out _,
      out LayoutSpacingGuide spacing,
      out _
    );
    Check(moved.X == 300 && spacing.Visible, "equal spacing continues a row: " + moved.X);
  }

  private static void ResizeSnaps()
  {
    LayoutBounds start = new(100, 300, 60, 60);
    LayoutBounds resized = KeyViewerSnap.Resize(
      start,
      LayoutHandle.Right,
      98,
      0,
      false,
      Others,
      5,
      5,
      out float x,
      out _,
      out _,
      out _
    );
    Check(resized.Right == 260 && x == 260, "a dragged edge meets another's edge: " + resized.Right);
    resized = KeyViewerSnap.Resize(
      new(500, 300, 40, 40),
      LayoutHandle.Right,
      22,
      0,
      false,
      Others,
      5,
      5,
      out x,
      out _,
      out bool sameWidth,
      out _
    );
    Check(resized.Width == 60 && sameWidth && float.IsNaN(x), "or another's size: " + resized.Width);
    resized = KeyViewerSnap.Resize(
      new(500, 300, 40, 40),
      LayoutHandle.BottomLeft,
      13,
      31,
      false,
      Others,
      5,
      5,
      out _,
      out _,
      out _,
      out _
    );
    Check(
      resized.X == 515 && resized.Right == 540 && resized.Bottom == 370,
      "a corner moves its two edges onto the grid: " + resized.X + "," + resized.Bottom
    );
    resized = KeyViewerSnap.Resize(
      new(500, 300, 40, 40),
      LayoutHandle.Left,
      100,
      0,
      false,
      Others,
      5,
      5,
      out _,
      out _,
      out _,
      out _
    );
    Check(
      resized.Width == KeyViewerSnap.MinimumSize && resized.Right == 540,
      "never under 10, the other side staying put"
    );
  }

  private static void ResizeKeepsShape()
  {
    LayoutBounds start = new(0, 0, 100, 50);
    LayoutBounds resized = KeyViewerSnap.Resize(
      start,
      LayoutHandle.BottomRight,
      50,
      25,
      true,
      Others,
      5,
      5,
      out _,
      out _,
      out _,
      out _
    );
    Check(
      resized.Width == 150 && resized.Height == 75 && resized.X == 0 && resized.Y == 0,
      "Shift keeps the shape from the far corner: " + resized.Width + "×" + resized.Height
    );
    resized = KeyViewerSnap.Resize(start, LayoutHandle.Right, 100, 0, true, Others, 5, 5, out _, out _, out _, out _);
    Check(
      resized.Width == 200 && resized.Height == 100 && resized.Y == -25,
      "from a side it grows around its middle: " + resized.Y
    );
    resized = KeyViewerSnap.Resize(start, LayoutHandle.TopLeft, 95, 0, true, Others, 5, 5, out _, out _, out _, out _);
    Check(
      resized.Height >= KeyViewerSnap.MinimumSize && resized.Right == 100 && resized.Bottom == 50,
      "and stops at the smallest size"
    );
  }

  private static void GroupResize()
  {
    KeyViewerTab tab = KeyViewerFirstRun.Tabs()[4]; // 4K: four keys in a row
    List<int> keys = new() { 0, 1, 2, 3 };
    List<LayoutBounds> starts = new();
    KeyViewerLayoutEdit.Starts(tab, keys, null, starts);
    Check(KeyViewerLayoutEdit.BoundsOf(tab, keys, null, out LayoutBounds from), "a group has bounds");
    Check(from.X == 422 && from.Width == 278 && from.Height == 65, "the row's bounds: " + from.X + " " + from.Width);
    LayoutBounds to = new(from.X, from.Y, from.Width * 2, from.Height);
    KeyViewerLayoutEdit.Place(tab, keys, null, starts, from, to);
    Check(
      tab.Keys[1].X == 422 + 142 && tab.Keys[1].Width == 130 && tab.Keys[3].X + tab.Keys[3].Width == to.Right,
      "a group stretches together: " + tab.Keys[1].X
    );
    KeyViewerLayoutEdit.Place(
      tab,
      keys,
      null,
      starts,
      from,
      new LayoutBounds(from.X + 10, from.Y - 5, from.Width, from.Height)
    );
    Check(tab.Keys[0].X == 432 && tab.Keys[0].Y == 158 && tab.Keys[0].Width == 65, "and moves together");
  }

  private static void PasteAndDelete()
  {
    KeyViewerTab tab = KeyViewerFirstRun.Tabs()[4];
    KeyViewerClipboard clip = KeyViewerLayoutEdit.Copy(tab, new List<int> { 2, 0 }, null);
    Check(clip.Keys.Count == 2 && clip.Keys[0].Binding == "2", "copies keep the drawing order");
    List<int> keys = new(),
      stats = new();
    KeyViewerLayoutEdit.Paste(tab, clip, keys, stats);
    Check(tab.Keys.Count == 6 && keys.SequenceEqual(new[] { 4, 5 }), "pasted keys go on top and are picked");
    Check(tab.Keys[4].X == tab.Keys[0].X + 20 && tab.Keys[4].Y == tab.Keys[0].Y + 20, "20 px down and right");
    Check(tab.Keys[4].Id != tab.Keys[0].Id && tab.Keys[4].Id.Length > 0, "with ids of their own");
    KeyViewerLayoutEdit.Paste(tab, clip, keys, stats);
    Check(tab.Keys[6].X == tab.Keys[0].X + 40, "pasting again lands 20 px further");
    clip.Keys[0].X = -1000;
    Check(tab.Keys[6].X != -1000, "a paste is a copy");
    KeyViewerLayoutEdit.Delete(tab, new List<int> { 4, 5, 6, 7 }, null);
    Check(tab.Keys.Count == 4, "deleting takes them away");
  }

  private static void Ordering()
  {
    KeyViewerTab tab = KeyViewerFirstRun.Tabs()[4];
    tab.Stats.Clear();
    List<int> moved = new();
    Check(KeyViewerOrder.Move(tab, new List<int> { 0 }, null, true, moved, new()), "] steps forward");
    Check(tab.Keys[1].Binding == "2" && moved.SequenceEqual(new[] { 1 }), "the key and its pick move up one");
    Check(
      KeyViewerOrder.Move(tab, new List<int> { 1 }, null, false, moved, new()) && tab.Keys[0].Binding == "2",
      "[ steps back"
    );
    Check(!KeyViewerOrder.Move(tab, new List<int> { 0 }, null, false, moved, new()), "nothing goes behind the back");
    Check(
      !KeyViewerOrder.Move(tab, new List<int> { 2, 3 }, null, true, moved, new())
        && moved.SequenceEqual(new[] { 2, 3 }),
      "nor past the front"
    );
  }

  // Arrow presses within half a second of each other are one undo step.
  private static void NudgesMerge()
  {
    ElementSettings settings = new() { KeyViewers = KeyViewerFirstRun.Settings() };
    KeyViewerSession session = new(settings, KeyViewerFirstRun.HandTab, _ => { });
    List<int> keys = new() { 0 };
    float start = session.Tab.Keys[0].X;
    for (int i = 0; i < 4; i++)
    {
      KeyViewerLayoutEdit.Nudge(session.Tab, keys, null, 1, 0);
      session.Edited(KeyViewerCanvasPanel.NudgeStep, 10 + i * .2f);
    }
    KeyViewerLayoutEdit.Nudge(session.Tab, keys, null, 1, 0);
    session.Edited(KeyViewerCanvasPanel.NudgeStep, 12);
    Check(session.Tab.Keys[0].X == start + 5, "five nudges moved five pixels");
    Check(session.Move(false) && session.Tab.Keys[0].X == start + 4, "the nudge after a pause is its own step");
    Check(session.Move(false) && session.Tab.Keys[0].X == start, "the quick ones undo together");
  }
}
