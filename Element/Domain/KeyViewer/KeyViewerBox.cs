using System;
using Element.Configuration.KeyViewer;
using Element.Domain.Layout;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>A viewer box in canvas coordinates. Positive angles turn clockwise around its center, with Y down.</summary>
internal readonly struct KeyViewerBox
{
  public readonly LayoutBounds Local;
  public readonly float Angle;
  private readonly float _cos,
    _sin;

  public KeyViewerBox(LayoutBounds local, float angle)
  {
    Local = local;
    Angle = float.IsNaN(angle) || float.IsInfinity(angle) ? 0 : angle % 360;
    (_cos, _sin) = Angle switch
    {
      0 => (1f, 0f),
      90 or -270 => (0f, 1f),
      180 or -180 => (-1f, 0f),
      270 or -90 => (0f, -1f),
      _ => ((float)Math.Cos(Angle * Math.PI / 180), (float)Math.Sin(Angle * Math.PI / 180)),
    };
  }

  public static KeyViewerBox Of(KeyViewerKey key) => new(KeyViewerLayoutEdit.BoundsOf(key), key.Rotation);

  public static KeyViewerBox Of(KeyViewerStat box) => new(KeyViewerLayoutEdit.BoundsOf(box), box.Rotation);

  public Rect Rect => new(Local.X, Local.Y, Local.Width, Local.Height);

  public LayoutBounds Bounds
  {
    get
    {
      if (Angle == 0)
        return Local;
      float w = Math.Abs(_cos) * Local.Width + Math.Abs(_sin) * Local.Height;
      float h = Math.Abs(_sin) * Local.Width + Math.Abs(_cos) * Local.Height;
      return new LayoutBounds(Local.X + (Local.Width - w) / 2, Local.Y + (Local.Height - h) / 2, w, h);
    }
  }

  // Stretch the center in canvas space, then project the scaled axes back onto
  // the original rotation. A quarter turn swaps width and height. At an oblique
  // angle the projection preserves a rectangular box without introducing shear.
  public LayoutBounds ScaleInGroup(LayoutBounds from, LayoutBounds to, float x, float y)
  {
    float horizontal = _cos * _cos,
      vertical = _sin * _sin;
    float width = Math.Max(KeyViewerSnap.MinimumSize, Local.Width * (horizontal * x + vertical * y));
    float height = Math.Max(KeyViewerSnap.MinimumSize, Local.Height * (vertical * x + horizontal * y));
    Vector2 center = Rect.center;
    return new LayoutBounds(
      to.X + (center.x - from.X) * x - width / 2,
      to.Y + (center.y - from.Y) * y - height / 2,
      width,
      height
    );
  }

  public KeyViewerBox Project(Vector2 pan, float zoom) =>
    new(
      new LayoutBounds(pan.x + Local.X * zoom, pan.y + Local.Y * zoom, Local.Width * zoom, Local.Height * zoom),
      Angle
    );

  public Vector2 Rotate(Vector2 point)
  {
    if (Angle == 0)
      return point;
    Vector2 center = Rect.center;
    Vector2 delta = point - center;
    return center + new Vector2(delta.x * _cos - delta.y * _sin, delta.x * _sin + delta.y * _cos);
  }

  public Vector2 LocalDelta(Vector2 delta) =>
    Angle == 0 ? delta : new Vector2(delta.x * _cos + delta.y * _sin, delta.y * _cos - delta.x * _sin);

  public Vector2 LocalPoint(Vector2 point) => Angle == 0 ? point : Rect.center + LocalDelta(point - Rect.center);

  public bool Contains(Vector2 point)
  {
    Vector2 p = LocalPoint(point);
    return p.x >= Local.X && p.y >= Local.Y && p.x <= Local.Right && p.y <= Local.Bottom;
  }

  /// <summary>Test both pairs of separating axes so the empty corners of a rotated box never count.</summary>
  public bool Touches(Rect area)
  {
    LayoutBounds b = Bounds;
    if (area.xMax <= b.X || area.xMin >= b.Right || area.yMax <= b.Y || area.yMin >= b.Bottom)
      return false;
    if (Angle == 0)
      return true;
    Vector2 offset = LocalDelta(area.center - Rect.center);
    float w = area.width * Math.Abs(_cos) + area.height * Math.Abs(_sin);
    float h = area.height * Math.Abs(_cos) + area.width * Math.Abs(_sin);
    return 2 * Math.Abs(offset.x) < w + Local.Width && 2 * Math.Abs(offset.y) < h + Local.Height;
  }

  // A resize was measured along the box's own axes. Turn the movement of the
  // center back into canvas units, so the edge opposite the handle stays put.
  public LayoutBounds Resized(LayoutBounds local)
  {
    if (Angle == 0)
      return local;
    Vector2 middle = Rotate(new Vector2(local.X + local.Width / 2, local.Y + local.Height / 2));
    return new LayoutBounds(middle.x - local.Width / 2, middle.y - local.Height / 2, local.Width, local.Height);
  }
}
