using System;
using System.Collections.Generic;
using System.Threading;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyLimiter;
using Element.Domain.KeyViewer;

namespace Element.Application.KeyLimiter;

internal sealed class KeyLimiterService : IKeyLimiterProfileApplier
{
  private readonly object _updateGate = new();
  private readonly IKeyLimiterKeyResolver _keys;

  public KeyLimiterService(IKeyLimiterKeyResolver keys) => _keys = keys;

  private KeyLimiterSnapshot _current = KeyLimiterSnapshot.Disabled;

  public KeyLimiterSnapshot Current => Volatile.Read(ref _current);

  private KeyLimiterSnapshot _viewers;

  // ElementNote keeps its session while the placed viewers take precedence.
  public KeyLimiterSnapshot ForGame => _viewers ?? Current;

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
      "element",
      "Element",
      null,
      0,
      keys.Supported,
      keys.Unsupported,
      keys.AllowedKeys,
      keys.AllowedAsyncKeys
    );
  }

  public KeyLimiterApplyResult Apply(KeyLimiterUpdate request)
  {
    lock (_updateGate)
    {
      KeyLimiterSnapshot current = Current;
      if (string.Equals(current.SessionId, request.SessionId, StringComparison.Ordinal))
      {
        if (request.Revision == current.Revision)
          return KeyLimiterApplyResult.From(current, false, "duplicate");
        if (request.Revision < current.Revision)
          return KeyLimiterApplyResult.From(current, false, "stale_revision");
      }

      KeyLimiterKeySelection selected = _keys.Resolve(request.Keys, request.Enabled);
      bool enabled = request.Enabled && selected.Supported.Length > 0;
      KeyLimiterSnapshot next = new(
        enabled,
        request.Profile.Id,
        request.Profile.Name,
        request.SessionId,
        request.Revision,
        selected.Supported,
        selected.Unsupported,
        selected.AllowedKeys,
        selected.AllowedAsyncKeys
      );
      Volatile.Write(ref _current, next);
      return KeyLimiterApplyResult.From(next, true, "applied");
    }
  }

  public void Clear()
  {
    lock (_updateGate)
      Volatile.Write(ref _current, KeyLimiterSnapshot.Disabled);
  }
}
