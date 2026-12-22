using Element.Application.Updates;
using T = Element.Presentation.Localization.Strings.Updates.Status;

namespace Element.Presentation.Notices;

/// <summary>One line for Settings and the UMM mod list: what happened to updates, and what to do about it.</summary>
internal static class UpdateStatusText
{
  public static string For(IModUpdates updates)
  {
    if (updates == null)
      return T.Unavailable;
    if (!updates.AutomaticUpdates)
      return T.Off;
    ModUpdateStatus status = updates.Status;
    return status.State switch
    {
      ModUpdateState.Updated => T.Updated(status.Version),
      ModUpdateState.UpToDate => T.Latest(status.Version),
      ModUpdateState.Downloading => T.Downloading(status.Target),
      ModUpdateState.Ready => T.Ready(status.Target),
      ModUpdateState.Skipped => T.Skipped(current: status.Version, failed: status.Target),
      ModUpdateState.Failed => FailureText(status.Error),
      ModUpdateState.Off => T.TurnedOn,
      ModUpdateState.Development => T.Development,
      _ => T.Unchecked,
    };
  }

  private static string FailureText(ModUpdateError error) =>
    error switch
    {
      ModUpdateError.Network => T.Offline,
      ModUpdateError.Damaged => T.Damaged,
      ModUpdateError.Disk => T.NotSaved,
      _ => T.Failed,
    };
}
