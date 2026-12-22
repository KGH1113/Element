using System;
using System.Linq.Expressions;
using System.Reflection;
using ElementKit.Hosting;
using ElementUI;
using UnityEngine;

namespace ElementKit;

/// <summary>
/// ElementUI views painted with a <see cref="Paint"/>, the way Element's own
/// elements are: one color, the player's highlight color (following it when
/// they pick another), or a gradient across a shape. Bring them in with
/// <c>using ElementKit;</c>; they read like ElementUI's own
/// <c>Fill</c> and <c>Foreground</c>.
/// </summary>
/// <example>
/// <code>
/// RoundedRectangle(14).Fill(() =&gt; e.Settings.Background)
/// Text(() =&gt; e.Settings.Title).Foreground(() =&gt; e.Settings.TitleColor)
/// </code>
/// </example>
public static class Painting
{
  private static readonly MethodInfo SolidMethod = typeof(Painting).GetMethod(nameof(Solid));

  /// <summary>
  /// <paramref name="shape"/> filled with the paint <paramref name="paint"/>
  /// reads, gradients drawn across it, edges kept smooth at any size.
  /// </summary>
  public static View Fill(this Shape shape, Expression<Func<Paint>> paint) =>
    Parts.Fill(shape, paint ?? throw new ArgumentNullException(nameof(paint)));

  /// <summary>
  /// Every text and icon inside in the paint <paramref name="paint"/> reads, as
  /// one color: the highlight worked out, a gradient's first color.
  /// </summary>
  public static View Foreground(this View view, Expression<Func<Paint>> paint)
  {
    if (paint == null)
      throw new ArgumentNullException(nameof(paint));
    Expression color = Expression.Convert(Expression.Call(SolidMethod, paint.Body), typeof(UiColor));
    return view.Foreground(Expression.Lambda<Func<UiColor>>(color, paint.Parameters));
  }

  /// <summary>
  /// Adds a crisp edge to a single Text. Width is a percentage of glyph size,
  /// from 0 (normal overlay text) to 5. The paint supplies one solid color.
  /// </summary>
  public static View TextOutline(this View view, Expression<Func<Paint>> color, Expression<Func<float>> width) =>
    Parts.TextOutline(
      view ?? throw new ArgumentNullException(nameof(view)),
      color ?? throw new ArgumentNullException(nameof(color)),
      width ?? throw new ArgumentNullException(nameof(width))
    );

  /// <summary>
  /// <paramref name="paint"/> as one color: the player's highlight color worked
  /// out, a gradient's first color. Reading it in an expression follows the highlight.
  /// </summary>
  [Pure]
  public static Color Solid(Paint paint) => paint == null ? Color.white : paint.ToColor(KitTheme.Current.Highlight);

  // Element draws the parts; it sets this when it starts.
  internal static IOverlayParts Host { get; set; }

  private static IOverlayParts Parts =>
    Host ?? throw new InvalidOperationException("Element draws painted shapes; they show only in an element's Body.");
}

/// <summary>Draws <see cref="Painting"/>; only Element implements it.</summary>
internal interface IOverlayParts
{
  View Fill(Shape shape, Expression<Func<Paint>> paint);
  View TextOutline(View view, Expression<Func<Paint>> color, Expression<Func<float>> width);
}
