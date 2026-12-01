using HarmonyLib;

namespace Element.Infrastructure.Game.Patches;

/// <summary>
/// scrPlanet: moving to the next floor. Two postfixes at normal priority; the floor
/// group is applied before record mode's, so the overlay's floor values update
/// first and record mode hides the error meter after. BPM waits for scrPlayer.Hit
/// to finish (see ScrPlayerPatches): here the chosen planet is still the one that
/// left, so its tile is the one before.
/// </summary>
internal static class ScrPlanetPatches
{
  [HarmonyPatch(typeof(scrPlanet), "MoveToNextFloor")]
  [PatchGroup(PatchGroupNames.Floor)]
  private static class MoveToNextFloorForOverlay
  {
    [HarmonyPostfix]
    private static void Postfix() => GameHooks.Gameplay?.OnFloorChanged();
  }

  [HarmonyPatch(typeof(scrPlanet), "MoveToNextFloor")]
  [PatchGroup(PatchGroupNames.Recording)]
  private static class MoveToNextFloorForRecording
  {
    [HarmonyPostfix]
    private static void Postfix() => GameHooks.Recording?.HideErrorMeter();
  }
}
