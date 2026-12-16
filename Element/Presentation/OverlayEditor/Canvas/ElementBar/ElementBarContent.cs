using System;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Canvas.ElementBar;

/// <summary>An element toolbar's contents: its view model and the view drawn from it.</summary>
internal sealed class ElementBarContent
{
  /// <param name="filled">
  /// Whether the toolbar draws its panel behind the view. A mod's toolbar
  /// draws its own (<c>EditorParts.Bar</c>), or none.
  /// </param>
  /// <param name="closed">Runs once the toolbar no longer shows this content.</param>
  public ElementBarContent(ElementBarViewModel model, View view, bool filled = true, Action closed = null)
  {
    Model = model;
    View = view;
    Filled = filled;
    Closed = closed;
  }

  public ElementBarViewModel Model { get; }

  public View View { get; }

  public bool Filled { get; }

  public Action Closed { get; }
}
