using Element.Application.Layout;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Hud;
using Element.Presentation.OverlayEditor.Canvas.AddMenu;
using Element.Presentation.OverlayEditor.Canvas.ElementBar;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>
/// The game's own HUD pieces: they move at the game's size and are hidden,
/// never added or deleted, and nothing edits what they draw.
/// </summary>
internal sealed class GamePartKind : IElementKind
{
  public bool Owns(IOverlayLayoutTarget target) => target is GamePartTarget;

  public string Label(IOverlayLayoutTarget target) => NameOf(target?.Id);

  /// <summary>What players call the piece <paramref name="id"/>.</summary>
  public static string NameOf(string id) =>
    id switch
    {
      GameParts.BuildLabel => L("빌드 표시", "Build label"),
      GameParts.ErrorMeter => L("판정선", "Hit error meter"),
      GameParts.Otto => L("Otto", "Otto"),
      GameParts.NoFailButton => L("No Fail 버튼", "No Fail button"),
      GameParts.DifficultyButton => L("난이도 버튼", "Difficulty button"),
      _ => id ?? "",
    };

  public string KindName(IOverlayLayoutTarget target) => L("게임", "Game");

  // It only moves: the game sets its size.
  public bool SizedInEditor(IOverlayLayoutTarget target) => true;

  public string EditCaption => "";

  public bool EditsFromToolbar(IOverlayLayoutTarget target) => false;

  public bool HasRow => false;

  public AddMenuRow Row() => null;

  public bool Edit(IOverlayLayoutTarget target) => false;

  public ElementBarContent Bar(IOverlayLayoutTarget target) => null;

  public IContentEditor Editor => null;

  public void Dispose() { }
}
