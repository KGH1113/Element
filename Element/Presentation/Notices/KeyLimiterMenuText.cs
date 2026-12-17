using Element.Presentation.Ui.Theme;

namespace Element.Presentation.Notices;

/// <summary>What ADOFAI's Key Limiter row in the pause settings says while Element's keys apply.</summary>
internal static class KeyLimiterMenuText
{
  public static string Label => "Element Keys";

  public static string Description =>
    UiLocale.L(
      "Element 키뷰어의 일반 키만 허용합니다. Element → 일반에서 끌 수 있습니다.",
      "Only regular keys from Element viewers are allowed. Turn this off in Element → General."
    );
}
