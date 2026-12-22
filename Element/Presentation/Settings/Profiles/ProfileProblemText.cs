using Element.Application.Profiles;
using Element.Configuration.Profiles;
using T = Element.Presentation.Localization.Strings.Profiles;

namespace Element.Presentation.Settings.Profiles;

/// <summary>Profile problems in the player's terms: what happened and what to do next.</summary>
internal static class ProfileProblemText
{
  /// <summary>Why a name can't be used, while it is still being typed.</summary>
  [ElementUI.Pure]
  public static string Name(ProfileNameProblem problem) =>
    problem switch
    {
      ProfileNameProblem.Empty => T.NameProblem.Empty,
      ProfileNameProblem.TooLong => T.NameProblem.TooLong(ElementProfile.MaximumNameLength),
      _ => T.NameProblem.Taken,
    };

  /// <summary>Why a finished rename kept the old name.</summary>
  public static string Rename(ProfileNameProblem problem) =>
    problem switch
    {
      ProfileNameProblem.Empty => T.RenameProblem.Empty,
      ProfileNameProblem.TooLong => T.RenameProblem.TooLong(ElementProfile.MaximumNameLength),
      _ => T.RenameProblem.Taken,
    };

  public static string For(ProfileOutcome outcome, ProfileAction action) =>
    outcome.Problem switch
    {
      ProfileProblem.NotProfile => T.Problem.NotProfile(ProfileFile.Extension),
      ProfileProblem.NewerVersion => string.IsNullOrEmpty(outcome.Detail)
        ? T.Problem.NewerElement
        : T.Problem.NewerVersion(outcome.Detail),
      ProfileProblem.TooLarge => T.Problem.TooLarge,
      ProfileProblem.ReadFailed => T.Problem.ReadFailed,
      ProfileProblem.WriteFailed => T.Problem.WriteFailed,
      ProfileProblem.DialogUnavailable => T.Problem.DialogUnavailable,
      ProfileProblem.LastProfile => T.Problem.LastProfile,
      ProfileProblem.Missing => T.Problem.Missing,
      _ => action switch
      {
        ProfileAction.Import => T.Problem.ImportDamaged,
        ProfileAction.Export => T.Problem.ExportFailed,
        ProfileAction.Save => T.Problem.CreateFailed,
        ProfileAction.Delete => T.Problem.DeleteFailed,
        _ => T.Problem.SwitchFailed,
      },
    };
}
