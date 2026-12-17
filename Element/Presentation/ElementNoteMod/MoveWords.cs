using System;
using System.Globalization;
using Element.Application.ElementNoteMod;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.ElementNoteMod;

/// <summary>What the move window says, in the words the player chose: one place for every sentence it shows.</summary>
internal static class MoveWords
{
  // The ask's title breaks where the mock-up breaks it.
  public static string AskTitle =>
    L("ElementNote 키뷰어가\nElementNoteMod로 옮겨졌어요", "ElementNote's key viewer\nmoved to ElementNoteMod");

  public static string InstallingTitle => L("ElementNoteMod 설치 중", "Installing ElementNoteMod");

  public static string StoppedTitle => L("ElementNoteMod 설치가 멈췄어요", "ElementNoteMod's install stopped");

  public static string InstalledTitle => L("ElementNoteMod를 설치했어요", "ElementNoteMod is installed");

  public static string RestartTitle => L("얼불춤을 다시 켜주세요", "Please restart ADOFAI");

  /// <summary>The three things the install does, one per row.</summary>
  public static string Row(int row) =>
    row switch
    {
      0 => L("ElementNoteMod 받기", "Download ElementNoteMod"),
      1 => L("키뷰어를 쓰던 자리에", "Key viewers back in place"),
      _ => L("얼불춤 다시 켜기", "Restart ADOFAI"),
    };

  public static string Source => "GitHub";

  /// <summary>The old viewers the player had on: hand, foot, or both.</summary>
  public static string Limbs(bool hand, bool foot) =>
    hand && foot ? L("손 · 발", "Hand · Foot")
    : foot ? L("발", "Foot")
    : L("손", "Hand");

  public static string Connecting => L("연결 중", "Connecting");

  public static string Checking => L("확인 중", "Checking");

  public static string Unpacking => L("넣는 중", "Unpacking");

  /// <summary>"다시 연결 중 1/2": trying again by itself.</summary>
  public static string Reconnecting(int attempt) => L("다시 연결 중 ", "Reconnecting ") + attempt + "/2";

  /// <summary>"24.1 / 38.6 MB", after "다시 받는 중 · " the second time.</summary>
  public static string Bytes(long received, long total, bool again) =>
    total <= 0 ? "" : (again ? L("다시 받는 중 · ", "Again · ") : "") + Megabytes(received) + " / " + Megabytes(total) + " MB";

  /// <summary>"38.6 MB".</summary>
  public static string Size(long bytes) => bytes <= 0 ? "" : Megabytes(bytes) + " MB";

  public static string GitHub => "GitHub";

  public static string Internet => L("인터넷", "Internet");

  public static string ThisComputer => L("이 컴퓨터", "This computer");

  public static string NoNetwork => L("연결 없음", "No network");

  public static string Clock => L("시계", "Clock");

  public static string ModsFolder => L("Mods 폴더", "Mods folder");

  public static string Downloaded => L("받은 파일", "Downloaded file");

  public static string Antivirus => L("백신", "Antivirus");

  public static string Element => "Element";

  /// <summary>"C 드라이브", or "이 Mac" where drives have no letters.</summary>
  public static string Drive(string letter) =>
    letter != null ? L(letter + " 드라이브", "Drive " + letter) : L("이 Mac", "This Mac");

  /// <summary>What happened, as the row says it.</summary>
  public static string Title(ElementNoteModProblem problem) =>
    problem switch
    {
      ElementNoteModProblem.Offline => L("인터넷이 끊겨 있어요", "You're offline"),
      ElementNoteModProblem.SiteBlocked => L("GitHub에 들어가지 못했어요", "Couldn't reach GitHub"),
      ElementNoteModProblem.ClockWrong => L("컴퓨터 시계가 맞지 않아요", "Your computer's clock is off"),
      ElementNoteModProblem.Interrupted => L("받는 중에 연결이 끊겼어요", "The download was cut off"),
      ElementNoteModProblem.SiteTrouble => L("GitHub에 잠깐 문제가 생겼어요", "GitHub is having trouble"),
      ElementNoteModProblem.NotPublished => L("아직 ElementNoteMod가 올라오지 않았어요", "ElementNoteMod isn't out yet"),
      ElementNoteModProblem.NoMatchingVersion => L("이 Element에 맞는 파일이 아직 없어요", "No ElementNoteMod fits this Element yet"),
      ElementNoteModProblem.ElementTooOld => L("Element를 업데이트하면 받을 수 있어요", "Update Element to get it"),
      ElementNoteModProblem.Damaged => L("받은 파일이 망가져 있었어요", "The download arrived broken"),
      ElementNoteModProblem.DiskFull => L("저장 공간이 모자라요", "Not enough space"),
      ElementNoteModProblem.FolderLocked => L("Mods 폴더에 파일을 넣을 수 없어요", "Files can't go into the Mods folder"),
      ElementNoteModProblem.AntivirusRemoved => L("백신이 ElementNoteMod 파일을 지웠어요", "Your antivirus removed ElementNoteMod"),
      ElementNoteModProblem.LayoutNotSaved => L("키뷰어 위치를 저장하지 못했어요", "Couldn't save your key viewers' places"),
      _ => L("ElementNoteMod를 설치하지 못했어요", "Couldn't install ElementNoteMod"),
    };

  /// <summary>What the player can do about it, in one line, with the numbers that make it plain.</summary>
  public static string Fix(ElementNoteModFailure failure, int waitSeconds, bool windows) =>
    failure.Problem switch
    {
      ElementNoteModProblem.Offline => L("연결되면 바로 이어서 받아요", "It goes on as soon as you're connected"),
      ElementNoteModProblem.SiteBlocked => L(
        "다른 와이파이나 핫스팟에서 다시 시도할 수 있어요",
        "You can try again on another Wi-Fi or a hotspot"
      ),
      ElementNoteModProblem.ClockWrong => L("날짜와 시간을 맞추면 받을 수 있어요", "Set the date and time, and it can download"),
      ElementNoteModProblem.Interrupted => L(
        Megabytes(failure.Received) + " MB까지 받아 두었어요. 이어서 받을 수 있어요",
        Megabytes(failure.Received) + " MB is saved. You can pick up from there"
      ),
      ElementNoteModProblem.SiteTrouble when waitSeconds > 0 => L(
        Wait(waitSeconds) + " 뒤에 다시 받을 수 있어요",
        "You can try again in " + Wait(waitSeconds)
      ),
      ElementNoteModProblem.SiteTrouble => L("잠시 뒤에 다시 받을 수 있어요", "You can try again in a moment"),
      ElementNoteModProblem.NotPublished => L(
        "올라오면 게임을 켤 때 다시 알려 드려요",
        "We'll tell you at game start once it's out"
      ),
      ElementNoteModProblem.NoMatchingVersion => L(
        "맞는 ElementNoteMod가 올라오면 다시 알려 드려요",
        "We'll tell you once a matching one is out"
      ),
      ElementNoteModProblem.ElementTooOld => L("게임을 다시 켜면 새 Element로 바뀌어요", "Restarting the game updates Element"),
      ElementNoteModProblem.Damaged => L("처음부터 다시 받을 수 있어요", "You can download it again from the start"),
      ElementNoteModProblem.DiskFull => Room(failure),
      ElementNoteModProblem.FolderLocked => windows
        ? L("얼불춤을 관리자 권한으로 켜면 넣을 수 있어요", "Run ADOFAI as administrator to put them in")
        : L("Mods 폴더에 쓰기 권한을 주면 넣을 수 있어요", "Allow writing to the Mods folder to put them in"),
      ElementNoteModProblem.AntivirusRemoved => L(
        "백신에서 ElementNoteMod를 허용하면 설치할 수 있어요",
        "Allow ElementNoteMod in your antivirus, then try again"
      ),
      ElementNoteModProblem.LayoutNotSaved => L("위치만 다시 저장할 수 있어요", "You can save just the places again"),
      _ => L(
        "계속 안 되면 오류 내용을 복사해서 물어볼 수 있어요",
        "If it keeps failing, copy the error and ask about it"
      ),
    };

  public static string Later => L("나중에", "Later");

  public static string Install => L("ElementNoteMod 설치", "Install ElementNoteMod");

  public static string Cancel => L("취소", "Cancel");

  public static string Close => L("닫기", "Close");

  public static string Continue => L("계속하기", "Continue");

  public static string Retry => L("다시 시도", "Try again");

  /// <summary>"다시 시도 2:40": the button counting down GitHub's wait.</summary>
  public static string RetryIn(int seconds) =>
    Retry + " " + (seconds / 60).ToString(CultureInfo.InvariantCulture) + ":" + (seconds % 60).ToString("00", CultureInfo.InvariantCulture);

  public static string Resume => L("이어 받기", "Resume");

  public static string Redownload => L("다시 받기", "Download again");

  public static string Quit => L("얼불춤 끄기", "Quit ADOFAI");

  public static string Resave => L("위치 다시 저장", "Save again");

  /// <summary>The copy button's hint.</summary>
  public static string CopyError => L("오류 내용 복사", "Copy the error");

  // "8분 3초", "40초".
  private static string Wait(int seconds)
  {
    int minutes = seconds / 60,
      rest = seconds % 60;
    if (minutes == 0)
      return L(rest + "초", rest + " s");
    return rest == 0 ? L(minutes + "분", minutes + " min") : L(minutes + "분 " + rest + "초", minutes + " min " + rest + " s");
  }

  private static string Room(ElementNoteModFailure failure)
  {
    string amount = Math.Max(1, (long)Math.Ceiling(failure.NeededBytes / (1024d * 1024d))).ToString(CultureInfo.InvariantCulture) + " MB";
    return failure.Drive != null
      ? L(failure.Drive + " 드라이브를 " + amount + " 비우면 설치할 수 있어요", "Free up " + amount + " on drive " + failure.Drive + " to install")
      : L("이 Mac에서 " + amount + "를 비우면 설치할 수 있어요", "Free up " + amount + " on this Mac to install");
  }

  private static string Megabytes(long bytes) =>
    (bytes / (1024d * 1024d)).ToString("0.0", CultureInfo.InvariantCulture);
}
