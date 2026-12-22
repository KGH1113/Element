using System;
using System.Linq.Expressions;
using Element.Presentation.Overlay.Fonts;
using ElementKit;
using ElementUI;
using TMPro;

namespace Element.Presentation.Overlay.Mods;

/// <summary>Draws the parts mods' bodies use (<see cref="Painting"/>) the way Element's own elements look.</summary>
internal sealed class ModOverlayParts : IOverlayParts
{
  public View Fill(ElementUI.Shape shape, Expression<Func<Paint>> paint) => new ModPaintFillView(shape, paint);

  public View TextOutline(View view, Expression<Func<Paint>> color, Expression<Func<float>> width)
  {
    var value = Expression.Call(typeof(ModTextOutline), nameof(ModTextOutline.Resolve), null, color.Body, width.Body);
    return view.Configure<TMP_Text, OverlayTextShadow>(
      Expression.Lambda<Func<OverlayTextShadow>>(value),
      ModTextOutline.Draw
    );
  }
}
