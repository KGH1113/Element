using Element.Configuration.Gameplay;
using ElementUI;
using T = Element.Presentation.Localization.Strings.Gameplay;

namespace Element.Presentation.Settings.Planets;

/// <summary>One planet on the Planets page: whether its own colors apply, and its ball, tail and ring.</summary>
internal sealed class PlanetViewModel : ViewModel
{
  /// <summary>The planet as the game numbers it: 0 fire, 1 ice, 2 wind.</summary>
  public readonly int Index;

  public readonly PlanetAppearanceProfile Profile;

  /// <summary>Ball, tail and ring, in the order the page lists them.</summary>
  public readonly PlanetPartViewModel[] Parts;

  /// <param name="profile">The planet's settings; they are copied in place, so this stays the one the game reads.</param>
  public PlanetViewModel(int index, PlanetAppearanceProfile profile)
  {
    Index = index;
    Profile = profile;
    Parts = new[]
    {
      Own(new PlanetPartViewModel(profile.Body, () => T.Planets.Ball, () => T.Planets.BallColor)),
      Own(new PlanetPartViewModel(profile.Tail, () => T.Planets.Tail, () => T.Planets.TailColor)),
      Own(new PlanetPartViewModel(profile.Ring, () => T.Planets.Ring, () => T.Planets.RingColor)),
    };
  }
}
