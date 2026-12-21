namespace Element.Application.Layout;

/// <summary>
/// A layout target that can't be deleted, only hidden: one of the game's own
/// HUD pieces. The layout editor's Delete leaves it, and its Hide button stands
/// where Delete is.
/// </summary>
internal interface IHideableLayoutTarget : IOverlayLayoutTarget
{
  /// <summary>Hidden: the game doesn't draw it, and the layout editor draws it faint.</summary>
  bool Hidden { get; }

  /// <summary>Hides or shows it; the editor commits the step.</summary>
  void SetHidden(bool hidden);
}
