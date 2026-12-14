using Element.Presentation.Ui.Theme;

namespace Element.Presentation.Notices;

/// <summary>What ADOFAI's Key Limiter row in the pause settings says while Element's keys apply.</summary>
internal static class KeyLimiterMenuText
{
  public static string Label => UiLocale.L("Element 키", "Element keys");

  public static string Description =>
    UiLocale.L("오버레이에 놓인 키뷰어의 키만 입력돼요.", "Only keys from the viewers on your overlay are accepted.");
}
