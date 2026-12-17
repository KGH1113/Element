using Element.Presentation.Ui.Theme;
using UnityEngine;

namespace Element.Presentation.ElementNoteMod;

/// <summary>The move window's colors beyond the theme's: the rows' panel, the route's stops and the failure marks.</summary>
internal static class MovePalette
{
  // How much lighter the badge's far corner is than the highlight color: the mock-up's #BA712B → #E0A060.
  private static readonly Color Lift = new(.149f, .184f, .208f, 0);

  /// <summary>The highlight color lifted: icons that are on, the route's moving head.</summary>
  public static Color Light
  {
    get
    {
      Color light = UiPalette.Accent + Lift;
      light.a = 1;
      return light;
    }
  }

  /// <summary>The rows' panel, darker than the card.</summary>
  public static readonly Color Rows = new(.09f, .09f, .09f);

  /// <summary>The line between rows and around their panel.</summary>
  public static readonly Color RowLine = new(1, 1, 1, .06f);

  /// <summary>A stop on the route, and the faint ring around it.</summary>
  public static readonly Color Node = new(.149f, .149f, .149f),
    NodeRing = new(.217f, .217f, .217f);

  /// <summary>The route's line where nothing has passed yet.</summary>
  public static readonly Color Track = new(.19f, .19f, .19f);

  /// <summary>A stop where it broke: its fill under the error color.</summary>
  public static readonly Color BadNode = new(.18f, .133f, .125f);

  /// <summary>The cross on a failure mark, dark on the error color.</summary>
  public static readonly Color BadMark = new(.165f, .102f, .086f);
}
