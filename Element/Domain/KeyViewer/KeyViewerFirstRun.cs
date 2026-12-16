using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>
/// The default viewers for hands: 16K, 12K,
/// 10K, 8K and 4K, each with a KPS box and a graph box; feet: 0K to 8K on F1–F8. 2, E, P and
/// = carry W, R, O and [ as ghost keys. Positions are canvas coordinates.
/// the viewer is drawn around its keys, wherever they sit.
/// </summary>
internal static class KeyViewerFirstRun
{
  /// <summary>The viewers selected on first run.</summary>
  public const string HandTab = "hand-16k";
  public const string FootTab = "foot-4k";

  private static readonly Color Orange = Rgb(186, 113, 43);

  /// <summary>New copies of every first-run viewer, hands first.</summary>
  public static List<KeyViewerTab> Tabs() =>
    new()
    {
      Hand16K(),
      Hand12K(),
      Hand10K(),
      Hand8K(),
      Hand4K(),
      Foot("foot-0k", "0K", 0, 0, .5f),
      Foot("foot-2k", "2K", 375, 210, .5f, "F8", "F3"),
      Foot("foot-4k", "4K", 282, 178, .8f, "F8", "F7", "F4", "F3"),
      Foot("foot-6k", "6K", 241, 275, .5f, "F8", "F7", "F6", "F4", "F3", "F2"),
      Foot("foot-8k", "8K", 201, 235, .5f, "F8", "F7", "F6", "F5", "F4", "F3", "F2", "F1"),
    };

  /// <summary>Fresh settings holding the first-run viewers.</summary>
  public static KeyViewerSettings Settings() => new() { Tabs = Tabs() };

  private static KeyViewerTab Hand16K()
  {
    KeyViewerTab tab = Hand("hand-16k", "16K");
    Color text = White(1f);
    Color ghostText = Rgba(121, 121, 121, 0);
    TopRow(tab, 260, 70, text, ghostText, 24, 24, 24, 24, 24, 24, 20, 24);
    float[] sizes = { 20, 20, 24, 18, 22, 24, 20, 20 };
    string[] bottom = { "CAPS LOCK", "LEFT CTRL", "C", "SPACE", "21", "DOT", "25", "RETURN" };
    for (int i = 0; i < bottom.Length; i++)
      tab.Keys.Add(BottomKey(tab, bottom[i], 260 + i * 71, 141, 65, text, sizes[i]));
    tab.Stats.Add(Kps(tab, 260, 211, 561, 35, .25f, White(1f), Color.white));
    AddStockGraph(tab, 259, behindKeys: true);
    return tab;
  }

  private static KeyViewerTab Hand12K()
  {
    KeyViewerTab tab = Hand("hand-12k", "12K");
    Color text = White(.8f);
    TopRow(tab, 280, 90, text, White(0f), 24, 24, 24, 24, 20, 18, 24, 24);
    tab.Keys.Add(BottomKey(tab, "C", 422, 161, 65, text, 24));
    tab.Keys.Add(BottomKey(tab, "SPACE", 493, 161, 65, text, 18));
    tab.Keys.Add(BottomKey(tab, "21", 564, 161, 65, text, 24));
    tab.Keys.Add(BottomKey(tab, "DOT", 635, 161, 65, text, 24));
    tab.Stats.Add(Kps(tab, 280, 161, 136, 65, .5f, text, Color.white));
    AddStockGraph(tab, 706, behindKeys: true);
    return tab;
  }

  private static KeyViewerTab Hand10K()
  {
    KeyViewerTab tab = Hand("hand-10k", "10K");
    Color text = White(.8f);
    TopRow(tab, 260, 70, text, White(0f), 24, 24, 24, 24, 20, 18, 24, 24);
    KeyViewerKey space = BottomKey(tab, "SPACE", 402, 141, 136, text, 18);
    space.Note.Alignment = KeyViewerNoteAlignment.Right;
    space.Note.OffsetX = -7.5f;
    tab.Keys.Add(space);
    KeyViewerKey key21 = BottomKey(tab, "21", 544, 141, 136, text, 18);
    key21.Note.Alignment = KeyViewerNoteAlignment.Left;
    key21.Note.OffsetX = 7.5f;
    tab.Keys.Add(key21);
    tab.Stats.Add(Kps(tab, 260, 141, 136, 65, .5f, text, Color.white));
    AddStockGraph(tab, 686, behindKeys: true);
    return tab;
  }

  private static KeyViewerTab Hand8K()
  {
    KeyViewerTab tab = Hand("hand-8k", "8K");
    Color text = White(.8f);
    TopRow(tab, 300, 110, text, White(0f), 24, 24, 24, 24, 20, 18, 24, 24);
    tab.Stats.Add(Kps(tab, 301, 182, 560, 35, .25f, text, Color.white));
    AddStockGraph(tab, 300, behindKeys: false);
    return tab;
  }

  private static KeyViewerTab Hand4K()
  {
    KeyViewerTab tab = Hand("hand-4k", "4K");
    Color text = White(1f);
    Color ghostText = Rgba(121, 121, 121, 0);
    string[] keys = { "2", "E", "P", "EQUALS" };
    for (int i = 0; i < keys.Length; i++)
      tab.Keys.Add(TopKey(tab, keys[i], 422 + i * 71, 163, text, ghostText, 24));
    tab.Stats.Add(Kps(tab, 280, 163, 136, 65, .5f, text, White(1f)));
    AddStockGraph(tab, 706, behindKeys: false, behindKps: false);
    return tab;
  }

  // Each hand viewer's top row uses the same 71-pixel pitch and its own label sizes.
  private static void TopRow(KeyViewerTab tab, float x, float y, Color text, Color ghostText, params float[] sizes)
  {
    string[] keys = { "TAB", "1", "2", "E", "P", "EQUALS", "BACKSPACE", "BACKSLASH" };
    for (int i = 0; i < keys.Length; i++)
      tab.Keys.Add(TopKey(tab, keys[i], x + i * 71, y, text, ghostText, sizes[i]));
  }

  // An orange key whose notes glow orange; 2, E, P and = also take a ghost key.
  private static KeyViewerKey TopKey(
    KeyViewerTab tab,
    string binding,
    float x,
    float y,
    Color text,
    Color ghostText,
    float size
  )
  {
    KeyViewerKey key = Key(tab, binding, x, y, 65, 65, text, size);
    key.Note.Color = Orange;
    key.Note.GlowColor = Orange;
    key.Note.Opacity = 80;
    string ghost = GhostOf(binding);
    if (ghost.Length > 0)
      key.Ghost = Ghost(key, ghost, ghostText);
    return key;
  }

  // A white key with narrow, faint notes.
  private static KeyViewerKey BottomKey(
    KeyViewerTab tab,
    string binding,
    float x,
    float y,
    float width,
    Color text,
    float size
  )
  {
    KeyViewerKey key = Key(tab, binding, x, y, width, 65, text, size);
    key.Note.Opacity = 50;
    key.Note.Width = 50;
    return key;
  }

  private static KeyViewerTab Foot(string id, string name, float x, float y, float textAlpha, params string[] keys)
  {
    KeyViewerTab tab = new()
    {
      Id = id,
      Name = name,
      Limb = KeyViewerLimb.Foot,
    };
    for (int i = 0; i < keys.Length; i++)
    {
      KeyViewerKey key = Key(tab, keys[i], x + i * 38, y, 35, 35, White(textAlpha), 18);
      key.Note.Opacity = 0;
      key.Note.Width = 50;
      tab.Keys.Add(key);
    }
    return tab;
  }

  private static KeyViewerTab Hand(string id, string name) =>
    new()
    {
      Id = id,
      Name = name,
      Limb = KeyViewerLimb.Hand,
    };

  // Every first-run key: orange box, clear borders, the bundled font, and
  // white notes with a soft glow and a hidden one-pixel border.
  private static KeyViewerKey Key(
    KeyViewerTab tab,
    string binding,
    float x,
    float y,
    float width,
    float height,
    Color text,
    float size
  ) =>
    new()
    {
      Id = tab.Id + "-k" + tab.Keys.Count,
      Binding = binding,
      X = x,
      Y = y,
      Width = width,
      Height = height,
      Style = new KeyViewerKeyStyle
      {
        IdleBackground = Rgba(186, 113, 43, .5f),
        ActiveBackground = Rgba(186, 113, 43, .9f),
        IdleBorder = Rgba(113, 113, 113, 0),
        ActiveBorder = Rgba(186, 113, 43, 0),
        IdleText = text,
        ActiveText = Color.white,
        FontSize = size,
      },
      Note = new KeyViewerNoteStyle
      {
        Radius = 1,
        BorderWidth = 1,
        BorderOpacity = 0,
        Glow = true,
        GlowSize = 10,
        GlowOwnColor = true,
      },
    };

  // A ghost keeps its owner's look but rests unseen, and its notes are only
  // an orange outline.
  private static KeyViewerGhost Ghost(KeyViewerKey owner, string binding, Color text)
  {
    KeyViewerGhost ghost = new()
    {
      Enabled = true,
      Binding = binding,
      Style = owner.Style.Clone(),
      Note = owner.Note.Clone(),
      Counter = owner.Counter.Clone(),
    };
    ghost.Style.IdleBackground = Rgba(46, 46, 47, 0);
    ghost.Style.IdleText = text;
    ghost.Style.FontSize = 24;
    ghost.Note.Opacity = 0;
    ghost.Note.BorderColor = Orange;
    ghost.Note.BorderOpacity = 90;
    ghost.Note.BorderWidth = 3;
    return ghost;
  }

  private static string GhostOf(string binding) =>
    binding switch
    {
      "2" => "W",
      "E" => "R",
      "P" => "O",
      "EQUALS" => "SQUARE BRACKET OPEN",
      _ => string.Empty,
    };

  private static KeyViewerStat Kps(
    KeyViewerTab tab,
    float x,
    float y,
    float width,
    float height,
    float backgroundAlpha,
    Color text,
    Color activeText
  ) =>
    new()
    {
      Id = tab.Id + "-s" + tab.Stats.Count,
      Kind = KeyViewerStatKind.Kps,
      X = x,
      Y = y,
      Width = width,
      Height = height,
      Style = new KeyViewerKeyStyle
      {
        IdleBackground = Rgba(186, 113, 43, backgroundAlpha),
        ActiveBackground = Rgba(186, 113, 43, 0),
        IdleBorder = Rgba(113, 113, 113, 0),
        ActiveBorder = White(0f),
        IdleText = text,
        ActiveText = activeText,
        FontSize = 20,
      },
      Counter = new KeyViewerCounterStyle
      {
        Side = KeyViewerCounterSide.Right,
        Arrangement = KeyViewerCounterArrangement.Between,
        IdleFill = White(.5f),
        ActiveFill = Color.white,
        IdleStroke = White(0f),
        FontSize = 20,
        Animated = true,
      },
    };

  // Each stock graph has the same size and background as its KPS readout.
  // Keep ElementNote's layer order even where those two boxes don't overlap.
  private static void AddStockGraph(KeyViewerTab tab, float x, bool behindKeys, bool behindKps = true)
  {
    KeyViewerStat kps = tab.Stats[0];
    kps.KeysBelow = behindKeys ? 0 : -1;
    KeyViewerStat graph = new()
    {
      Id = tab.Id + "-g1",
      Kind = KeyViewerStatKind.Kps,
      KeysBelow = kps.KeysBelow,
      X = x,
      Y = kps.Y,
      Width = kps.Width,
      Height = kps.Height,
      Style = new KeyViewerKeyStyle
      {
        IdleBackground = kps.Style.IdleBackground,
        ActiveBackground = kps.Style.IdleBackground,
        IdleBorder = Rgba(113, 113, 113, 0),
        ActiveBorder = Rgba(113, 113, 113, 0),
        BorderWidth = 1,
        Radius = 10,
      },
      Counter = new KeyViewerCounterStyle { Enabled = false },
    };
    graph.Visual.Kind = KeyViewerVisualKind.Graph;
    graph.Graph.Speed = 5000;
    graph.Graph.ShowAverage = false;
    graph.Graph.Color = Rgba(186, 113, 43, .9f);
    tab.Stats.Insert(behindKps ? 0 : 1, graph);
  }

  private static Color White(float alpha) => new(1f, 1f, 1f, alpha);

  private static Color Rgb(int r, int g, int b) => Rgba(r, g, b, 1f);

  private static Color Rgba(int r, int g, int b, float a) => new(r / 255f, g / 255f, b / 255f, a);
}
