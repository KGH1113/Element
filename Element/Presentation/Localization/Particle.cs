namespace Element.Presentation.Localization;

/// <summary>
/// The Korean particle that fits a name put into a sentence: 콤보를, 판정을.
/// A text asks for one with <c>{{name|을/를}}</c>.
/// </summary>
internal static class Particle
{
  // How the digits are read: 영 일 이 삼 사 오 육 칠 팔 구.
  private const string ClosedDigits = "013678",
    RieulDigits = "178";

  // Latin letters whose sound closes the syllable when a word ends in them.
  private const string ClosedLetters = "lmn";

  /// <param name="name">The words the particle follows.</param>
  /// <param name="closed">After a syllable with a final consonant: 을, 은, 이, 과, 으로.</param>
  /// <param name="open">After one without: 를, 는, 가, 와, 로.</param>
  public static string For(string name, string closed, string open)
  {
    char last = LastSpoken(name);
    // 으로 is 로 after ㄹ as well: 저장공간 1로.
    if (closed == "으로" && EndsInRieul(last))
      return open;
    return IsClosed(last) ? closed : open;
  }

  // The last letter that is read out; quotes and brackets around a name are not.
  private static char LastSpoken(string name)
  {
    for (int i = (name?.Length ?? 0) - 1; i >= 0; i--)
      if (char.IsLetterOrDigit(name[i]))
        return char.ToLowerInvariant(name[i]);
    return '\0';
  }

  private static bool IsClosed(char last) =>
    IsSyllable(last)
      ? (last - '가') % 28 != 0
      : ClosedDigits.IndexOf(last) >= 0 || ClosedLetters.IndexOf(last) >= 0;

  private static bool EndsInRieul(char last) =>
    IsSyllable(last) ? (last - '가') % 28 == 8 : RieulDigits.IndexOf(last) >= 0 || last == 'l';

  private static bool IsSyllable(char letter) => letter >= '가' && letter <= '힣';
}
