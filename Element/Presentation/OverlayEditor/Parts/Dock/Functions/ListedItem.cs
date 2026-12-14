namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>One item of a list as 포함 and 개수 show it: its place, how a text writes it, and whether 포함 finds it.</summary>
internal sealed class ListedItem
{
  public ListedItem(int index, string text, bool hit)
  {
    Index = index;
    Text = text;
    Hit = hit;
  }

  public readonly int Index;
  public readonly string Text;
  public readonly bool Hit;
}
