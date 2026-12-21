using System;
using System.ComponentModel;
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

  /// <summary>Layout units per viewer pixel at 100%. Zero means an older placement.</summary>
  [DefaultValue(0f)]
  public float ReferenceScale;

  public OverlayKeyViewerSettings Clone() =>
    new()
    {
      TabId = TabId ?? string.Empty,
      Limb = Limb,
      ReferenceScale = ReferenceScale,
    };

  public bool SameAs(OverlayKeyViewerSettings other) =>
    other != null
    && Limb == other.Limb
    && ReferenceScale == other.ReferenceScale
    && (TabId ?? string.Empty) == (other.TabId ?? string.Empty);
}
