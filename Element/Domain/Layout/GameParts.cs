using System.Collections.Generic;
using Element.Configuration.Overlay;

namespace Element.Domain.Layout;

/// <summary>
/// The pieces of the game's own HUD a layout can move and hide. Each has one
/// entry in the layout list that takes no place in its drawing order: the
/// game draws them, behind every element, so they are never stepped past,
/// grouped or deleted. An entry keeps how far
/// the piece is moved from where the game puts it (<see cref="OverlayLayoutSettings.OffsetX"/>
/// and <see cref="OverlayLayoutSettings.OffsetY"/>, in its own canvas's units, down
/// positive) and whether it shows (<see cref="OverlayLayoutSettings.Visible"/>).
/// </summary>
internal static class GameParts
{
  /// <summary>The build label, top right, on test branches: "Alpha Build".</summary>
  public const string BuildLabel = "game-build-label";

  /// <summary>The hit error meter, bottom middle.</summary>
  public const string ErrorMeter = "game-error-meter";

  /// <summary>The level editor's Otto, bottom right: it turns the autoplay on and off.</summary>
  public const string Otto = "game-otto";

  /// <summary>The level editor's No Fail button, left of Otto.</summary>
  public const string NoFailButton = "game-no-fail-button";

  /// <summary>The level editor's difficulty button, left of No Fail.</summary>
  public const string DifficultyButton = "game-difficulty-button";

  /// <summary>Every piece, in the order their entries are added.</summary>
  public static readonly IReadOnlyList<string> All = new[]
  {
    BuildLabel,
    ErrorMeter,
    Otto,
    NoFailButton,
    DifficultyButton,
  };

  public static bool Is(OverlayLayoutSettings layout) =>
    layout != null && OverlayElementKinds.IsGamePart(layout.TemplateId);

  /// <summary>
  /// Gives every piece its entry when the list doesn't have one yet, after the
  /// others, so the elements keep their places in the list; entries of pieces
  /// Element no longer has are dropped.
  /// </summary>
  public static void Sync(List<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return;
    layouts.RemoveAll(layout => Is(layout) && !Known(layout.Id));
    foreach (string id in All)
    {
      int index = IndexOf(layouts, id);
      if (index >= 0)
      {
        // An entry with another kind under the same id is not one of ours to fix.
        if (layouts[index] != null && layouts[index].TemplateId != OverlayElementKinds.GamePart)
          continue;
        layouts[index].Enabled = true;
        continue;
      }
      layouts.Add(New(id));
    }
  }

  /// <summary>Back where the game puts it, and shown.</summary>
  public static void Reset(OverlayLayoutSettings layout)
  {
    if (layout == null)
      return;
    layout.Enabled = true;
    layout.Customized = false;
    layout.OffsetX = layout.OffsetY = 0;
    layout.Visible = true;
    layout.VisibleFormula = string.Empty;
    layout.Group = layout.GroupName = string.Empty;
  }

  /// <summary>Whether <paramref name="layout"/> leaves the piece as the game draws it.</summary>
  public static bool Untouched(OverlayLayoutSettings layout) =>
    layout == null || (layout.OffsetX == 0 && layout.OffsetY == 0 && layout.Visible);

  /// <summary>How many entries of <paramref name="layouts"/> are overlay elements, not game pieces.</summary>
  public static int CountElements(IReadOnlyList<OverlayLayoutSettings> layouts)
  {
    int count = 0;
    if (layouts != null)
      foreach (OverlayLayoutSettings layout in layouts)
        if (layout != null && !Is(layout))
          count++;
    return count;
  }

  private static bool Known(string id)
  {
    foreach (string piece in All)
      if (piece == id)
        return true;
    return false;
  }

  private static OverlayLayoutSettings New(string id)
  {
    OverlayLayoutSettings layout = new() { Id = id, TemplateId = OverlayElementKinds.GamePart };
    Reset(layout);
    return layout;
  }

  private static int IndexOf(List<OverlayLayoutSettings> layouts, string id)
  {
    for (int i = 0; i < layouts.Count; i++)
      if (layouts[i] != null && layouts[i].Id == id)
        return i;
    return -1;
  }
}
