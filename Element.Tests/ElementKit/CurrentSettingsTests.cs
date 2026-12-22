using System;
using System.Collections.Generic;
using System.Reflection;
using Element.Application.Profiles;
using Element.Bootstrap.Composition;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Presentation.Localization;
using Element.Tests.Support;
using ElementKit;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.ElementKit;

internal static class CurrentSettingsTests
{
  [Suite("ElementKit exposes all applied fields through read-only views")]
  public static void Coverage()
  {
    Check(Kit.ApiVersion >= 2, "settings require version 2");
    Visit(typeof(ElementSettings), typeof(global::ElementKit.Settings.ElementSettings), new HashSet<Type>());
  }

  private static void Visit(Type source, Type view, HashSet<Type> seen)
  {
    if (source.IsGenericType && source.GetGenericTypeDefinition() == typeof(List<>))
    {
      Check(view.IsGenericType && view.GetGenericTypeDefinition() == typeof(IReadOnlyList<>), view.ToString());
      Visit(source.GenericTypeArguments[0], view.GenericTypeArguments[0], seen);
      return;
    }
    if (source.Assembly != typeof(ElementSettings).Assembly)
    {
      Check(source == view && (view.IsValueType || view == typeof(string)), "safe leaf " + source);
      return;
    }
    Check(view.Assembly == typeof(Kit).Assembly && source.Name == view.Name, source.FullName);
    if (!seen.Add(source))
      return;
    if (source.IsEnum)
    {
      Sequence(Enum.GetNames(source), Enum.GetNames(view));
      foreach (string name in Enum.GetNames(source))
        Check(Convert.ToInt64(Enum.Parse(source, name)) == Convert.ToInt64(Enum.Parse(view, name)), name);
      return;
    }
    foreach (var property in view.GetProperties())
      Check(property.GetSetMethod() == null, "writeable " + property.Name);
    foreach (var field in source.GetFields(BindingFlags.Instance | BindingFlags.Public))
    {
      if (field.Name == nameof(ElementSettings.Profiles))
      {
        Check(view.GetProperty(field.Name) == null, "inactive profiles are private");
        continue;
      }
      var member = view.GetProperty(field.Name);
      Check(member != null && member.CanRead, "missing " + field);
      Visit(field.FieldType, member.PropertyType, seen);
    }
  }

  [Suite("a profile switch and a change inside one profile publish isolated settings")]
  public static void Switch()
  {
    ElementSettings live = new();
    var library = new ProfileLibrary(live, () => Strings.Profiles.DefaultName);
    string first = live.ActiveProfileId;
    Check(!live.KeyViewerOnlyInput, "new users opt in");
    live.Gameplay.Editor.FineRotation = true;
    live.Gameplay.Chatter.IgnoredKeys.Add(KeyCode.Space);
    live.KeyViewerOnlyInput = true;
    live.RecordMode = true;
    live.Effects.Enabled = true;
    live.OverlayLayouts.Add(new OverlayLayoutSettings { TemplateId = OverlayElementKinds.KeyViewer });
    live.KeyViewers.Tabs.Add(new KeyViewerTab { Id = "one", Keys = { new KeyViewerKey { Binding = "A" } } });
    var state = SettingsSnapshot.Capture(live, true, true, null);
    Check(
      state.Profile.Id == first && state.Profile.Name == Strings.Profiles.DefaultName,
      "the unnamed profile is published by the name shown"
    );
    var view = state.Settings;
    Check(state.KeyLimiter.Active && view.KeyViewerOnlyInput && view.AutomaticUpdates, "limiter and updates");
    Check(view.Gameplay.Editor.FineRotation && view.Tweaks == view.Gameplay, "editor tweaks");
    Check(view.Effects.Enabled && view.Effects.Presets.Count > 0 && view.RecordMode, "effects and recording");
    Check(view.OverlayLayouts[0].TemplateId == OverlayElementKinds.KeyViewer, "overlay");
    Check(view.KeyViewers.Tabs[0].Keys[0].Binding == "A", "viewer tab");
    Throws<NotSupportedException>(() => ((IList<KeyCode>)view.Gameplay.Chatter.IgnoredKeys).Clear(), "read only");
    Check(SettingsSnapshot.Capture(live, true, true, state) == state, "an identical apply is a no-op");
    live.KeyViewers.Tabs[0].Keys[0].Binding = "B";
    var edited = SettingsSnapshot.Capture(live, false, false, state);
    Check(
      !edited.KeyLimiter.Active && edited.Settings.KeyViewerOnlyInput && !edited.Settings.AutomaticUpdates,
      "enabled without usable input"
    );
    Check(
      view.KeyViewers.Tabs[0].Keys[0].Binding == "A" && edited.Settings.KeyViewers.Tabs[0].Keys[0].Binding == "B",
      "no live reference"
    );
    Check(
      edited.Settings.Gameplay == view.Gameplay && edited.Settings.Effects == view.Effects,
      "unchanged branches shared"
    );
    Check(library.TryCreate("Second", out _, out _), "second profile");
    Check(!live.KeyViewerOnlyInput && live.RecordMode, "profile vs global");
    Check(library.Switch(first) && live.KeyViewerOnlyInput, "back to first");
    Check(library.TryRename(first, "Renamed", out _), "rename");
    var renamed = SettingsSnapshot.Capture(live, true, true, edited);
    Check(
      renamed.Profile.Name == "Renamed" && state.Profile.Name == Strings.Profiles.DefaultName,
      "old profile preserved"
    );
    Check(renamed.Settings.Gameplay.Chatter.IgnoredKeys[0] == KeyCode.Space, "effective chatter state");
    var imported = library.Import(library.Export(first, "1.0"));
    Check(imported == library.Active && live.KeyViewerOnlyInput, "imported values are live");
    Check(!new ProfileContent().ToSettings().KeyViewerOnlyInput, "legacy opt-out");
  }

  [Suite("a watch hears its part now, each time it changes, and when Element stops")]
  public static void Watch()
  {
    Kit.Publish(null, null);
    ElementSettings live = new();
    var library = new ProfileLibrary(live, () => Strings.Profiles.DefaultName);
    string first = live.ActiveProfileId;
    var profiles = new List<string>();
    int effects = 0,
      tweaks = 0,
      late = 0;
    CurrentElement seen = null;
    IDisposable profile = Kit.Watch(
      e => e.Profile.Id,
      (before, after) =>
      {
        profiles.Add((before ?? "-") + ">" + (after ?? "-"));
        seen = Kit.Current;
      }
    );
    IDisposable effect = Kit.Watch(e => e.Settings.Effects, (_, _) => effects++);
    IDisposable tweak = Kit.Watch(e => e.Settings.Tweaks, (_, _) => tweaks++);
    IDisposable later = null;
    try
    {
      Check(profiles.Count == 0 && effects == 0, "nothing before Element is ready");
      var state = SettingsSnapshot.Capture(live, false, false, null);
      Kit.Publish(state, null);
      Check(Same(profiles, "->" + first) && seen == state, "first snapshot, after it is current");
      Check(effects == 1 && tweaks == 1, "every watch hears the first snapshot");

      live.Gameplay.Editor.FineRotation = !live.Gameplay.Editor.FineRotation;
      state = SettingsSnapshot.Capture(live, false, false, state);
      Kit.Publish(state, null);
      Check(tweaks == 2 && effects == 1 && profiles.Count == 1, "only the changed part");

      Check(library.TryCreate("Second", out _, out _), "second profile");
      string second = live.ActiveProfileId;
      state = SettingsSnapshot.Capture(live, false, false, state);
      Kit.Publish(state, null);
      Check(Same(profiles, "->" + first, first + ">" + second), "a profile switch");

      later = Kit.Watch(e => e.Profile.Name, (before, after) => late += before == null && after == "Second" ? 1 : 100);
      Check(late == 1, "a watch after Element is ready hears it at once");

      profile.Dispose();
      int effectsBefore = effects,
        tweaksBefore = tweaks;
      Kit.Publish(null, null);
      Check(profiles.Count == 2, "no calls after Dispose");
      Check(effects == effectsBefore + 1 && tweaks == tweaksBefore + 1 && late == 101, "Element stopping");
      Kit.Publish(SettingsSnapshot.Capture(live, false, false, null), null);
      Check(effects == effectsBefore + 2 && late == 102, "Element starting again is a first snapshot again");
    }
    finally
    {
      profile.Dispose();
      effect.Dispose();
      tweak.Dispose();
      later?.Dispose();
      Kit.Publish(null, null);
    }
  }

  [Suite("a mod that fails while reading or told doesn't stop the others")]
  public static void WatchErrors()
  {
    Kit.Publish(null, null);
    var errors = new List<string>();
    int good = 0,
      once = 0;
    IDisposable self = null;
    IDisposable read = Kit.Watch<string>(_ => throw new InvalidOperationException(), (_, _) => { });
    IDisposable told = Kit.Watch(e => e.Profile, (_, _) => throw new InvalidOperationException());
    IDisposable fine = Kit.Watch(e => e.Profile, (_, _) => good++);
    self = Kit.Watch(
      e => e.KeyLimiter,
      (_, _) =>
      {
        once++;
        self.Dispose();
      }
    );
    try
    {
      Kit.Publish(SettingsSnapshot.Capture(new ElementSettings(), false, false, null), (what, _) => errors.Add(what));
      Check(good == 1 && once == 1, "the others still hear it");
      Check(errors.Count == 2 && errors[0].StartsWith("Read") && errors[1].StartsWith("Tell"), "both logged");
      Check(errors[1].Contains("Element.Tests"), "names the mod");
      Kit.Publish(SettingsSnapshot.Capture(new ElementSettings(), false, true, null), (what, _) => errors.Add(what));
      Check(once == 1, "a watch can stop itself while told");
      Throws<ArgumentNullException>(() => Kit.Watch<int>(null, (_, _) => { }), "needs a part");
    }
    finally
    {
      read.Dispose();
      told.Dispose();
      fine.Dispose();
      Kit.Publish(null, null);
    }
  }

  private static bool Same(List<string> seen, params string[] expected)
  {
    if (seen.Count != expected.Length)
      return false;
    for (int i = 0; i < expected.Length; i++)
      if (seen[i] != expected[i])
        return false;
    return true;
  }
}
