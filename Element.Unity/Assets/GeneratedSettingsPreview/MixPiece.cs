using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

/// <summary>One even piece of a mix's bar: where it stands, and its color.</summary>
internal sealed class MixPiece
{
  public MixPiece(int index, UiColor color)
  {
    Index = index;
    Color = color;
  }

  public readonly int Index;

  public readonly UiColor Color;
}

}
