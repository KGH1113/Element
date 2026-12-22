using System;
using System.Collections.Generic;
using Element.Configuration;
using Element.Presentation.Localization;
using ElementKit;

namespace Element.Bootstrap.Composition;

/// <summary>Captures live settings on application, never from XML or from an editor draft.</summary>
internal static partial class SettingsSnapshot
{
  public static CurrentElement Capture(
    ElementSettings settings,
    bool automaticUpdates,
    bool limiting,
    CurrentElement previous
  )
  {
    var view = Read(settings, previous?.Settings, automaticUpdates);
    string name = string.Empty;
    foreach (var profile in settings.Profiles)
      if (profile != null && profile.Id == settings.ActiveProfileId)
      {
        name = profile.ShownName(Strings.Profiles.DefaultName);
        break;
      }
    var active = previous?.Profile;
    if (active == null || active.Id != settings.ActiveProfileId || active.Name != name)
      active = new CurrentProfile(settings.ActiveProfileId, name);
    if (
      previous != null
      && previous.Settings == view
      && previous.Profile == active
      && previous.KeyLimiter.Active == limiting
    )
      return previous;
    return new CurrentElement(active, new KeyLimiterState(limiting)) { Settings = view };
  }

  private static bool Same<T>(T a, T b) => EqualityComparer<T>.Default.Equals(a, b);

  private static IReadOnlyList<TView> CopyList<T, TView>(
    List<T> values,
    IReadOnlyList<TView> previous,
    Func<T, TView, TView> read
  )
  {
    int count = values?.Count ?? 0;
    if (count == 0)
      return Array.Empty<TView>();
    TView[] changed = previous?.Count == count ? null : new TView[count];
    for (int i = 0; i < count; i++)
    {
      TView before = i < (previous?.Count ?? 0) ? previous[i] : default;
      TView after = read(values[i], before);
      if (changed == null && !Same(before, after))
      {
        changed = new TView[count];
        for (int j = 0; j < i; j++)
          changed[j] = previous[j];
      }
      if (changed != null)
        changed[i] = after;
    }
    return changed == null ? previous : Array.AsReadOnly(changed);
  }
}
