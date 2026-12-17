using System;
using System.IO;
using Element.Application.ElementNoteMod;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>
/// What a file error means for the player: the disk is full, the folder can't
/// be written, or another program has the file open for a moment.
/// </summary>
internal static class ElementNoteModErrors
{
  // Windows error codes, the low half of an IOException's HResult; Mono maps
  // the matching Unix errors (ENOSPC, EACCES) onto the same codes.
  private const int AccessDenied = 5,
    SharingViolation = 32,
    LockViolation = 33,
    HandleDiskFull = 39,
    DiskFull = 112;

  // Left free beyond what a download and its unpacking take.
  public const long Margin = 16L * 1024 * 1024;

  public static bool IsDiskFull(IOException error) =>
    Code(error) is DiskFull or HandleDiskFull
    || error.Message.IndexOf("disk full", StringComparison.OrdinalIgnoreCase) >= 0
    || error.Message.IndexOf("no space left", StringComparison.OrdinalIgnoreCase) >= 0;

  public static bool IsAccessDenied(IOException error) => Code(error) == AccessDenied;

  public static bool IsInUse(IOException error) => Code(error) is SharingViolation or LockViolation;

  /// <summary>The cause of a failed write in <paramref name="folder"/>, or null when it is none of these.</summary>
  public static ElementNoteModException Writing(Exception error, string folder, long neededBytes)
  {
    if (error is UnauthorizedAccessException || (error is IOException denied && IsAccessDenied(denied)))
      return Locked(error);
    if (error is IOException full && IsDiskFull(full))
      return Full(folder, neededBytes, error);
    return null;
  }

  public static ElementNoteModException Locked(Exception error) =>
    new(ElementNoteModProblem.FolderLocked, "The Mods folder can't be written.", error);

  /// <summary>Not enough room: <paramref name="neededBytes"/> in all, what is free there already counted off.</summary>
  public static ElementNoteModException Full(string folder, long neededBytes, Exception error = null)
  {
    long free = DiskSpace.Free(folder);
    long missing = free >= 0 ? neededBytes + Margin - free : neededBytes;
    return new ElementNoteModException(
      new ElementNoteModFailure(ElementNoteModProblem.DiskFull)
      {
        NeededBytes = Math.Max(1024 * 1024, missing),
        Drive = DiskSpace.Letter(folder),
      },
      "Not enough free space for ElementNoteMod.",
      error
    );
  }

  private static int Code(IOException error) => error.HResult & 0xFFFF;
}
