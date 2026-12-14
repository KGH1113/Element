namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>A condition carried by its number, to run in another place among its storage's.</summary>
internal sealed class StorageRuleDrag
{
  public StorageRuleDrag(string storage, int rule)
  {
    Storage = storage;
    Rule = rule;
  }

  public readonly string Storage;
  public readonly int Rule;
}
