using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Element.Application.Profiles;
using Element.Configuration.Profiles;
using Element.Presentation.Settings.Window;
using ElementUI;
using UnityEngine;
using Strings = Element.Presentation.Localization.Strings;
using T = Element.Presentation.Localization.Strings.Profiles;

namespace Element.Presentation.Settings.Profiles;

/// <summary>
/// General → Profiles: the profile cards, switching, import and a new
/// profile. Each card renames, duplicates, exports and deletes its profile.
/// Messages sit below the cards, so nothing moves under the pointer.
/// </summary>
internal sealed class ProfilesViewModel : SettingsPageViewModel
{
  private readonly IProfiles _profiles;

  // Escape ends a rename; that frame's Escape must not also leave the page.
  private int _renameCancelledFrame = -1;

  private Task<ProfileOutcome> _export;

  /// <summary>Import and export need the system's file window.</summary>
  public readonly bool FilesSupported;

  /// <summary>A card per profile, in the profiles' order. Replaced whenever the profiles may have changed.</summary>
  public ProfileCardViewModel[] Cards = Array.Empty<ProfileCardViewModel>();

  /// <summary>The heading: how many profiles there are (the window title already says Profiles).</summary>
  public string Count = "";

  /// <summary>"In use: Default", for the link on General.</summary>
  public string InUse = "";

  /// <summary>More than one profile, so one can be deleted.</summary>
  public bool CanDelete;

  /// <summary>What the last action did or why it didn't, under the cards; empty shows nothing.</summary>
  public string Message = "";
  public bool MessageIsProblem;

  /// <summary>The card whose trash was pressed once.</summary>
  public string DeleteArmedId;

  /// <summary>The card whose name is a field, and what is typed in it.</summary>
  public string RenamingId;
  public string RenameText = "";

  public Computed<bool> HasMessage { get; }

  /// <summary>Why the typed name can't be used, or empty.</summary>
  public Computed<string> RenameProblem { get; }

  public Command Import { get; }
  public Command NewProfile { get; }

  public readonly NewProfileViewModel Creating;
  public readonly ProfileFontsViewModel Fonts;

  public ProfilesViewModel(SettingsWindowViewModel window, SettingsPageViewModel parent)
    : base(window, parent, T.Title)
  {
    _profiles = window.Features.Profiles;
    FilesSupported = _profiles.FilesSupported;
    HasMessage = Computed(() => Message.Length > 0);
    RenameProblem = Computed(() => RenameProblemOf(_profiles, RenameText, RenamingId, Cards));
    Import = Command(ImportProfile);
    NewProfile = Command(OpenNewProfile);
    Creating = Own(new NewProfileViewModel(_profiles, CreateProfile));
    Fonts = Own(
      new ProfileFontsViewModel(
        Settings,
        window.Features.OverlayFonts,
        () =>
        {
          Window.Changed();
          Window.Save();
        }
      )
    );
    Refresh();
  }

  /// <summary>Opens the page from General's link, fresh.</summary>
  public void Open()
  {
    DeleteArmedId = null;
    RenamingId = null;
    Message = "";
    Refresh();
    Window.Show(this);
  }

  public override void Opened()
  {
    Message = "";
    Creating.Close();
    Refresh();
  }

  public override void Closed()
  {
    Creating.Close();
    Fonts.DismissPicker();
  }

  public override void Tick()
  {
    Fonts.Tick();
    FinishExport();
  }

  public override bool HandleEscape() => RenameTakesEscape() || Fonts.DismissPicker() || Dismiss(Creating);

  public override void SettingsReplaced()
  {
    // A switch replaces the values the font card points at.
    Fonts.Clear();
    Refresh();
  }

  /// <summary>The name a profile is shown by.</summary>
  public string NameOf(ElementProfile profile) => _profiles.NameOf(profile);

  /// <summary>Takes the profiles as they are now. A profile keeps its card.</summary>
  public void Refresh()
  {
    IReadOnlyList<ElementProfile> profiles = _profiles.Profiles;
    ElementProfile active = _profiles.Active;
    ProfileCardViewModel[] previous = Cards;
    var next = new ProfileCardViewModel[profiles.Count];
    for (int i = 0; i < next.Length; i++)
    {
      ElementProfile profile = profiles[i];
      ProfileCardViewModel card = Array.Find(previous, item => item != null && item.Id == profile.Id);
      if (card != null)
        card.Show(NameOf(profile), _profiles.Summarize(profile), profile == active);
      else
        card = new ProfileCardViewModel(this, profile, _profiles.Summarize(profile), profile == active);
      next[i] = card;
    }
    foreach (ProfileCardViewModel card in previous)
      if (Array.IndexOf(next, card) < 0)
        card.Dispose();
    Cards = next;
    if (RenamingId != null && Find(RenamingId) == null)
      RenamingId = null;
    int count = next.Length;
    Count = T.Count(count);
    InUse = T.CurrentProfile(NameOf(active));
    CanDelete = _profiles.CanDelete;
  }

  // ---- Switching and import ----

  public void SwitchProfile(string id)
  {
    DeleteArmedId = null;
    ElementProfile profile = Find(id);
    if (profile == null || profile == _profiles.Active)
      return;
    ProfileOutcome outcome = _profiles.Switch(id);
    Replaced();
    // The card shows the switch; only a problem is put into words.
    ShowMessage(outcome.Ok ? "" : ProfileProblemText.For(outcome, ProfileAction.Switch), true);
    AfterSave(outcome);
  }

  private void ImportProfile()
  {
    DeleteArmedId = null;
    RenamingId = null;
    Creating.Close();
    ProfileOutcome outcome = _profiles.Import(T.Dialog.ImportTitle, T.Dialog.FileType);
    if (outcome.Problem == ProfileProblem.Cancelled)
      return;
    if (outcome.Ok)
      Replaced();
    else
      Refresh();
    ShowMessage(
      outcome.Ok ? T.Message.Imported(outcome.Name) : ProfileProblemText.For(outcome, ProfileAction.Import),
      !outcome.Ok
    );
    AfterSave(outcome);
    if (outcome.Ok)
      Fonts.Offer();
  }

  // ---- A new profile, from the panel under its button ----

  private void OpenNewProfile()
  {
    if (Dismiss(Creating))
      return;
    Fonts.DismissPicker();
    DeleteArmedId = null;
    RenamingId = null;
    Creating.Show();
  }

  private static bool Dismiss(NewProfileViewModel creating)
  {
    if (!creating.Open)
      return false;
    creating.Close();
    Runtime.Probe();
    return true;
  }

  // Returns null once the profile is made and in use, or why it wasn't.
  private string CreateProfile(string name)
  {
    ProfileOutcome outcome = _profiles.Create(name);
    if (outcome.Problem == ProfileProblem.Name)
      return ProfileProblemText.Name(outcome.NameProblem);
    if (!outcome.Ok)
      return ProfileProblemText.For(outcome, ProfileAction.Save);
    Replaced();
    ShowMessage(T.Message.Created(outcome.Name), false);
    AfterSave(outcome);
    return null;
  }

  // ---- Renaming on the card ----

  public void StartRename(string id)
  {
    ElementProfile profile = Find(id);
    if (profile == null)
      return;
    DeleteArmedId = null;
    Message = "";
    RenameText = NameOf(profile);
    RenamingId = id;
  }

  /// <summary>
  /// The name field was left. Enter or a click elsewhere saves a usable new
  /// name; Escape, the same name or one that can't be used keeps the old name.
  /// </summary>
  public void EndRename(bool cancelled)
  {
    string id = RenamingId;
    if (id == null)
      return;
    RenamingId = null;
    if (cancelled)
    {
      _renameCancelledFrame = Time.frameCount;
      Runtime.Probe();
      return;
    }
    ElementProfile profile = Find(id);
    string name = (RenameText ?? "").Trim();
    if (profile == null || name == NameOf(profile))
    {
      Runtime.Probe();
      return;
    }
    ProfileOutcome outcome = _profiles.Rename(id, name);
    Refresh();
    if (outcome.Problem == ProfileProblem.Name)
      ShowMessage(ProfileProblemText.Rename(outcome.NameProblem), true);
    else if (!outcome.Ok)
      ShowMessage(ProfileProblemText.For(outcome, ProfileAction.Save), true);
    AfterSave(outcome);
    Runtime.Probe();
  }

  /// <summary>Escape while renaming ends the rename and stays on the page.</summary>
  private bool RenameTakesEscape()
  {
    if (_renameCancelledFrame == Time.frameCount)
      return true;
    if (RenamingId == null)
      return false;
    RenamingId = null;
    Runtime.Probe();
    return true;
  }

  // ---- Duplicate, delete and export on the card ----

  public void DuplicateProfile(string id)
  {
    ElementProfile profile = Find(id);
    DeleteArmedId = null;
    RenamingId = null;
    if (profile == null)
      return;
    ProfileOutcome outcome = _profiles.Duplicate(id, T.CopyName(NameOf(profile)));
    Refresh();
    ShowMessage(
      outcome.Ok ? T.Message.Duplicated(outcome.Name) : ProfileProblemText.For(outcome, ProfileAction.Save),
      !outcome.Ok
    );
    AfterSave(outcome);
  }

  public void DeleteProfile(string id)
  {
    RenamingId = null;
    if (DeleteArmedId != id)
    {
      DeleteArmedId = id;
      Message = "";
      return;
    }
    DeleteArmedId = null;
    bool wasActive = Find(id) == _profiles.Active;
    ProfileOutcome outcome = _profiles.Delete(id);
    if (outcome.Ok && wasActive)
      Replaced();
    else
      Refresh();
    ShowMessage(
      !outcome.Ok ? ProfileProblemText.For(outcome, ProfileAction.Delete)
        : wasActive ? T.Message.DeletedAndSwitched(current: NameOf(_profiles.Active), deleted: outcome.Name)
        : T.Message.Deleted(outcome.Name),
      !outcome.Ok
    );
    AfterSave(outcome);
  }

  public void ExportProfile(string id)
  {
    DeleteArmedId = null;
    ElementProfile profile = Find(id);
    if (profile == null)
      return;
    if (_export != null)
      return;
    Task<ProfileOutcome> export = _profiles.Export(id, T.Dialog.ExportTitle(NameOf(profile)), T.Dialog.FileType);
    if (export.IsCompleted)
      ShowExport(export);
    else
      _export = export;
  }

  private void FinishExport()
  {
    if (_export == null || !_export.IsCompleted)
      return;
    Task<ProfileOutcome> export = _export;
    _export = null;
    ShowExport(export);
    ElementUI.Runtime.Probe();
  }

  private void ShowExport(Task<ProfileOutcome> export)
  {
    ProfileOutcome outcome =
      export.Status == TaskStatus.RanToCompletion ? export.Result : ProfileOutcome.Fail(ProfileProblem.WriteFailed);
    if (outcome.Problem == ProfileProblem.Cancelled)
      return;
    if (!outcome.Ok)
    {
      ShowMessage(ProfileProblemText.For(outcome, ProfileAction.Export), true);
      return;
    }
    ShowMessage(T.Message.Exported(outcome.Detail), false);
  }

  // ---- Helpers ----

  private ElementProfile Find(string id)
  {
    foreach (ElementProfile profile in _profiles.Profiles)
      if (profile.Id == id)
        return profile;
    return null;
  }

  // Another profile's values are in place now: every page takes them.
  private void Replaced()
  {
    foreach (SettingsPageViewModel page in Window.Pages)
      page.SettingsReplaced();
  }

  private void AfterSave(ProfileOutcome outcome)
  {
    if (!outcome.Saved)
      Window.Save();
  }

  private void ShowMessage(string text, bool problem)
  {
    Message = text ?? "";
    MessageIsProblem = problem;
  }

  // As the name is typed: the card says why it can't be used. The profile list
  // changes only by this page's actions, which replace the cards.
  [ElementUI.Pure]
  private static string RenameProblemOf(IProfiles profiles, string text, string id, ProfileCardViewModel[] cards)
  {
    if (id == null || text == null || text.Trim().Length == 0)
      return "";
    return profiles.ValidateName(text, id, out ProfileNameProblem problem) ? "" : ProfileProblemText.Name(problem);
  }
}
