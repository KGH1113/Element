using System;
using Element.Configuration.KeyViewer;

namespace Element.Configuration.Overlay;

// A key viewer element (TemplateId OverlayElementKinds.KeyViewer): which of
// ElementSettings.KeyViewers.Tabs it shows. The keys themselves live there,
// so every element showing the same viewer shows the same keys.
[Serializable]
[CopiedInPlace]
public sealed class OverlayKeyViewerSettings
{
  public string TabId = string.Empty;

  /// <summary>Which group to fall back to if a custom tab is deleted.</summary>
  public KeyViewerLimb Limb;

  public OverlayKeyViewerSettings Clone() => new() { TabId = TabId ?? string.Empty, Limb = Limb };

  public bool SameAs(OverlayKeyViewerSettings other) =>
    other != null && Limb == other.Limb && (TabId ?? string.Empty) == (other.TabId ?? string.Empty);
}
