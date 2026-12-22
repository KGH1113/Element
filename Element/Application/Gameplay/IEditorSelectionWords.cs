namespace Element.Application.Gameplay;

/// <summary>What the level editor's label over a selection says, in the language shown.</summary>
internal interface IEditorSelectionWords
{
  string Angle(double degrees);
  string Beats(double beats);
  string Tiles(int count);
  string Duration(double seconds);
}
