using System;
using System.Globalization;
using Element.Application.ElementNoteMod;
using T = Element.Presentation.Localization.Strings.ElementNoteMod;

namespace Element.Presentation.ElementNoteMod;

/// <summary>Which of the move window's texts fits a state of the install, with its numbers written.</summary>
internal static class MoveWords
{
  // Names, the same in every language.
  public const string GitHub = "GitHub";
  public const string Element = "Element";

  /// <summary>The three things the install does, one per row.</summary>
  public static string Row(int row) =>
    row switch
    {
      MoveLook.Download => T.Steps.Download,
      MoveLook.Viewers => T.Steps.Viewers,
      _ => T.Steps.Restart,
    };

  /// <summary>The old viewers the player had on: hand, foot, or both.</summary>
  public static string Limbs(bool hand, bool foot) =>
    hand && foot ? T.Status.HandAndFoot
    : foot ? T.Status.Foot
    : T.Status.Hand;

  /// <summary>"24.1 / 38.6 MB", saying so the second time round.</summary>
  public static string Bytes(long received, long total, bool again)
  {
    if (total <= 0)
      return "";
    return again
      ? T.Status.ReceivedAgain(received: Megabytes(received), total: Megabytes(total))
      : T.Status.Received(received: Megabytes(received), total: Megabytes(total));
  }

  /// <summary>"38.6 MB".</summary>
  public static string Size(long bytes) => bytes <= 0 ? "" : T.Status.Size(Megabytes(bytes));

  /// <summary>The drive with its letter, or the Mac where drives have none.</summary>
  public static string Drive(string letter) => letter != null ? T.Places.Drive(letter) : T.Places.ThisMac;

  /// <summary>What happened, as the row says it.</summary>
  public static string Title(ElementNoteModProblem problem) =>
    problem switch
    {
      ElementNoteModProblem.Offline => T.Failures.Offline,
      ElementNoteModProblem.SiteBlocked => T.Failures.SiteBlocked,
      ElementNoteModProblem.ClockWrong => T.Failures.ClockWrong,
      ElementNoteModProblem.Interrupted => T.Failures.Interrupted,
      ElementNoteModProblem.SiteTrouble => T.Failures.SiteTrouble,
      ElementNoteModProblem.NotPublished => T.Failures.NotPublished,
      ElementNoteModProblem.NoMatchingVersion => T.Failures.NoMatchingVersion,
      ElementNoteModProblem.ElementTooOld => T.Failures.ElementTooOld,
      ElementNoteModProblem.Damaged => T.Failures.Damaged,
      ElementNoteModProblem.DiskFull => T.Failures.DiskFull,
      ElementNoteModProblem.FolderLocked => T.Failures.FolderLocked,
      ElementNoteModProblem.AntivirusRemoved => T.Failures.AntivirusRemoved,
      ElementNoteModProblem.LayoutNotSaved => T.Failures.LayoutNotSaved,
      _ => T.Failures.Unknown,
    };

  /// <summary>What the player can do about it, in one line, with the numbers that make it plain.</summary>
  public static string Fix(ElementNoteModFailure failure, int waitSeconds, bool windows) =>
    failure.Problem switch
    {
      ElementNoteModProblem.Offline => T.Advice.Offline,
      ElementNoteModProblem.SiteBlocked => T.Advice.SiteBlocked,
      ElementNoteModProblem.ClockWrong => T.Advice.ClockWrong,
      ElementNoteModProblem.Interrupted => T.Advice.Interrupted(Megabytes(failure.Received)),
      ElementNoteModProblem.SiteTrouble when waitSeconds > 0 => Wait(waitSeconds),
      ElementNoteModProblem.SiteTrouble => T.Advice.SiteTrouble,
      ElementNoteModProblem.NotPublished => T.Advice.NotPublished,
      ElementNoteModProblem.NoMatchingVersion => T.Advice.NoMatchingVersion,
      ElementNoteModProblem.ElementTooOld => T.Advice.ElementTooOld,
      ElementNoteModProblem.Damaged => T.Advice.Damaged,
      ElementNoteModProblem.DiskFull => Room(failure),
      ElementNoteModProblem.FolderLocked => windows ? T.Advice.FolderLockedWindows : T.Advice.FolderLockedMac,
      ElementNoteModProblem.AntivirusRemoved => T.Advice.AntivirusRemoved,
      ElementNoteModProblem.LayoutNotSaved => T.Advice.LayoutNotSaved,
      _ => T.Advice.Unknown,
    };

  /// <summary>"다시 시도 2:40": the button counting down GitHub's wait.</summary>
  public static string RetryIn(int seconds) =>
    T.Buttons.RetryIn(
      (seconds / 60).ToString(CultureInfo.InvariantCulture)
        + ":"
        + (seconds % 60).ToString("00", CultureInfo.InvariantCulture)
    );

  // GitHub's wait in minutes and seconds, leaving out whichever is zero.
  private static string Wait(int seconds)
  {
    int minutes = seconds / 60,
      rest = seconds % 60;
    if (minutes == 0)
      return T.Times.Seconds(rest);
    return rest == 0 ? T.Times.Minutes(minutes) : T.Times.MinutesAndSeconds(minutes: minutes, seconds: rest);
  }

  private static string Room(ElementNoteModFailure failure)
  {
    string amount = Math.Max(1, (long)Math.Ceiling(failure.NeededBytes / (1024d * 1024d)))
      .ToString(CultureInfo.InvariantCulture);
    return failure.Drive != null
      ? T.Advice.DiskFullDrive(amount: amount, drive: failure.Drive)
      : T.Advice.DiskFullMac(amount);
  }

  private static string Megabytes(long bytes) =>
    (bytes / (1024d * 1024d)).ToString("0.0", CultureInfo.InvariantCulture);
}
