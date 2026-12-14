using ElementUI;
using UnityEngine;

namespace ElementKit.Hosting;

/// <summary>
/// What every element is drawn in that players pick for Element as a whole:
/// the highlight color. Element sets it on the main thread when it changes;
/// views that read it follow.
/// </summary>
internal sealed class KitTheme : Observable
{
  private Color _highlight = new(1f, .62f, .26f);

  public static readonly KitTheme Current = new();

  private KitTheme() { }

  public Color Highlight
  {
    get
    {
      Reading();
      return _highlight;
    }
  }

  /// <summary>Element's highlight color now; readers follow only when it changed.</summary>
  public void SetHighlight(Color highlight)
  {
    if (_highlight == highlight)
      return;
    _highlight = highlight;
    Changed();
  }
}
