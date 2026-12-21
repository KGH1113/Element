using System.Collections.Generic;
using System.Linq;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Domain.Overlay.Defaults;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Layout;

internal static class GamePartsTests
{
  [Suite("the game's own HUD pieces each keep one entry, behind every element, never grouped or deleted")]
  public static void Run()
  {
    EveryLayoutHasEachPieceOnce();
    PiecesElementNoLongerHasAreDropped();
    OrderStepsIgnoreThePieces();
    PiecesJoinNoGroup();
    ResetAllPutsThemBack();
    PiecesAreNoElementsToCount();
  }

  private static OverlayLayoutSettings Item(string id) =>
    new()
    {
      Id = id,
      TemplateId = OverlayElementKinds.Text,
      Enabled = true,
    };

  private static List<OverlayLayoutSettings> Pieces(List<OverlayLayoutSettings> layouts) =>
    layouts.Where(GameParts.Is).ToList();

  private static string Elements(List<OverlayLayoutSettings> layouts) =>
    string.Join(",", layouts.Where(l => !GameParts.Is(l)).Select(l => l.Id));

  private static void EveryLayoutHasEachPieceOnce()
  {
    ElementSettings settings = new()
    {
      SettingsVersion = ElementSettings.CurrentSettingsVersion,
      OverlayLayouts = new() { Item("a"), Item("b") },
    };
    SettingsMigrator.Migrate(settings);
    SettingsMigrator.Migrate(settings);
    List<OverlayLayoutSettings> pieces = Pieces(settings.OverlayLayouts);
    Check(
      pieces.Select(p => p.Id).SequenceEqual(GameParts.All),
      "loading gives each piece one entry, once: " + string.Join(",", pieces.Select(p => p.Id))
    );
    Check(
      settings.OverlayLayouts[0].Id == "a" && settings.OverlayLayouts[1].Id == "b",
      "the elements keep their places in the list"
    );
    Check(
      pieces.All(p => p.Enabled && p.Visible && !p.Customized && p.OffsetX == 0 && p.OffsetY == 0),
      "a new piece stands where the game puts it, shown"
    );
  }

  private static void PiecesElementNoLongerHasAreDropped()
  {
    List<OverlayLayoutSettings> layouts = new()
    {
      Item("a"),
      new()
      {
        Id = "game-difficulty",
        TemplateId = OverlayElementKinds.GamePart,
        OffsetX = -320,
        Customized = true,
      },
      Item("game-old"),
    };
    GameParts.Sync(layouts);
    Check(
      Pieces(layouts).Select(p => p.Id).SequenceEqual(GameParts.All),
      "a piece Element no longer has loses its entry: " + string.Join(",", Pieces(layouts).Select(p => p.Id))
    );
    Check(Elements(layouts) == "a,game-old", "an element is kept, whatever its id: " + Elements(layouts));
  }

  private static void OrderStepsIgnoreThePieces()
  {
    List<OverlayLayoutSettings> layouts = new() { Item("a"), Item("b") };
    GameParts.Sync(layouts);
    Check(
      LayoutLayers.Step(layouts, new[] { "a" }, true, _ => true) && Elements(layouts) == "b,a",
      "one step forward passes the next element, not a piece of the game: " + Elements(layouts)
    );
    Check(
      LayoutLayers.Step(layouts, new[] { "a" }, false, _ => true) && Elements(layouts) == "a,b",
      "and one step back passes it again: " + Elements(layouts)
    );
    Check(!LayoutLayers.ToEnd(layouts, new[] { "a" }, false), "the back-most element is already at the back");
    Check(
      !LayoutLayers.Step(layouts, new[] { GameParts.ErrorMeter }, true, _ => true),
      "a piece of the game takes no step"
    );
    LayoutLayers.PlaceInFrontOf(layouts, new[] { GameParts.BuildLabel, "b" }, null);
    Check(Elements(layouts) == "b,a", "a piece carried with an element stays: " + Elements(layouts));
    Check(Pieces(layouts).Count == GameParts.All.Count, "every piece is still in the list");
  }

  private static void PiecesJoinNoGroup()
  {
    List<OverlayLayoutSettings> layouts = new() { Item("a"), Item("b") };
    GameParts.Sync(layouts);
    Check(
      LayoutGroups.Make(layouts, new[] { "a", GameParts.DifficultyButton }, "x") == null,
      "an element and a piece make no group"
    );
    string group = LayoutGroups.Make(layouts, new[] { "a", "b", GameParts.DifficultyButton }, "x");
    Check(group != null, "two elements still make one");
    LayoutGroups.Assign(layouts, GameParts.DifficultyButton, group);
    Check(Pieces(layouts).All(p => string.IsNullOrEmpty(p.Group)), "no piece is in a group");
  }

  private static void ResetAllPutsThemBack()
  {
    List<OverlayLayoutSettings> layouts = new();
    GameParts.Sync(layouts);
    OverlayLayoutSettings meter = layouts.Find(l => l.Id == GameParts.ErrorMeter);
    meter.OffsetX = 120;
    meter.OffsetY = -40;
    meter.Customized = true;
    meter.Visible = false;
    layouts.Remove(layouts.Find(l => l.Id == GameParts.NoFailButton));
    OverlayElementDefaults.Restore(layouts, null);
    meter = layouts.Find(l => l.Id == GameParts.ErrorMeter);
    Check(
      meter.Enabled && meter.Visible && !meter.Customized && meter.OffsetX == 0 && meter.OffsetY == 0,
      "Reset all puts a moved, hidden piece back where the game puts it, shown"
    );
    Check(Pieces(layouts).Count == GameParts.All.Count, "and gives back a missing piece");
  }

  private static void PiecesAreNoElementsToCount()
  {
    List<OverlayLayoutSettings> layouts = new() { Item("a") };
    GameParts.Sync(layouts);
    Check(GameParts.CountElements(layouts) == 1, "a profile counts its elements, not the game's pieces");
  }
}
