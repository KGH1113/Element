using System.Collections.Generic;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Domain.Layout;

namespace Element.Domain.ElementNoteMod;

/// <summary>
/// ElementNote's old in-game viewers (the hand and foot elements Element placed
/// for it) and their move to ElementNoteMod: who had one on screen, and turning
/// each into an ElementNoteMod element in the same place and size, in the
/// layouts in use and in every profile.
/// </summary>
internal static class ElementNoteViewerMove
{
  // The two viewers every layout had before each viewer was its own element.
  private const string LegacyHand = "dmnote-hand",
    LegacyFoot = "dmnote-foot";

  /// <summary>Whether any layout, the one in use or a profile's, shows an old ElementNote viewer.</summary>
  public static bool HadViewers(ElementSettings settings)
  {
    foreach (List<OverlayLayoutSettings> layouts in Layouts(settings))
    foreach (OverlayLayoutSettings layout in layouts)
      if (LimbOf(layout, settings.ShowDmNoteInGame) != null)
        return true;
    return false;
  }

  /// <summary>
  /// Puts an ElementNoteMod viewer right after each old viewer that was on, with
  /// its place, size, group and conditions, and turns the old one off. Running
  /// it again changes nothing. Returns how many viewers moved.
  /// </summary>
  /// <param name="scaleInLayoutUnits">
  /// What one unit of an old viewer's Scale is in 1080p layout units on this
  /// screen: the old viewers counted the page's CSS pixels in desktop units
  /// (points or DIPs), ElementNoteMod's count them in layout units, so the
  /// viewer comes back at the size the player saw.
  /// </param>
  public static int Move(ElementSettings settings, float scaleInLayoutUnits = 1)
  {
    bool legacy = settings.ShowDmNoteInGame;
    float unit = scaleInLayoutUnits > 0 && !float.IsInfinity(scaleInLayoutUnits) ? scaleInLayoutUnits : 1;
    int moved = 0;
    foreach (List<OverlayLayoutSettings> layouts in Layouts(settings))
      moved += Move(layouts, legacy, unit);
    // The hand and foot viewers a layout lacks would come back on otherwise.
    settings.ShowDmNoteInGame = false;
    return moved;
  }

  private static int Move(List<OverlayLayoutSettings> layouts, bool legacy, float unit)
  {
    int moved = 0;
    for (int i = 0; i < layouts.Count; i++)
    {
      OverlayLayoutSettings old = layouts[i];
      string limb = LimbOf(old, legacy);
      if (limb == null)
        continue;
      string id = ElementNoteModViewer.TemplateId + ":" + old.Id;
      if (layouts.Exists(layout => layout != null && layout.Id == id))
        continue;
      OverlayLayoutSettings viewer = old.Clone();
      viewer.Id = id;
      viewer.TemplateId = ElementNoteModViewer.TemplateId;
      viewer.Enabled = true;
      viewer.DefaultPlacement = string.Empty;
      viewer.Mod = ElementNoteModViewer.Settings(limb);
      // A viewer the player never moved sat where the old viewers start.
      if (!old.Customized)
      {
        viewer.CopyPlacementFrom(DefaultPlacement(limb));
        viewer.Customized = true;
      }
      viewer.Scale = PositiveScale(viewer.Scale) * unit;
      // An old viewer with no kind yet keeps the kind it had, turned off.
      if (string.IsNullOrEmpty(old.TemplateId))
        old.TemplateId =
          limb == ElementNoteModViewer.Foot ? OverlayElementKinds.FootKeyViewer : OverlayElementKinds.HandKeyViewer;
      old.Enabled = false;
      layouts.Insert(i + 1, viewer);
      i++;
      moved++;
    }
    return moved;
  }

  // The old viewer's original position, before the player moved it.
  private static OverlayLayoutSettings DefaultPlacement(string limb) =>
    new()
    {
      LayoutVersion = OverlayLayoutPosition.CurrentVersion,
      Anchor = Anchor9.BottomLeft,
      OffsetX = limb == ElementNoteModViewer.Foot ? 425.44f : 0,
      OffsetY = limb == ElementNoteModViewer.Foot ? -4.375f : -202.04f,
      Scale = 1,
    };

  private static float PositiveScale(float scale) => scale > 0 && !float.IsInfinity(scale) ? scale : 1;

  /// <summary>The limb an old viewer that is on shows; null for anything else.</summary>
  private static string LimbOf(OverlayLayoutSettings layout, bool legacy)
  {
    if (layout == null)
      return null;
    if (layout.TemplateId == OverlayElementKinds.HandKeyViewer)
      return layout.Enabled ? ElementNoteModViewer.Hand : null;
    if (layout.TemplateId == OverlayElementKinds.FootKeyViewer)
      return layout.Enabled ? ElementNoteModViewer.Foot : null;
    // Saved before each viewer was its own element: the one switch decided both.
    if (!string.IsNullOrEmpty(layout.TemplateId) || !legacy)
      return null;
    return layout.Id == LegacyHand ? ElementNoteModViewer.Hand
      : layout.Id == LegacyFoot ? ElementNoteModViewer.Foot
      : null;
  }

  private static IEnumerable<List<OverlayLayoutSettings>> Layouts(ElementSettings settings)
  {
    if (settings.OverlayLayouts != null)
      yield return settings.OverlayLayouts;
    if (settings.Profiles == null)
      yield break;
    foreach (ElementProfile profile in settings.Profiles)
    {
      ProfileContent content = profile?.Content;
      if (content?.OverlayLayouts != null && content.OverlayLayouts != settings.OverlayLayouts)
        yield return content.OverlayLayouts;
    }
  }
}
