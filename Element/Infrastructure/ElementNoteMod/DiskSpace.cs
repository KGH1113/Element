using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>Room left where a folder is, and the name players know that place by.</summary>
internal static class DiskSpace
{
  /// <summary>Bytes free on the drive or volume that holds <paramref name="path"/>; -1 when it can't be told.</summary>
  public static long Free(string path)
  {
    try
    {
      DriveInfo drive = DriveOf(path);
      return drive != null && drive.IsReady ? drive.AvailableFreeSpace : -1;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
    {
      return -1;
    }
  }

  /// <summary>The Windows drive letter of <paramref name="path"/>, such as "C"; null elsewhere.</summary>
  public static string Letter(string path)
  {
    if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
      return null;
    try
    {
      string root = Path.GetPathRoot(Path.GetFullPath(path)) ?? "";
      return root.Length >= 2 && root[1] == ':' ? char.ToUpperInvariant(root[0]).ToString() : null;
    }
    catch (Exception exception) when (exception is ArgumentException or NotSupportedException or IOException)
    {
      return null;
    }
  }

  // The mounted drive whose root is the longest start of the path.
  private static DriveInfo DriveOf(string path)
  {
    string full = Path.GetFullPath(path);
    StringComparison comparison = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
      ? StringComparison.OrdinalIgnoreCase
      : StringComparison.Ordinal;
    DriveInfo best = null;
    int bestLength = -1;
    foreach (DriveInfo drive in DriveInfo.GetDrives())
    {
      string root;
      try
      {
        root = drive.RootDirectory.FullName;
      }
      catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
      {
        continue;
      }
      if (root.Length > bestLength && full.StartsWith(root, comparison))
      {
        best = drive;
        bestLength = root.Length;
      }
    }
    return best;
  }
}
