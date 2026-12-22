namespace Element.Domain.Overlay.Values;

/// <summary>A name given from outside Element, by a mod or the player, in both languages.</summary>
internal sealed class OverlayGivenName
{
  public OverlayGivenName(string korean, string english)
  {
    Korean = korean ?? string.Empty;
    English = english ?? string.Empty;
  }

  public readonly string Korean;
  public readonly string English;
}
