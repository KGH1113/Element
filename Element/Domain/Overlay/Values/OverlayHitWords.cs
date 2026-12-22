namespace Element.Domain.Overlay.Values;

/// <summary>
/// What the value <c>last-hit</c> reads. Saved conditions compare it with these
/// words (<c>{last-hit} = "XPerfect"</c>), so they are data, not texts: the
/// same English in every language.
/// </summary>
internal static class OverlayHitWords
{
  public const string Overload = "Overload";
  public const string TooEarly = "Too Early";
  public const string VeryEarly = "Very Early";
  public const string EarlyPerfect = "Early Perfect";
  public const string PerfectMinus = "Perfect −";
  public const string XPerfect = "XPerfect";
  public const string PerfectPlus = "Perfect +";
  public const string LatePerfect = "Late Perfect";
  public const string VeryLate = "Very Late";
  public const string TooLate = "Too Late";
  public const string Miss = "Miss";
}
