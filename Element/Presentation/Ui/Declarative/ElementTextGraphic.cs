using TMPro;
using UnityEngine;

namespace Element.Presentation.Ui.Declarative;

/// <summary>A TextMesh Pro text of Element's screens: its Korean lines break between words.</summary>
internal sealed class ElementTextGraphic : TextMeshProUGUI
{
  protected override void GenerateTextMesh()
  {
    bool previous = HangulWords.Begin();
    try
    {
      base.GenerateTextMesh();
    }
    finally
    {
      HangulWords.End(previous);
    }
  }

  protected override Vector2 CalculatePreferredValues(
    ref float fontSize,
    Vector2 marginSize,
    bool isTextAutoSizingEnabled,
    TextWrappingModes textWrapMode
  )
  {
    bool previous = HangulWords.Begin();
    try
    {
      return base.CalculatePreferredValues(ref fontSize, marginSize, isTextAutoSizingEnabled, textWrapMode);
    }
    finally
    {
      HangulWords.End(previous);
    }
  }
}
