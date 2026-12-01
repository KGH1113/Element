using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions
{

/// <summary>A function of a family as its key: what it is saved as, what it is called, and turning into it.</summary>
internal sealed class FamilyKey
{
  public FamilyKey(string key, string name, Command become)
  {
    Key = key;
    Name = name;
    Become = become;
  }

  public readonly string Key;

  public readonly string Name;

  public readonly Command Become;
}

}
