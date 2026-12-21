using System.Collections.Generic;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Domain.ElementNoteMod;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.ElementNoteMod;

/// <summary>
/// ElementNote's old in-game viewers: who had one on screen, and their move to
/// ElementNoteMod elements in the same place and size, in every layout.
/// </summary>
internal static class ElementNoteViewerMoveTests
{
  [Suite("ElementNoteMod move: who had an ElementNote viewer, and each becomes an ElementNoteMod element in place")]
  public static void Run()
  {
    FindsTheViewersThatWereOn();
    MovesEachViewerInPlace();
    MovesLegacyViewersAndProfiles();
    HandsTheOldScaleToElementNoteMod();
    MovingTwiceChangesNothing();
  }

  private static void FindsTheViewersThatWereOn()
  {
    Check(!ElementNoteViewerMove.HadViewers(new ElementSettings()), "A new player had no ElementNote viewer.");
    Check(
      ElementNoteViewerMove.HadViewers(With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true))),
      "A hand viewer that is on counts."
    );
    Check(
      !ElementNoteViewerMove.HadViewers(
        With(
          Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", false),
          Viewer(OverlayElementKinds.FootKeyViewer, "dmnote-foot", false)
        )
      ),
      "Viewers turned off don't count."
    );
    Check(
      !ElementNoteViewerMove.HadViewers(
        With(new OverlayLayoutSettings { Id = "x", TemplateId = OverlayElementKinds.KeyViewer })
      ),
      "Element's own key viewer is not ElementNote's."
    );
    ElementSettings legacy = With(new OverlayLayoutSettings { Id = "dmnote-foot", Enabled = true });
    Check(
      ElementNoteViewerMove.HadViewers(legacy),
      "A viewer saved before kinds follows the old in-game switch when on."
    );
    legacy.ShowDmNoteInGame = false;
    Check(!ElementNoteViewerMove.HadViewers(legacy), "…and doesn't count when that switch was off.");
    ElementSettings profile = new();
    profile.Profiles.Add(
      new ElementProfile
      {
        Content = new ProfileContent
        {
          OverlayLayouts = new List<OverlayLayoutSettings> { Viewer(OverlayElementKinds.FootKeyViewer, "f", true) },
        },
      }
    );
    Check(ElementNoteViewerMove.HadViewers(profile), "A viewer in another profile counts too.");
  }

  private static void MovesEachViewerInPlace()
  {
    OverlayLayoutSettings hand = Viewer(OverlayElementKinds.HandKeyViewer, "native-hand:abc", true);
    hand.Customized = true;
    hand.Anchor = Anchor9.BottomLeft;
    hand.CenterX = .2f;
    hand.CenterY = .8f;
    hand.OffsetX = 16;
    hand.OffsetY = -24;
    hand.Scale = 1.4f;
    hand.LayoutVersion = 3;
    hand.Group = "group-1";
    hand.VisibleFormula = "playing";
    OverlayLayoutSettings text = new() { Id = "text-1", TemplateId = OverlayElementKinds.Text };
    OverlayLayoutSettings off = Viewer(OverlayElementKinds.FootKeyViewer, "native-foot:off", false);
    ElementSettings settings = With(text, hand, off);

    Equal(1, ElementNoteViewerMove.Move(settings));
    List<OverlayLayoutSettings> layouts = settings.OverlayLayouts;
    Equal(4, layouts.Count);
    Check(layouts[0] == text && layouts[1] == hand && layouts[3] == off, "Everything else stays where it was.");
    OverlayLayoutSettings moved = layouts[2];
    Equal("ElementNoteMod/viewer:native-hand:abc", moved.Id);
    Equal(ElementNoteModViewer.TemplateId, moved.TemplateId);
    Check(moved.Enabled, "The new viewer is on.");
    Check(!hand.Enabled && hand.TemplateId == OverlayElementKinds.HandKeyViewer, "The old one stays, turned off.");
    Check(!off.Enabled, "A viewer that was off stays off and gets no new one.");
    Check(
      moved.Customized
        && moved.Anchor == Anchor9.BottomLeft
        && moved.CenterX == .2f
        && moved.CenterY == .8f
        && moved.OffsetX == 16
        && moved.OffsetY == -24
        && moved.Scale == 1
        && moved.LayoutVersion == 3,
      "It keeps the place exactly, at scale 1 until ElementNoteMod works out the old size."
    );
    Check(moved.Group == "group-1" && moved.VisibleFormula == "playing", "It keeps its group and when it shows.");
    Equal("{\"Limb\":0,\"LegacyScale\":1.4}", moved.Mod.Data);
    Check(moved.Mod.Width > 0 && moved.Mod.Height > 0, "It has a size to show while ElementNoteMod isn't loaded yet.");
    Check(!settings.ShowDmNoteInGame, "The old in-game switch is off, so no old viewer comes back.");
  }

  private static void MovesLegacyViewersAndProfiles()
  {
    ElementSettings settings = With(new OverlayLayoutSettings { Id = "dmnote-foot", Enabled = true });
    List<OverlayLayoutSettings> other = new() { Viewer(OverlayElementKinds.HandKeyViewer, "h", true) };
    settings.Profiles.Add(new ElementProfile { Content = new ProfileContent { OverlayLayouts = other } });

    Equal(2, ElementNoteViewerMove.Move(settings));
    OverlayLayoutSettings old = settings.OverlayLayouts[0];
    Check(
      old.TemplateId == OverlayElementKinds.FootKeyViewer && !old.Enabled,
      "A viewer saved before kinds is kept as a foot viewer, off."
    );
    Equal("{\"Limb\":1,\"LegacyScale\":1}", settings.OverlayLayouts[1].Mod.Data);
    Equal(2, other.Count);
    Equal("ElementNoteMod/viewer:h", other[1].Id);
  }

  // The old viewers counted CSS pixels in desktop units, which only ElementNoteMod
  // can turn into layout units: the old scale goes to it as it was. A viewer
  // never moved comes back where the old ones started.
  private static void HandsTheOldScaleToElementNoteMod()
  {
    OverlayLayoutSettings placed = Viewer(OverlayElementKinds.HandKeyViewer, "placed", true);
    placed.Customized = true;
    placed.LayoutVersion = 1;
    placed.Anchor = Anchor9.Center;
    placed.OffsetX = 120;
    placed.OffsetY = 80;
    placed.Scale = .8f;
    placed.GrowFrom = OverlayGrowth.TopRight;
    OverlayLayoutSettings untouched = Viewer(OverlayElementKinds.FootKeyViewer, "untouched", true);
    ElementSettings settings = With(placed, untouched);

    Equal(2, ElementNoteViewerMove.Move(settings));
    OverlayLayoutSettings moved = settings.OverlayLayouts[1];
    Equal("{\"Limb\":0,\"LegacyScale\":0.8}", moved.Mod.Data);
    Equal(1f, moved.Scale, 0, "The element starts at scale 1.");
    Check(
      moved.Anchor == Anchor9.Center
        && moved.OffsetX == 120
        && moved.OffsetY == 80
        && moved.GrowFrom == OverlayGrowth.TopRight,
      "Its anchor, offsets and growth stay."
    );
    OverlayLayoutSettings foot = settings.OverlayLayouts[3];
    Check(
      foot.Customized
        && foot.LayoutVersion == 1
        && foot.Anchor == Anchor9.BottomLeft
        && foot.OffsetX == 425.44f
        && foot.OffsetY == -4.375f,
      "A viewer never moved comes back where the old foot viewer started."
    );
    Check(
      foot.Scale == 1 && foot.Mod.Data == "{\"Limb\":1,\"LegacyScale\":1}",
      "…with the old start's scale for ElementNoteMod."
    );
  }

  private static void MovingTwiceChangesNothing()
  {
    ElementSettings settings = With(Viewer(OverlayElementKinds.HandKeyViewer, "dmnote-hand", true));
    ElementNoteViewerMove.Move(settings);
    // Even if an old viewer were turned back on, its move is already there.
    settings.OverlayLayouts[0].Enabled = true;
    Equal(0, ElementNoteViewerMove.Move(settings));
    Equal(2, settings.OverlayLayouts.Count);
  }

  internal static OverlayLayoutSettings Viewer(string templateId, string id, bool enabled) =>
    new()
    {
      Id = id,
      TemplateId = templateId,
      Enabled = enabled,
    };

  internal static ElementSettings With(params OverlayLayoutSettings[] layouts)
  {
    ElementSettings settings = new();
    settings.OverlayLayouts.AddRange(layouts);
    return settings;
  }
}
