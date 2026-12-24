using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Element.Infrastructure.Game.Patches;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Game;

/// <summary>
/// The game patches' layout: all in one folder, each in a named group, and the
/// groups ordered so same-priority patches on one game method run in the order
/// the patch files describe.
/// </summary>
internal static class PatchGroupTests
{
  private const string PatchesNamespace = "Element.Infrastructure.Game.Patches";

  [Suite("game patches: one folder, named groups, documented order")]
  public static void Run()
  {
    EveryPatchLivesInPatchesAndNamesItsGroup();
    GroupsRunInTheDocumentedOrder();
    BpmFollowsEveryHit();
    TrackpadPatchesApplyOnlyOnMac();
  }

  private static void EveryPatchLivesInPatchesAndNamesItsGroup()
  {
    List<Type> patches = PatchClasses();
    Check(patches.Count >= 60, "every patch class is found: " + patches.Count);
    foreach (Type patch in patches)
    {
      Check(patch.Namespace == PatchesNamespace, patch.FullName + " lives in Game/Patches");
      Check(patch.DeclaringType != null, patch.FullName + " sits in its game class's patch file");
      Check(patch.GetCustomAttribute<PatchGroupAttribute>() != null, patch.FullName + " names its group");
    }
  }

  private static void GroupsRunInTheDocumentedOrder()
  {
    // SkyHookManager.HookCallback: the chatter blocker before the input gate.
    Before(PatchGroupNames.ChatterBlocker, PatchGroupNames.Input);
    // scrPlanet.MoveToNextFloor: the overlay's floor values before record mode.
    Before(PatchGroupNames.Floor, PatchGroupNames.Recording);
    // SettingsMenu.UpdateSetting: the judgment text sync before the key limiter.
    Before(PatchGroupNames.JudgmentTextSync, PatchGroupNames.KeyLimiter);
    // scnEditor.Update: the input gate's prefix before the trackpad's.
    Before(PatchGroupNames.Input, PatchGroupNames.Trackpad);
  }

  /// <summary>
  /// TUFReplay's replays and renders hit through scrPlanet.SwitchChosen and never call
  /// scrPlayer.Hit; BPM and KPS stood still there while they hung on the latter.
  /// </summary>
  private static void BpmFollowsEveryHit()
  {
    Type patch = PatchClasses()
      .Single(type => type.GetCustomAttribute<PatchGroupAttribute>()?.Name == PatchGroupNames.Bpm);
    IList<CustomAttributeTypedArgument> target = patch
      .GetCustomAttributesData()
      .Single(data => data.AttributeType.FullName == "HarmonyLib.HarmonyPatch")
      .ConstructorArguments;
    Check((Type)target[0].Value == typeof(scrPlanet), "BPM hangs on the planet");
    Check((string)target[1].Value == "SwitchChosen", "BPM hangs on the call every hit makes");

    // Read from the result: the caller has not made it the chosen planet yet.
    ParameterInfo landed = patch
      .GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic)
      .GetParameters()
      .Single();
    Check(landed.Name == "__result", "BPM reads the planet that landed");
  }

  private static void TrackpadPatchesApplyOnlyOnMac()
  {
    foreach (Type patch in PatchClasses())
    {
      if (patch.GetCustomAttribute<PatchGroupAttribute>()?.Name != PatchGroupNames.Trackpad)
        continue;
      Check(
        patch.GetMethod("Prepare", BindingFlags.Static | BindingFlags.NonPublic) != null,
        patch.FullName + " checks the platform before patching"
      );
    }
  }

  private static List<Type> PatchClasses() =>
    typeof(GameHooks)
      .Assembly.GetTypes()
      .Where(type =>
        type.GetCustomAttributesData().Any(data => data.AttributeType.FullName == "HarmonyLib.HarmonyPatch")
      )
      .ToList();

  private static void Before(string first, string second) =>
    Check(
      string.CompareOrdinal(first, second) < 0,
      first + " is applied before " + second + ", as the patch files say"
    );
}
