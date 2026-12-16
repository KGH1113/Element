using System;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

internal static class KeyViewerBoxTests
{
  [Suite("a group scales rotated boxes on their own axes and moves preserve imported dimensions")]
  public static void GroupScale()
  {
    var area = new LayoutBounds(0, 0, 200, 200);
    var target = new LayoutBounds(10, 20, 400, 200);
    var raw = new LayoutBounds(25, 40, 100, 20);
    var mapped = KeyViewerLayoutEdit.Map(raw, area, target, -90);
    Equal(100f, mapped.Width);
    Equal(40f, mapped.Height);
    Equal(110f, mapped.X);
    Equal(50f, mapped.Y);
    mapped = KeyViewerLayoutEdit.Map(raw, area, target, 45);
    Check(Math.Abs(mapped.Width - 150) < .001f && Math.Abs(mapped.Height - 30) < .001f, "no shear");
    raw = new LayoutBounds(.5f, 10.75f, 63.5f, 19.75f);
    mapped = KeyViewerLayoutEdit.Map(raw, area, new LayoutBounds(10, -20, 200, 200), 31);
    Equal(10.5f, mapped.X);
    Equal(-9.25f, mapped.Y);
    Equal(raw.Width, mapped.Width);
    Equal(raw.Height, mapped.Height);
  }

  [Suite("viewer hit tests follow rotated keys and readouts, leaving empty corners unpicked")]
  public static void Hit()
  {
    var key = new KeyViewerKey
    {
      X = -50,
      Y = -10,
      Width = 100,
      Height = 20,
      Rotation = 45,
    };
    var box = KeyViewerBox.Of(key);
    Check(box.Contains(new Vector2(30, 30)) && !box.Contains(new Vector2(30, -30)), "hit the diagonal only");
    Check(box.Touches(new Rect(30, 30, 5, 5)), "marquee crosses the diagonal");
    Check(!box.Touches(new Rect(30, -35, 5, 5)), "marquee misses the empty corner");
    Check(box.Touches(new Rect(-4, -60, 8, 120)), "a thin strip across the diagonal with all corners outside");
    var stat = new KeyViewerStat
    {
      X = -50,
      Y = -10,
      Width = 100,
      Height = 20,
      Rotation = -90,
    };
    box = KeyViewerBox.Of(stat);
    Equal(-10f, box.Bounds.X);
    Equal(-50f, box.Bounds.Y);
    Equal(20f, box.Bounds.Width);
    Equal(100f, box.Bounds.Height);
    Check(!box.Touches(new Rect(10, 4, 6, 4)), "a shared edge is not an overlap");
    var tab = new KeyViewerTab { Keys = { key }, Stats = { stat } };
    Check(KeyViewerLayoutEdit.BoundsOf(tab, new[] { 0 }, new[] { 0 }, out var bounds, true), "mixed selection");
    Equal(-50f, bounds.Y);
    Equal(100f, bounds.Height);
    Equal(60f * (float)Math.Sqrt(2), bounds.Width, .001f, "both projected edges are in view");
  }

  [Suite("rotated resize anchors the far edge, cancellation restores fractional values exactly")]
  public static void Resize()
  {
    var raw = new LayoutBounds(33.25f, -105.5f, 71.75f, 38.5f);
    var restored = KeyViewerLayoutEdit.Map(raw, raw, raw);
    Equal(raw.X, restored.X);
    Equal(raw.Y, restored.Y);
    Equal(raw.Width, restored.Width);
    Equal(raw.Height, restored.Height);
    for (int angle = -360; angle <= 360; angle += 5)
    {
      var box = new KeyViewerBox(raw, angle);
      var right = new Vector2(raw.Right, raw.Y + raw.Height / 2);
      Check(Vector2.Distance(box.LocalPoint(box.Rotate(right)), right) < .001f, "pointer round trip");
      var resized = box.Resized(new LayoutBounds(raw.X, raw.Y, raw.Width + 19, raw.Height));
      var after = new KeyViewerBox(resized, angle);
      var fixedEdge = box.Rotate(new Vector2(raw.X, raw.Y));
      var newEdge = after.Rotate(new Vector2(resized.X, resized.Y));
      Check(Vector2.Distance(fixedEdge, newEdge) < .001f, "fixed corner at " + angle);
    }
  }
}
