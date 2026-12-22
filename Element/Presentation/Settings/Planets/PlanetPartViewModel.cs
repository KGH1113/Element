using System;
using Element.Configuration.Gameplay;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.Settings.Planets;

/// <summary>
/// One part of a planet on the Planets page: its ball, tail or ring. The
/// part takes the map's color or the player's own, with an opacity either way.
/// </summary>
internal sealed class PlanetPartViewModel : ViewModel
{
  public readonly PlanetComponentAppearance Appearance;

  private readonly Func<string> _name;
  private readonly Func<string> _colorTitle;

  /// <summary>The part's name on its row: its ball, tail or ring.</summary>
  public string Name => _name();

  /// <summary>The color picker's title, naming the part.</summary>
  public string ColorTitle => _colorTitle();

  /// <summary>Switches between the map's color and the player's own.</summary>
  public Command ToggleSource { get; }

  public PlanetPartViewModel(PlanetComponentAppearance appearance, Func<string> name, Func<string> colorTitle)
  {
    Appearance = appearance;
    _name = name;
    _colorTitle = colorTitle;
    ToggleSource = Command(() => Appearance.OverrideColor = !Appearance.OverrideColor);
  }

  /// <summary>
  /// The color and opacity the color picker shows and writes. A new color
  /// becomes the player's own; a new opacity alone keeps the map's color.
  /// </summary>
  public Color Color
  {
    // Reads only this part's appearance; a write probes what shows it.
    [Pure]
    get
    {
      if (!UiTheme.TryParseHighlight(Appearance.ColorHex, out Color color))
        color = UnityEngine.Color.white;
      color.a = Appearance.Opacity / 100;
      return color;
    }
    set
    {
      string hex = "#" + ColorUtility.ToHtmlStringRGB(value);
      if (Appearance.ColorHex != hex)
        Appearance.OverrideColor = true;
      Appearance.ColorHex = hex;
      Appearance.Opacity = Mathf.Round(value.a * 100);
    }
  }
}
