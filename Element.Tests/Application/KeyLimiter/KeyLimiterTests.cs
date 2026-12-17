using System;
using System.Collections.Generic;
using Element.Application.KeyLimiter;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Infrastructure.Game.Input;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.KeyLimiter;

internal static class KeyLimiterTests
{
  [Suite("general switch releases keys, picks up tab edits while off, and leaves empty input to the game")]
  public static void GeneralSwitch()
  {
    bool enabled = false;
    KeyLimiterService service = new(new KeyLimiterKeyResolver(), () => enabled);
    Apply(service, "A");
    Check(!service.ForGame.Enabled, "off with a viewer");
    enabled = true;
    Check(service.ForGame.Enabled && service.ForGame.Allows(KeyCode.A), "on without rebuilding");
    enabled = false;
    Check(!service.ForGame.Enabled, "release without rebuilding");
    Apply(service, "B");
    enabled = true;
    Check(service.ForGame.Allows(KeyCode.B) && !service.ForGame.Allows(KeyCode.A), "changed while off");
    Apply(service, "not-a-key");
    Check(!service.ForGame.Enabled, "no recognized keys");
    Apply(service);
    Check(!service.ForGame.Enabled, "empty viewer");
  }

  [Suite("allows ANSI and ISO backslash input")]
  public static void AllowsBackslashInput()
  {
    foreach (string name in new[] { "BACKSLASH", "\\" })
    {
      KeyLimiterService service = new(new KeyLimiterKeyResolver(), () => true);
      Apply(service, name);
      Check(service.ForGame.Allows(KeyCode.Backslash), "backslash should be allowed");
      if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX))
      {
        Check(service.ForGame.AllowsAsync(0x31), "ANSI backslash should be allowed");
        Check(service.ForGame.AllowsAsync(0x64), "ISO backslash should be allowed");
        Check(!service.ForGame.AllowsAsync(0x38), "forward slash must remain blocked");
        Apply(service, "A");
        Check(!service.ForGame.AllowsAsync(0x31), "removed ANSI backslash must be blocked");
        Check(!service.ForGame.AllowsAsync(0x64), "removed ISO backslash must be blocked");
      }
    }
  }

  [Suite("keeps Menu in a mixed key viewer until removed")]
  public static void AllowsMenuInProfile()
  {
    KeyLimiterService service = new(new KeyLimiterKeyResolver(), () => true);
    Apply(service, "A", "CONTEXT MENU");
    Check(service.ForGame.Allows(KeyCode.Menu), "Menu was dropped from the allowed keys");
    Check(!service.ForGame.Allows(KeyCode.LeftAlt), "Menu must not allow Alt");
    if (
      System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows)
    )
      Check(service.ForGame.AllowsAsync(0x5D), "Menu must be allowed by the Windows async filter");
    Apply(service, "A");
    Check(!service.ForGame.Allows(KeyCode.Menu), "An old profile must not keep Menu enabled");
    Check(!service.ForGame.AllowsAsync(0x5D), "An old profile must not keep VK_APPS enabled");
  }

  [Suite("enabled Element viewers own the limiter across profile changes and ignore ghosts and exclusions")]
  public static void ViewerKeys()
  {
    KeyLimiterService service = new(new KeyLimiterKeyResolver(), () => true);
    var viewers = new KeyViewerSettings
    {
      Tabs =
      {
        new KeyViewerTab
        {
          Id = "hand",
          Keys =
          {
            new KeyViewerKey
            {
              Binding = "A+B",
              Ghost = new KeyViewerGhost { Enabled = true, Binding = "W" },
            },
            new KeyViewerKey { Binding = "R", LimiterExcluded = true },
          },
        },
        new KeyViewerTab
        {
          Id = "foot",
          Limb = KeyViewerLimb.Foot,
          Keys = { new KeyViewerKey { Binding = "F1|F2" } },
        },
      },
    };
    List<OverlayLayoutSettings> layouts = new()
    {
      new()
      {
        TemplateId = OverlayElementKinds.KeyViewer,
        KeyViewer = new() { TabId = "hand" },
      },
      new()
      {
        TemplateId = OverlayElementKinds.KeyViewer,
        KeyViewer = new() { TabId = "foot" },
      },
    };
    service.SetViewers(viewers, layouts);
    Sequence(new[] { "A", "B", "F1", "F2" }, service.ForGame.SupportedKeys);
    layouts[1].Enabled = false;
    service.SetViewers(viewers, layouts);
    Sequence(new[] { "A", "B" }, service.ForGame.SupportedKeys);
    layouts[0].Enabled = false;
    service.SetViewers(viewers, layouts);
    Check(!service.ForGame.Enabled, "Without viewers the game keeps its own key limiter.");
  }

  private static void Apply(KeyLimiterService service, params string[] keys)
  {
    var tab = new KeyViewerTab { Id = "hand" };
    foreach (string key in keys)
      tab.Keys.Add(new KeyViewerKey { Binding = key });
    service.SetViewers(
      new KeyViewerSettings { Tabs = { tab } },
      new List<OverlayLayoutSettings>
      {
        new()
        {
          TemplateId = OverlayElementKinds.KeyViewer,
          KeyViewer = new() { TabId = tab.Id },
        },
      }
    );
  }
}
