// Only game/environment boundaries are stubbed; UI and renderer sources are copied verbatim.
using System;
using System.Collections.Generic;
using UnityEngine;
public static class RDString
{
  private static SystemLanguage _language = SystemLanguage.Korean;
  // Element follows the game's language once a frame; here it follows as soon as a check picks one.
  public static SystemLanguage language
  {
    get => _language;
    set
    {
      _language = value;
      Element.Presentation.Localization.Locale.Use(value == SystemLanguage.Korean
        ? Element.Application.Localization.Language.Korean
        : Element.Application.Localization.Language.English);
    }
  }
}
public static class ADOBase
{
  public class Controller { public bool paused; }
  public class Conductor { public bool isGameWorld; }
  public static Controller controller;
  public static Conductor conductor;
  public static RDConstants gc;
}
public sealed class RDConstants
{
  public static RDConstants data = new RDConstants();
  public TMPro.TMP_FontAsset koreanFontTMPro, latinFontTMPro;
  public GameObject prefab_colorsScreen;
  public Texture tex_planetRed, tex_planetBlue, tex_planetWhite;
}
public sealed class scrController
{
  public static scrController instance;
  public scrPlanet planetRed, planetBlue, planetGreen;
}
public sealed class scrPlanet { public PlanetRenderer planetRenderer; }
public sealed class scrMissIndicator { public SpriteRenderer sprite; }
public sealed class PlanetRenderer : MonoBehaviour
{
  public PlanetSprite sprite;
  public SpriteRenderer glow;
  public LineRenderer ring;
  public ParticleSystem tailParticles, coreParticles;
  public GameObject planetGold, planetOverseer;
}
public sealed class PlanetSprite : MonoBehaviour { }
public enum PlanetColorPreset { Custom, DefaultRed, DefaultBlue, Gold, Overseer, Rainbow, TransBlue, TransPink, NBYellow, NBPurple }
public struct PlanetColor
{
  public PlanetColorPreset preset;
  private Color _color;
  public PlanetColor(Color color) { preset = PlanetColorPreset.Custom; _color = color; }
  public Color ToRealColor() => _color;
}
public static class Persistence
{
  public static PlanetColor Fire = new PlanetColor(Color.red), Ice = new PlanetColor(Color.blue);
  public static PlanetColor GetPlayerColor(bool fire) => fire ? Fire : Ice;
}
public static class FixtureColorExtensions
{
  public static Color WithAlpha(this Color color, float alpha) { color.a = alpha; return color; }
}
namespace Element.Infrastructure.Game.Planets
{
  // Snapshot injection models the game-owned appearance boundary, not the
  // production appearance controller's mutation/restoration implementation.
  internal sealed class PlanetAppearanceController
  {
    internal readonly Dictionary<PlanetRenderer, PlanetOriginalAppearance> States = new Dictionary<PlanetRenderer, PlanetOriginalAppearance>();
    internal PlanetOriginalAppearance GetPreviewState(PlanetRenderer renderer) => States.TryGetValue(renderer, out PlanetOriginalAppearance state) ? state : null;
  }
  internal sealed class PlanetOriginalAppearance
  {
    internal Texture SourceTexture;
    internal Color BodySource, Glow, RingSource, TailSource, CoreSource;
  }
}
namespace UnityModManagerNet
{
  public static class UnityModManager
  {
    public class ModEntry
    {
      public string Path = "";
      public ModLogger Logger = new();
      public class ModLogger { public void Warning(string message) { } }
    }
    public class ModSettings
    {
      public virtual void Save(ModEntry entry) { }
      protected static void Save<T>(T settings, ModEntry entry) { }
      public virtual string GetPath(ModEntry entry) => System.IO.Path.Combine(entry.Path, "Settings.xml");
      public static T Load<T>(ModEntry entry) where T : ModSettings, new() => new T();
    }
    public class UI { public static UI Instance; public void ToggleWindow(bool visible) { } }
  }
}

// The game's judgments, as the overlay's last judgment names them.
public enum HitMargin
{
  TooEarly,
  VeryEarly,
  EarlyPerfect,
  PerfectMinus,
  XPerfect,
  PerfectPlus,
  LatePerfect,
  VeryLate,
  TooLate,
  Multipress,
  FailMiss,
  FailOverload,
  Auto,
  OverPress,
  Midspin,
  FailedFloor,
}
