using Element.Domain.Overlay.Values;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// The judgment just made, by the name its count goes by ("Pure Perfect",
/// "Perfect −", "Miss"), so a condition can compare it with words.
/// </summary>
internal sealed class HitValues
{
  private readonly OverlayValues _values;

  public HitValues(OverlayValues values) => _values = values;

  public void Register(HitMargin hit)
  {
    OverlayValueId? judgment = hit switch
    {
      HitMargin.FailOverload => OverlayValueId.Overload,
      HitMargin.TooEarly => OverlayValueId.TooEarly,
      HitMargin.VeryEarly => OverlayValueId.VeryEarly,
      HitMargin.EarlyPerfect => OverlayValueId.EarlyPerfect,
      HitMargin.PerfectMinus => OverlayValueId.PerfectEarly,
      HitMargin.XPerfect or HitMargin.Auto => OverlayValueId.PurePerfect,
      HitMargin.PerfectPlus => OverlayValueId.PerfectLate,
      HitMargin.LatePerfect => OverlayValueId.LatePerfect,
      HitMargin.VeryLate => OverlayValueId.VeryLate,
      HitMargin.TooLate => OverlayValueId.TooLate,
      HitMargin.FailMiss => OverlayValueId.Miss,
      _ => null,
    };
    if (judgment.HasValue)
      _values.Set(OverlayValueId.LastHit, OverlayValueCatalog.Get(judgment.Value).EnglishName);
  }

  /// <summary>A level starts again: no judgment has been made yet.</summary>
  public void Clear() => _values.Clear(OverlayValueId.LastHit);
}
