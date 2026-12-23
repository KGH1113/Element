namespace Element.Application.Attempts;

/// <summary>The best progress the overlay shows.</summary>
internal interface IBestSource
{
  /// <summary>0 to 1, or null when it is not known, such as for a run replayed without it.</summary>
  float? Read();
}
