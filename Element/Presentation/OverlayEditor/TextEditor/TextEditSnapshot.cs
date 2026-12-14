using Element.Configuration.Overlay;
using Element.Domain.Overlay.Text;

namespace Element.Presentation.OverlayEditor.TextEditor;

/// <summary>A text editor's undo step: the text, its shadow and where the caret and selection were.</summary>
internal readonly struct TextEditSnapshot
{
  public readonly OverlayTextDocument Document;
  public readonly int Caret;
  public readonly int Anchor;
  public readonly OverlayShadowSettings Shadow;

  public TextEditSnapshot(OverlayTextDocument document, int caret, int anchor, OverlayShadowSettings shadow)
  {
    Document = document;
    Caret = caret;
    Anchor = anchor;
    Shadow = shadow;
  }
}
