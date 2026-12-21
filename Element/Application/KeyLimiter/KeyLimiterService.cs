using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyLimiter;
using Element.Domain.KeyViewer;

namespace Element.Application.KeyLimiter;

internal sealed class KeyLimiterService
{
  private readonly IKeyLimiterKeyResolver _keys;
  private readonly Func<bool> _enabled;

  public KeyLimiterService(IKeyLimiterKeyResolver keys, Func<bool> enabled)
  {
    _keys = keys;
    _enabled = enabled;
  }

  private volatile KeyLimiterSnapshot _viewers;

  public bool HasViewerKeys => _viewers?.Enabled == true;

  // A General toggle doesn't rebuild the canvas. Keep the last committed viewer
  // keys ready, including any tab changes made while the limiter was off.
  public KeyLimiterSnapshot ForGame => _enabled() && HasViewerKeys ? _viewers : KeyLimiterSnapshot.Disabled;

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
