using System;
using System.Collections.Generic;

namespace Element.Configuration.Overlay;

[Serializable]
[CopiedInPlace]
public sealed class OverlayTextSettings
{
  public List<OverlayTextRun> Runs = new();

  // 그림자 of all its letters. Settings saved before texts had one keep the
  // shadow every text had: this default.
  public OverlayShadowSettings Shadow = OverlayShadowSettings.ForText();

  public OverlayTextSettings Clone()
  {
    OverlayTextSettings copy = new() { Shadow = (Shadow ?? OverlayShadowSettings.ForText()).Clone() };
    if (Runs != null)
      foreach (OverlayTextRun run in Runs)
        if (run != null)
          copy.Runs.Add(run.Clone());
    return copy;
  }

  public bool SameAs(OverlayTextSettings other)
  {
    if (other == null || !(Shadow?.SameAs(other.Shadow) ?? other.Shadow == null))
      return false;
    int count = Runs?.Count ?? 0;
    if (count != (other.Runs?.Count ?? 0))
      return false;
    for (int i = 0; i < count; i++)
      if (!(Runs[i]?.SameAs(other.Runs[i]) ?? other.Runs[i] == null))
        return false;
    return true;
  }
}
