using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.ElementNoteMod;

/// <summary>What the move window says, step by step, in the words the player chose.</summary>
internal static class MoveWords
{
  public static string AskTitle =>
    L("ElementNote 키뷰어가 별도 모드로 옮겨졌어요", "ElementNote's key viewer moved to its own mod");

  public static string AskBody =>
    L(
      "ElementNote 키뷰어를 게임 안에서 표시하는 기능이 ElementNoteMod라는 별도 모드로 옮겨졌어요. 설치하면 쓰던 키뷰어가 그 자리에 그대로 돌아와요.",
      "Showing ElementNote's key viewer in the game is now a separate mod called ElementNoteMod. Install it and the key viewers you used come back right where they were."
    );

  public static string Later => L("나중에", "Later");

  public static string Install => L("ElementNoteMod 설치", "Install ElementNoteMod");

  public static string InstallingTitle => L("ElementNoteMod 설치 중", "Installing ElementNoteMod");

  public static string InstalledTitle => L("ElementNoteMod를 설치했어요", "ElementNoteMod is installed");

  public static string InstalledBody =>
    L(
      "얼불춤을 다시 켜면 게임 안에 ElementNote 키뷰어가 다시 보여요.",
      "Restart ADOFAI and ElementNote's key viewer shows in the game again."
    );

  public static string Quit => L("얼불춤 끄기", "Quit ADOFAI");

  public static string FailedTitle => L("ElementNoteMod를 받지 못했어요", "Couldn't download ElementNoteMod");

  public static string FailedBody =>
    L("인터넷 연결을 확인한 뒤 다시 시도해 주세요.", "Check your internet connection and try again.");

  public static string Close => L("닫기", "Close");

  public static string Retry => L("다시 시도", "Try again");

  /// <summary>"24.1 / 38.6 MB": what has arrived of the package.</summary>
  [ElementUI.Pure]
  public static string Bytes(long received, long total) =>
    total <= 0 ? "" : Megabytes(received) + " / " + Megabytes(total) + " MB";

  private static string Megabytes(long bytes) =>
    (bytes / (1024d * 1024d)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
}
