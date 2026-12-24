using Element.Domain.Judgement;
using HarmonyLib;

namespace Element.Infrastructure.Game.Patches;

/// <summary>
/// scrPlanet: moving to the next floor, handing over to the planet that landed, and the
/// marks it leaves on the track.
/// MoveToNextFloor: two postfixes at normal priority; the floor group is applied
/// before record mode's, so the overlay's floor values update first and record
/// mode hides the error meter after. The chosen planet is still the one that left
/// here, so its tile is the one before.
/// SwitchChosen: BPM follows this one. It answers with the planet that landed, and
/// every hit goes through it: scrPlayer.Hit (autoplay too) and TUFReplay's replays and
/// renders, which never call scrPlayer.Hit.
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

  [HarmonyPatch(typeof(scrPlanet), nameof(scrPlanet.SwitchChosen))]
  [PatchGroup(PatchGroupNames.Bpm)]
  private static class SwitchChosen
  {
    // The caller makes the result its chosen planet only after this, so the tile is read
    // from the result. A press that passed no tile answers with the same planet.
    [HarmonyPostfix]
    private static void Postfix(scrPlanet __result) => GameHooks.Gameplay?.OnPlanetChosen(__result);
  }

  [HarmonyPatch(typeof(scrPlanet), nameof(scrPlanet.MarkMiss))]
  [PatchGroup(PatchGroupNames.JudgmentMarks)]
  private static class MarkMiss
  {
    [HarmonyPostfix]
    private static void Postfix(scrMissIndicator __result) =>
      GameHooks.Gameplay?.OnMarkLeft(__result, JudgementMark.TooEarly);
  }

  [HarmonyPatch(typeof(scrPlanet), nameof(scrPlanet.MarkFail))]
  [PatchGroup(PatchGroupNames.JudgmentMarks)]
  private static class MarkFail
  {
    [HarmonyPostfix]
    private static void Postfix(scrMissIndicator __result) =>
      GameHooks.Gameplay?.OnMarkLeft(__result, JudgementMark.Death);
  }
}
