using System;
using System.Collections.Generic;
using Element.Application.Images;
using Element.Configuration.Profiles;
using Element.Domain.Overlay.Images;

namespace Element.Application.Profiles;

/// <summary>
/// The images a profile file carries: put in on export, each image its layouts
/// and key viewers can show once, and kept on import in the Images folder. An
/// image that lands under another name (the folder already had a different
/// picture of that name) is renamed in the imported layouts and viewers too.
/// </summary>
internal static class ProfileImages
{
  public static void Pack(ProfileFile file, IOverlayImageLibrary images)
  {
    file.Images ??= new List<ProfileImage>();
    file.Images.Clear();
    if (images == null || file.Content == null)
      return;
    // A name once, whichever layout or viewer holds it, however it is cased.
    SortedSet<string> names = new(StringComparer.OrdinalIgnoreCase);
    OverlayImageUse.Collect(file.Content.OverlayLayouts, names);
    KeyViewerImageUse.Collect(file.Content.KeyViewers, names);
    foreach (string name in names)
      if (images.TryRead(name, out byte[] bytes))
        file.Images.Add(new ProfileImage { Name = name, Data = Convert.ToBase64String(bytes) });
  }

  public static void Unpack(ProfileFile file, IOverlayImageLibrary images)
  {
    if (images == null || file.Images == null)
      return;
    // Pack carried a name once however it was cased, so a rename answers to any casing.
    // Every new name is worked out first and applied in one pass, so a picture renamed to a name
    // another picture of the file had is not renamed twice.
    Dictionary<string, string> renames = new(StringComparer.OrdinalIgnoreCase);
    foreach (ProfileImage image in file.Images)
    {
      if (image == null || string.IsNullOrEmpty(image.Name) || string.IsNullOrEmpty(image.Data))
        continue;
      byte[] bytes;
      try
      {
        bytes = Convert.FromBase64String(image.Data);
      }
      catch (FormatException)
      {
        continue;
      }
      string stored = images.Store(image.Name, bytes);
      if (stored != null && !string.Equals(stored, image.Name, StringComparison.Ordinal))
        renames[image.Name] = stored;
    }
    if (renames.Count == 0)
      return;
    OverlayImageUse.Rename(file.Content?.OverlayLayouts, renames);
    KeyViewerImageUse.Rename(file.Content?.KeyViewers, renames);
  }
}
