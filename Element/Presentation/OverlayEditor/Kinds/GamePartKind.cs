using Element.Application.Layout;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Hud;
using Element.Presentation.OverlayEditor.Canvas.AddMenu;
using Element.Presentation.OverlayEditor.Canvas.ElementBar;
using T = Element.Presentation.Localization.Strings.Elements;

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
      GameParts.BuildLabel => T.Game.BuildLabel,
      GameParts.ErrorMeter => T.Game.ErrorMeter,
      GameParts.Otto => T.Game.Otto,
      GameParts.NoFailButton => T.Game.NoFailButton,
      GameParts.DifficultyButton => T.Game.DifficultyButton,
      _ => id ?? "",
    };

  public string KindName(IOverlayLayoutTarget target) => T.Game.Kind;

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
