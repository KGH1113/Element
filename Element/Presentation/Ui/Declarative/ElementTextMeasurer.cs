using ElementUI;

namespace Element.Presentation.Ui.Declarative;

/// <summary>ElementUI's text measurer, measuring Korean with breaks between words as <see cref="ElementTextGraphic"/> draws it.</summary>
internal sealed class ElementTextMeasurer : ITextMeasurer
{
  private readonly ITextMeasurer _inner;

  public ElementTextMeasurer(ITextMeasurer inner) => _inner = inner;

  public Size Measure(string text, in TextStyle style, float maxWidth)
  {
    bool previous = HangulWords.Begin();
    try
    {
      return _inner.Measure(text, in style, maxWidth);
    }
    finally
    {
      HangulWords.End(previous);
    }
  }

  public Size Measure(char[] chars, int length, in TextStyle style, float maxWidth)
  {
    bool previous = HangulWords.Begin();
    try
    {
      return _inner.Measure(chars, length, in style, maxWidth);
    }
    finally
    {
      HangulWords.End(previous);
    }
  }
}
