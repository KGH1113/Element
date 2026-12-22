using System.Collections.Generic;
using System.Linq;
using System.Text;
using Element.Application.Judgement;
using Element.Domain.Judgement;
using Element.Domain.Overlay.Values;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Judgement;

/// <summary>The best X-Accuracy still possible: its arithmetic, the tiles left, and when it is read.</summary>
internal static class MaxXAccuracyTests
{
  [Suite("max X-Accuracy is what perfect hits on every tile left would end at, and never jumps on a perfect hit")]
  public static void Run()
  {
    Arithmetic();
    TilesLeft();
    ReadAtTheRightMoment();
    Shown();
  }

  private static void Arithmetic()
  {
    Equal(1f, MaxXAccuracy.Of(0, 0, 100, 1), 0f, "nothing judged yet: 100%");
    Equal(1f, MaxXAccuracy.Of(0, 0, 0, 1), 0f, "nothing to judge at all: 100%, as the game shows");
    Equal(1f, MaxXAccuracy.Of(40, 40, 60, 1), 0f, "all perfect so far: still 100%");
    Equal(
      .9975f,
      MaxXAccuracy.Of(39.75, 40, 60, 1),
      .000001f,
      "one Early Perfect in 100 tiles costs a quarter of a tile"
    );
    Equal(
      100.2f / 101f,
      MaxXAccuracy.Of(40.2, 41, 60, 1),
      .000001f,
      "a Too Early adds a judgment without passing a tile"
    );
    Equal(.975f, MaxXAccuracy.Of(39, 40, 0, 1), .000001f, "with no tile left it is the X-Accuracy itself");
    Equal(.99f * .9875f, MaxXAccuracy.Of(590, 600, 400, .9875), .000001f, "a checkpoint used can't be won back");
  }

  private static void TilesLeft()
  {
    // Tiles 3 and 6 are midspins, 8 plays by itself: the game leaves them out of the tiles to hit.
    List<int> tiles = new() { 1, 2, 4, 5, 7, 9 };
    Check(After(tiles, 0) == 6, "from the start every tile is left");
    Check(After(tiles, 4) == 3, "the tile the player stands on is done");
    Check(After(tiles, 6) == 2, "standing on a tile that isn't one to hit counts the ones after it");
    Check(After(tiles, 9) == 0 && After(tiles, 50) == 0, "nothing is left at the end");
    Check(MaxXAccuracy.CountAfter(tiles, tile => tile, 2, 5) == 2, "practice counts up to its last tile");
    Check(MaxXAccuracy.CountAfter(tiles, tile => tile, 7, 5) == 0, "a player past the last tile has none left");
    Check(After(new List<int>(), 0) == 0, "a level without tiles to hit has none left");
    List<int> many = Enumerable.Range(1, 5000).ToList();
    Check(
      Enumerable.Range(0, 5001).All(tile => After(many, tile) == 5000 - tile),
      "every place in a long level is right"
    );
  }

  // The game records a hit before the planet moves to the tile it hit.
  private static void ReadAtTheRightMoment()
  {
    Play play = new();
    MaxXAccuracyFeature feature = new(play, play.View);
    play.Tile = 70;
    feature.BeginRun(40);
    feature.Show();
    Check(play.LastTile == 40, "until the planet moves, the player is on the start tile, wherever the last play ended");

    int reads = play.Reads;
    feature.RegisterHit(HitMargin.XPerfect);
    Check(play.Reads == reads, "a hit that moves the planet on waits for the move");
    feature.LeaveStart();
    feature.Refresh();
    Check(play.Reads == reads + 1 && play.LastTile == null, "after the move the game knows the tile");
    feature.RegisterHit(HitMargin.TooEarly);
    Check(play.Reads == reads + 2, "a hit that keeps the player on the tile shows at once");

    feature.BeginRun(0);
    feature.LeaveStart();
    feature.Show();
    Check(play.LastTile == null, "a play that moved on while hidden is read from the game");
  }

  private static void Shown()
  {
    OverlayValues values = new();
    MaxXAccuracyValues view = new(values);
    view.Render(.99996f);
    Check(Text(values) == "99.99", "it is cut as X-Accuracy is, never rounded up to 100");
    view.Render(null);
    Check(Text(values) == null, "without a level it shows nothing");

    // The two read alike at the end of a play.
    StatusValues status = new(values);
    status.Render(default(Element.Domain.Status.StatusSnapshot).WithMetrics(0, 1, .987654f));
    view.Render(.987654f);
    values.TryGetNumber(OverlayValueId.Accuracy, out double accuracy);
    values.TryGetNumber(OverlayValueId.MaxAccuracy, out double max);
    Check(accuracy == max, "the same X-Accuracy is the same number, so a condition can compare them");
  }

  private static int After(List<int> tiles, int tile) => MaxXAccuracy.CountAfter(tiles, t => t, tile, int.MaxValue);

  private static string Text(OverlayValues values) =>
    values.TryGet(OverlayValueId.MaxAccuracy, out StringBuilder text) ? text.ToString() : null;

  private sealed class Play : IMaxXAccuracySource
  {
    public readonly NoView View = new();
    public int Tile;
    public int Reads;
    public int? LastTile;

    public float? Read(int? tile)
    {
      Reads++;
      LastTile = tile;
      return 1f;
    }

    public bool StaysOnTile(HitMargin hit) => hit == HitMargin.TooEarly;
  }

  private sealed class NoView : Element.Application.Overlay.IOverlayView<float?>
  {
    public void Show() { }

    public void Hide() { }

    public void Render(float? accuracy) { }

    public void Dispose() { }
  }
}
