using ElementUI;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>The toolbar's opener, for the pickers inside it; null elsewhere.</summary>
internal static class ModToolOpener
{
  public static readonly EnvironmentKey<IModToolOpener> Key = new(null);
}
