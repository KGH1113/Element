using System;
using System.Linq.Expressions;
using ElementKit;
using ElementUI;

namespace Element.Presentation.Overlay.Mods;

/// <summary>Draws the parts mods' bodies use (<see cref="Painting"/>) the way Element's own elements look.</summary>
internal sealed class ModOverlayParts : IOverlayParts
{
  public View Fill(ElementUI.Shape shape, Expression<Func<Paint>> paint) => new ModPaintFillView(shape, paint);
}
