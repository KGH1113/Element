using System.Collections.Generic;

namespace Element.Application.Input;

/// <summary>A key subscriber that can say which keys it listens for, so the keys held can be checked against them.</summary>
internal interface IOverlayKeyBindings
{
  /// <summary>Adds the name of every key it listens for to <paramref name="target"/>, which is never cleared.</summary>
  void CollectBindings(ISet<string> target);
}
