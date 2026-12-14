using TMPro;

namespace Element.Presentation.Ui.Declarative;

/// <summary>
/// Korean lines in Element's screens break between words, as Korean is
/// written, instead of between any two syllables. TextMesh Pro has one switch
/// for this for the whole game; Element turns it on only while its own text is
/// measured and laid out, so the game's text stays as the game draws it.
/// </summary>
internal static class HangulWords
{
  /// <summary>Turns word breaks on; pass what it returns to <see cref="End"/>.</summary>
  public static bool Begin()
  {
    bool previous = TMP_Settings.useModernHangulLineBreakingRules;
    if (!previous)
      TMP_Settings.useModernHangulLineBreakingRules = true;
    return previous;
  }

  public static void End(bool previous)
  {
    if (!previous)
      TMP_Settings.useModernHangulLineBreakingRules = false;
  }
}
