using System;
using System.Collections.Generic;
using System.Reflection;
using Element.Application.Profiles;
using Element.Bootstrap.Composition;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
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
    var library = new ProfileLibrary(live, "First");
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
    Check(state.Profile.Id == first && state.Profile.Name == "First", "live profile");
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
    Check(renamed.Profile.Name == "Renamed" && state.Profile.Name == "First", "old profile preserved");
    Check(renamed.Settings.Gameplay.Chatter.IgnoredKeys[0] == KeyCode.Space, "effective chatter state");
    var imported = library.Import(library.Export(first, "1.0"));
    Check(imported == library.Active && live.KeyViewerOnlyInput, "imported values are live");
    Check(!new ProfileContent().ToSettings().KeyViewerOnlyInput, "legacy opt-out");
  }

  [Suite("ElementKit publishes only real changes and isolates third-party callbacks")]
  public static void Publish()
  {
    int calls = 0,
      errors = 0;
    CurrentElement observed = null;
    void Bad() => throw new InvalidOperationException();
    void Good()
    {
      calls++;
      observed = Kit.Current;
    }
    Kit.Changed += Bad;
    Kit.Changed += Good;
    try
    {
      var state = SettingsSnapshot.Capture(new ElementSettings(), false, false, null);
      Kit.Publish(state, (_, _) => errors++);
      Kit.Publish(state, (_, _) => errors++);
      Check(calls == 1 && errors == 1 && state == observed, "event after publication");
      Kit.Publish(null, (_, _) => errors++);
      Check(calls == 2 && errors == 2 && observed == null, "disable");
    }
    finally
    {
      Kit.Changed -= Bad;
      Kit.Changed -= Good;
      Kit.Publish(null, null);
    }
  }
}
