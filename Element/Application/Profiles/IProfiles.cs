using System.Collections.Generic;
using System.Threading.Tasks;
using Element.Configuration.Profiles;

namespace Element.Application.Profiles;

/// <summary>Profiles as the settings window sees them.</summary>
internal interface IProfiles
{
  IReadOnlyList<ElementProfile> Profiles { get; }
  ElementProfile Active { get; }
  bool CanDelete { get; }

  /// <summary>False where the mod has no system file window, so import and export are hidden.</summary>
  bool FilesSupported { get; }

  /// <summary>The name a profile is shown and exported by.</summary>
  string NameOf(ElementProfile profile);
  ProfileSummary Summarize(ElementProfile profile);
  bool ValidateName(string name, string exceptId, out ProfileNameProblem problem);
  ProfileOutcome Switch(string id);

  /// <summary>A new profile with a first start's values, which becomes the profile in use.</summary>
  ProfileOutcome Create(string name);

  /// <summary>A copy of a profile next to it; the profile in use stays.</summary>
  ProfileOutcome Duplicate(string id, string name);
  ProfileOutcome Rename(string id, string name);
  ProfileOutcome Delete(string id);

  /// <summary>Asks for a profile file, then adds it and switches to it.</summary>
  /// <param name="fileType">What the file window calls a profile file.</param>
  ProfileOutcome Import(string dialogTitle, string fileType);

  Task<ProfileOutcome> Export(string id, string dialogTitle, string fileType);
}
