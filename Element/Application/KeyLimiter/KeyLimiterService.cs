using System;
using System.Collections.Generic;
using System.Threading;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyLimiter;
using Element.Domain.KeyViewer;

namespace Element.Application.KeyLimiter;

internal sealed class KeyLimiterService
{
  private readonly IKeyLimiterKeyResolver _keys;

  public KeyLimiterService(IKeyLimiterKeyResolver keys) => _keys = keys;

  private volatile KeyLimiterSnapshot _viewers;
  public KeyLimiterSnapshot ForGame => _viewers ?? KeyLimiterSnapshot.Disabled;

  public void SetViewers(KeyViewerSettings viewers, List<OverlayLayoutSettings> layouts)
  {
    List<string> names = null;
    foreach (OverlayLayoutSettings layout in layouts)
    {
      if (layout == null || !layout.Enabled || layout.TemplateId != OverlayElementKinds.KeyViewer)
        continue;
      names ??= new();
      KeyViewerTab tab = KeyViewerLayout.Resolve(viewers, layout.KeyViewer);
      if (tab == null)
        continue;
      foreach (KeyViewerKey key in tab.Keys)
      {
        if (key.LimiterExcluded || string.IsNullOrWhiteSpace(key.Binding))
          continue;
        if (key.Binding.Length == 1)
          names.Add(key.Binding);
        else
          names.AddRange(key.Binding.Split('+', '|'));
      }
    }
    if (names == null)
    {
      _viewers = null;
      return;
    }
    KeyLimiterKeySelection keys = _keys.Resolve(names.ToArray(), true);
    _viewers = new KeyLimiterSnapshot(
      keys.Supported.Length > 0,
      keys.Supported,
      keys.Unsupported,
      keys.AllowedKeys,
      keys.AllowedAsyncKeys
    );
  }
}
