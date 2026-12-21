using System;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;

namespace Element.Domain.KeyViewer;

internal static class KeyViewerLayout
{
  public static KeyViewerTab Resolve(KeyViewerSettings viewers, OverlayKeyViewerSettings selection)
  {
    KeyViewerTab exact = viewers?.Find(selection?.TabId);
    if (exact != null || viewers?.Tabs == null)
      return exact;
    KeyViewerLimb limb =
      selection?.TabId?.StartsWith("foot-", StringComparison.Ordinal) == true
        ? KeyViewerLimb.Foot
        : selection?.Limb ?? KeyViewerLimb.Hand;
    KeyViewerTab first = null;
    foreach (KeyViewerTab tab in viewers.Tabs)
    {
      if (tab == null)
        continue;
      if (tab.Limb == limb)
        return tab;
      first ??= tab;
    }
    return first;
  }

  public static OverlayKeyViewerSettings Select(KeyViewerTab tab, float referenceScale = 0) =>
    new()
    {
      TabId = tab.Id,
      Limb = tab.Limb,
      ReferenceScale = referenceScale,
    };
}
