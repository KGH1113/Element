using System;
using System.Collections.Generic;
using Element.Application.Settings;
using Element.Configuration;
using Element.Configuration.Profiles;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;

namespace Element.Application.Profiles;

/// <summary>
/// The profiles kept in <see cref="ElementSettings"/>. The live settings always
/// belong to the active profile; switching stores them in that profile and puts
/// the chosen profile's values in their place. No files, no UI.
/// </summary>
internal sealed class ProfileLibrary
{
  private readonly ElementSettings _settings;

  private readonly Func<string> _defaultName;

  /// <param name="defaultName">
  /// What the unnamed profile, the one made for the settings a player already
  /// has, is called now. It is asked each time and never saved.
  /// </param>
  public ProfileLibrary(ElementSettings settings, Func<string> defaultName)
  {
    _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    _defaultName = defaultName ?? throw new ArgumentNullException(nameof(defaultName));
    Repair();
  }

  public IReadOnlyList<ElementProfile> Profiles => _settings.Profiles;

  public ElementProfile Active => Find(_settings.ActiveProfileId);

  public ElementProfile Find(string id) =>
    string.IsNullOrEmpty(id) ? null : _settings.Profiles.Find(profile => profile.Id == id);

  /// <summary>The name a profile is shown, compared and exported by.</summary>
  public string NameOf(ElementProfile profile) => profile?.ShownName(_defaultName());

  public ProfileSummary Summarize(ElementProfile profile)
  {
    if (profile == null)
      return default;
    // The game's own HUD pieces are no elements to count.
    if (profile.Content == null)
      return new ProfileSummary(GameParts.CountElements(_settings.OverlayLayouts), _settings.Effects.Presets.Count);
    return new ProfileSummary(
      GameParts.CountElements(profile.Content.OverlayLayouts),
      profile.Content.Effects?.Presets?.Count ?? 0
    );
  }

  public bool ValidateName(string name, string exceptId, out string normalized, out ProfileNameProblem problem)
  {
    normalized = (name ?? "").Trim();
    problem =
      normalized.Length == 0 ? ProfileNameProblem.Empty
      : normalized.Length > ElementProfile.MaximumNameLength ? ProfileNameProblem.TooLong
      : NameTaken(normalized, exceptId) ? ProfileNameProblem.Taken
      : ProfileNameProblem.None;
    return problem == ProfileNameProblem.None;
  }

  /// <summary>Makes <paramref name="id"/> the profile in use. False when it already is or does not exist.</summary>
  /// <exception cref="Exception">The profile's values cannot be used; nothing changed.</exception>
  public bool Switch(string id)
  {
    ElementProfile target = Find(id);
    ElementProfile current = Active;
    if (target == null || target == current)
      return false;
    ElementSettings prepared = Prepare(target.Content);
    current.Content = ProfileContent.Capture(_settings);
    ProfileContent.Apply(prepared, _settings);
    target.Content = null;
    _settings.ActiveProfileId = target.Id;
    return true;
  }

  /// <summary>
  /// A new profile with the values of a first start, which becomes the profile
  /// in use. The profile that was in use keeps its values.
  /// </summary>
  public bool TryCreate(string name, out ElementProfile profile, out ProfileNameProblem problem)
  {
    profile = null;
    if (!ValidateName(name, null, out string normalized, out problem))
      return false;
    // Migrated from nothing, as a fresh install is: the default overlay included.
    ElementSettings initial = Prepare(new ProfileContent());
    Active.Content = ProfileContent.Capture(_settings);
    profile = new ElementProfile { Name = normalized };
    _settings.Profiles.Add(profile);
    _settings.ActiveProfileId = profile.Id;
    ProfileContent.Apply(initial, _settings);
    return true;
  }

  /// <summary>
  /// A copy of <paramref name="id"/>'s values right after it, under
  /// <paramref name="name"/> or the next free "name 2". The profile in use stays.
  /// </summary>
  public ElementProfile Duplicate(string id, string name)
  {
    ElementProfile source = Find(id);
    if (source == null)
      return null;
    ProfileContent content =
      source.Content == null ? ProfileContent.Capture(_settings) : SettingsXml.Clone(source.Content);
    ElementProfile copy = new() { Name = FreeName(name), Content = content };
    _settings.Profiles.Insert(_settings.Profiles.IndexOf(source) + 1, copy);
    return copy;
  }

  public bool TryRename(string id, string name, out ProfileNameProblem problem)
  {
    ElementProfile profile = Find(id);
    if (!ValidateName(name, id, out string normalized, out problem) || profile == null)
      return false;
    // Keeping the shown name leaves Element's profile unnamed, so it follows the language.
    if (profile.Name.Length > 0 || normalized != NameOf(profile))
      profile.Name = normalized;
    return true;
  }

  public bool CanDelete => _settings.Profiles.Count > 1;

  /// <summary>
  /// Removes a profile. Removing the one in use first switches to its
  /// neighbor, so <paramref name="switched"/> tells the caller to reapply.
  /// </summary>
  public bool Delete(string id, out bool switched)
  {
    switched = false;
    ElementProfile profile = Find(id);
    if (profile == null || !CanDelete)
      return false;
    int index = _settings.Profiles.IndexOf(profile);
    if (profile == Active)
    {
      ElementProfile neighbor = _settings.Profiles[index + 1 < _settings.Profiles.Count ? index + 1 : index - 1];
      switched = Switch(neighbor.Id);
    }
    _settings.Profiles.Remove(profile);
    return true;
  }

  public ProfileFile Export(string id, string modVersion)
  {
    ElementProfile profile = Find(id);
    if (profile == null)
      return null;
    return new ProfileFile
    {
      ModVersion = modVersion ?? "",
      Name = NameOf(profile),
      Content = profile.Content ?? ProfileContent.Capture(_settings),
    };
  }

  /// <summary>
  /// Adds the file's profile under a free name and switches to it. The profile
  /// that was in use keeps its values, so importing never loses anything.
  /// </summary>
  /// <exception cref="Exception">The file's values cannot be used; nothing changed.</exception>
  public ElementProfile Import(ProfileFile file)
  {
    if (file?.Content == null)
      throw new ArgumentException("The profile file has no values.", nameof(file));
    // Throws before the list changes when the values are unusable.
    Prepare(file.Content);
    ElementProfile profile = new() { Name = FreeName(file.Name), Content = file.Content };
    _settings.Profiles.Add(profile);
    try
    {
      Switch(profile.Id);
    }
    catch
    {
      _settings.Profiles.Remove(profile);
      throw;
    }
    return profile;
  }

  // A migrated, normalized copy of a profile's values, ready for
  // ProfileContent.Apply. Throws when the values cannot be used, before
  // anything live changes.
  private static ElementSettings Prepare(ProfileContent content)
  {
    // ToSettings clones through XML. Split the old combined graph on the
    // profile first, before that clone drops its read-only Enabled flag.
    if (content.KeyViewers != null)
      KeyViewerGraphUpgrade.Run(content.KeyViewers, content.SettingsVersion);
    ElementSettings settings = content.ToSettings();
    SettingsMigrator.Migrate(settings);
    return settings;
  }

  // Keeps the invariants the rest relies on, whatever an older or hand-edited
  // settings file holds: unique ids and typed names, at most one unnamed profile,
  // and exactly one profile in use, which is the one with no stored values.
  private void Repair()
  {
    List<ElementProfile> profiles = _settings.Profiles ??= new List<ElementProfile>();
    HashSet<string> ids = new(StringComparer.Ordinal);
    ElementProfile active = null;
    for (int i = 0; i < profiles.Count; i++)
    {
      ElementProfile profile = profiles[i];
      bool valid = profile != null && !string.IsNullOrEmpty(profile.Id) && ids.Add(profile.Id);
      bool inUse = valid && active == null && profile.Id == _settings.ActiveProfileId;
      // A profile not in use that lost its values has nothing to switch to.
      if (!valid || (!inUse && profile.Content == null))
      {
        profiles.RemoveAt(i--);
        continue;
      }
      if (inUse)
      {
        active = profile;
        // The live settings are this profile's values.
        profile.Content = null;
      }
    }
    if (active == null)
    {
      // Settings from before profiles: what the player has becomes the first profile.
      active = new ElementProfile();
      profiles.Insert(0, active);
      _settings.ActiveProfileId = active.Id;
    }
    // Typed names are compared with each other only: what the unnamed profile
    // is called changes with the language, and must not rename another.
    bool unnamed = false;
    HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
    foreach (ElementProfile profile in profiles)
    {
      string name = (profile.Name ?? "").Trim();
      if (name.Length == 0)
      {
        if (!unnamed)
        {
          unnamed = true;
          profile.Name = "";
          continue;
        }
        // A second one gets a name beside the first.
        name = _defaultName();
        names.Add(name);
      }
      profile.Name = FreeName(name, names.Contains);
      names.Add(profile.Name);
    }
  }

  // The name itself when free, otherwise the first free "name 2", "name 3"...
  private string FreeName(string name) => FreeName(name, candidate => NameTaken(candidate, null));

  private string FreeName(string name, Func<string, bool> taken)
  {
    name = (name ?? "").Trim();
    if (name.Length == 0)
      name = _defaultName();
    if (name.Length > ElementProfile.MaximumNameLength)
      name = name.Substring(0, ElementProfile.MaximumNameLength).TrimEnd();
    string candidate = name;
    for (int suffix = 2; taken(candidate); suffix++)
    {
      string number = " " + suffix;
      candidate = name.Substring(0, Math.Min(name.Length, ElementProfile.MaximumNameLength - number.Length)) + number;
    }
    return candidate;
  }

  private bool NameTaken(string name, string exceptId) =>
    _settings.Profiles.Exists(profile =>
      profile.Id != exceptId && string.Equals(NameOf(profile), name, StringComparison.OrdinalIgnoreCase)
    );
}
