using System;

namespace Element.Configuration.Overlay;

// A key viewer element (TemplateId OverlayElementKinds.KeyViewer): which of
// ElementSettings.KeyViewers.Tabs it shows. The keys themselves live there,
// so every element showing the same viewer shows the same keys.
[Serializable]
[CopiedInPlace]
public sealed class OverlayKeyViewerSettings
{
  public string TabId = string.Empty;

  public OverlayKeyViewerSettings Clone() => new() { TabId = TabId ?? string.Empty };

  public bool SameAs(OverlayKeyViewerSettings other) =>
    other != null && (TabId ?? string.Empty) == (other.TabId ?? string.Empty);
}
