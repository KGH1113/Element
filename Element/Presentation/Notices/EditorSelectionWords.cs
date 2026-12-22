using System.Globalization;
using Element.Application.Gameplay;
using T = Element.Presentation.Localization.Strings.Gameplay.SelectionLabel;

namespace Element.Presentation.Notices;

/// <summary>The words of the level editor's label over a selection, with its numbers written.</summary>
internal sealed class EditorSelectionWords : IEditorSelectionWords
{
  public string Angle(double degrees) => T.Angle(Number(degrees, "0.####"));

  public string Beats(double beats)
  {
    string number = Number(beats, "0.####");
    return number == "1" ? T.OneBeat : T.Beats(number);
  }

  public string Tiles(int count) => T.Tiles(count);

  public string Duration(double seconds) => T.Duration(Number(seconds, "0.######"));

  private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
}
