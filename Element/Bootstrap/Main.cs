using System;
using Element.Application.Localization;
using Element.Application.Settings;
using Element.Application.Updates;
using Element.Bootstrap.Api;
using Element.Bootstrap.Composition;
using Element.Configuration;
using Element.Infrastructure.Game.Input;
using Element.Infrastructure.Game.Settings;
using Element.Infrastructure.Storage;
using Element.Infrastructure.Updates;
using Element.Presentation.Localization;
using Element.Presentation.Notices;
using Element.Presentation.Settings.Window;
using UnityEngine;
using UnityModManagerNet;
using T = Element.Presentation.Localization.Strings.Updates.ModManager;

namespace Element;

public sealed class Main
{
  public static Main Instance { get; private set; }

  public UnityModManager.ModEntry ModEntry { get; }

  /// <summary>The mod root: UMM settings, UpdateSettings.json and the shared IPC bundle.</summary>
  public string Path => ModEntry.Path;

  /// <summary>
  /// This version's folder (Runtime/versions/&lt;v&gt;): fonts and other runtime files. The mod root itself when started without the launcher.
  /// </summary>
  public string RuntimePath { get; }

  public string Version => ModEntry.Info.Version;

  internal IModUpdates Updates { get; private set; }

  internal ElementSettings Settings { get; private set; }

  internal ModRuntime Runtime { get; private set; }

  /// <summary>Lives as long as the game, so its count covers the whole run across the mod turning off and on.</summary>
  internal ChatterBlocker Chatter { get; } = new();

  private bool _enabled;

  /// <summary>Where the language Element is shown in comes from.</summary>
  internal ILanguageSource LanguageSource { get; } = new GameLanguage();

  private Main(UnityModManager.ModEntry modEntry)
  {
    ModEntry = modEntry;
    // UMM may load an assembly from memory, which leaves no location.
    string location = typeof(Main).Assembly.Location;
    RuntimePath = string.IsNullOrEmpty(location) ? modEntry.Path : System.IO.Path.GetDirectoryName(location);
  }

  public static bool Load(UnityModManager.ModEntry modEntry)
  {
    try
    {
      Instance = new Main(modEntry);
      // Before other mods load: they bind to the ElementKit this version ships.
      ElementKitAssembly.Install(Instance.LogWarning);
      Instance.Updates = new LauncherModUpdates(modEntry.Path, Instance.LogException);
      Instance.Settings = SettingsFile.Load(modEntry);
      SettingsMigrator.Migrate(Instance.Settings);
      Instance.Settings.OverlayLayouts ??= new();
      modEntry.OnToggle = OnToggle;
      modEntry.OnGUI = OnGUI;
      modEntry.OnSaveGUI = OnSaveGUI;
      modEntry.OnUnload = OnUnload;
      modEntry.OnUpdate = (_, _) => Instance?.Runtime?.Tick();
      // Settings are written when their window closes; quitting with it open
      // must not lose what the player already sees in the game.
      UnityEngine.Application.quitting += OnQuitting;
      Instance.Enable();
      return true;
    }
    catch (Exception exception)
    {
      modEntry.Logger.Error(exception.ToString());
      return false;
    }
  }

  public void Log(string message)
  {
    ModEntry.Logger.Log(message);
  }

  public void LogException(string context, Exception exception)
  {
    ModEntry.Logger.Error("[" + context + "] " + exception);
  }

  public void LogWarning(string message)
  {
    ModEntry.Logger.Warning(message);
  }

  private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
  {
    try
    {
      if (value)
        Instance.Enable();
      else
      {
        Instance.Disable();
        Instance.Settings?.Save(modEntry);
      }
      return true;
    }
    catch (Exception exception)
    {
      modEntry.Logger.Error(exception.ToString());
      return false;
    }
  }

  private static void OnGUI(UnityModManager.ModEntry modEntry)
  {
    if (Instance?.Settings == null)
      return;

    // Also drawn while the mod is off, when nothing else follows the game's language.
    Locale.Use(Instance.LanguageSource.Current);
    GUILayout.Label("Element · " + SettingsWindowScreen.ShortcutLabel(Instance.Settings));
    GUILayout.Label(UpdateStatusText.For(Instance.Updates));
    bool wasEnabled = GUI.enabled;
    GUI.enabled = wasEnabled && Instance.Runtime != null;
    if (GUILayout.Button(T.OpenSettings))
      Instance.Runtime?.OpenSettings();
    GUI.enabled = wasEnabled;
  }

  private static void OnSaveGUI(UnityModManager.ModEntry modEntry)
  {
    Instance?.Settings?.Save(modEntry);
  }

  private static void OnQuitting()
  {
    Main main = Instance;
    if (main == null)
      return;
    try
    {
      // As on unload: open editors close and keep their edits, then save.
      try
      {
        main.Disable();
      }
      finally
      {
        main.Settings?.Save(main.ModEntry);
      }
    }
    catch (Exception exception)
    {
      main.ModEntry.Logger.Error("[Save settings on quit] " + exception);
    }
  }

  private static bool OnUnload(UnityModManager.ModEntry modEntry)
  {
    UnityEngine.Application.quitting -= OnQuitting;
    try
    {
      // Disabling closes open editors, which keep their edits; save after.
      try
      {
        Instance?.Disable();
      }
      finally
      {
        Instance?.Settings?.Save(modEntry);
      }
      ElementKitAssembly.Uninstall();
      Instance = null;
      return true;
    }
    catch (Exception exception)
    {
      modEntry.Logger.Error(exception.ToString());
      return false;
    }
  }

  private void Enable()
  {
    if (_enabled)
      return;

    try
    {
      Runtime = new ModRuntime(this);
      if (Runtime.Initialize())
      {
        if (Runtime.OverlaysAvailable)
          Log("Enabled with IPC key limiter and overlays.");
        else
          LogWarning("Font-based overlays are unavailable.");
      }
      else
      {
        Runtime.Dispose();
        Runtime = null;
        LogWarning("Enabled without overlays because their font could not be loaded.");
      }

      _enabled = true;
    }
    catch
    {
      Runtime?.Dispose();
      Runtime = null;
      throw;
    }
  }

  private void Disable()
  {
    if (!_enabled)
      return;

    _enabled = false;
    Runtime?.Dispose();
    Runtime = null;
    Log("Disabled.");
  }
}
