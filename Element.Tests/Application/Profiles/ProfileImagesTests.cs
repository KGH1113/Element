using System;
using System.Collections.Generic;
using System.IO;
using Element.Application.Images;
using Element.Application.Profiles;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Infrastructure.Storage;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Profiles;

internal static class ProfileImagesTests
{
  [Suite("profile files carry the images their layouts and key viewers use")]
  public static void Run()
  {
    ExportCarriesEachImageOnce();
    ImportKeepsImagesAndRenamesClashes();
    ExportCarriesViewerImages();
    ImportRenamesViewerImages();
    RenamesNeverChain();
    TheFolderKeepsOneCopyOfAPicture();
  }

  // A viewer with every kind of holder: a key, its ghost (off), a stat box that shows an image.
  private static KeyViewerSettings Viewers(string keyIdle, string keyActive, string ghost, string box)
  {
    KeyViewerKey key = new();
    key.Style.IdleImage = keyIdle;
    key.Style.ActiveImage = keyActive;
    key.Ghost.Enabled = false;
    key.Ghost.Style.IdleImage = ghost;
    KeyViewerStat stat = new();
    stat.Style.IdleImage = box;
    stat.Style.ActiveImage = box;
    KeyViewerTab tab = new();
    tab.Keys.Add(key);
    tab.Stats.Add(stat);
    // A viewer no overlay element shows still travels with the profile.
    return new KeyViewerSettings { Tabs = new List<KeyViewerTab> { tab } };
  }

  private static void ExportCarriesViewerImages()
  {
    FakeImages images = new();
    foreach (string name in new[] { "Gold.png", "Silver.png", "Ghost.png", "Badge.png", "Unused.png" })
      images.Files[name] = new byte[] { (byte)name.Length };
    ProfileFile file = new()
    {
      Content = new ProfileContent
      {
        OverlayLayouts = Layouts(),
        // Gold.png again, in another case, beside the layouts' own.
        KeyViewers = Viewers("gold.png", "", "Ghost.png", "Badge.png"),
      },
    };
    ProfileImages.Pack(file, images);
    List<string> names = file.Images.ConvertAll(image => image.Name);
    names.Sort(StringComparer.OrdinalIgnoreCase);
    Check(
      string.Join(",", names) == "Badge.png,Ghost.png,Gold.png,Silver.png",
      "keys, ghosts and boxes carry their images, once each with the layouts' own: " + string.Join(",", names)
    );
    ProfileFile viewersOnly = new() { Content = new ProfileContent { KeyViewers = Viewers("Gold.png", "", "", "") } };
    ProfileImages.Pack(viewersOnly, images);
    Check(
      viewersOnly.Images.Count == 1,
      "a profile with only viewers carries their images: " + viewersOnly.Images.Count
    );
    ProfileFile bare = new();
    ProfileImages.Pack(bare, images);
    Check(bare.Images.Count == 0, "a profile with no content carries none");
  }

  private static void ImportRenamesViewerImages()
  {
    FakeImages images = new();
    images.Files["Gold.png"] = new byte[] { 7, 7, 7 };
    KeyViewerSettings viewers = Viewers("Gold.png", "Silver.png", "Ghost.png", "Badge.png");
    ProfileFile file = new() { Content = new ProfileContent { KeyViewers = viewers } };
    file.Images.Add(new ProfileImage { Name = "Gold.png", Data = Convert.ToBase64String(new byte[] { 1, 2, 3 }) });
    file.Images.Add(new ProfileImage { Name = "Ghost.png", Data = Convert.ToBase64String(new byte[] { 4 }) });
    file.Images.Add(new ProfileImage { Name = "Badge.png", Data = Convert.ToBase64String(new byte[] { 5 }) });
    ProfileImages.Unpack(file, images);
    KeyViewerKey key = viewers.Tabs[0].Keys[0];
    KeyViewerStat stat = viewers.Tabs[0].Stats[0];
    Check(key.Style.IdleImage == "Gold (2).png", "a key's picture follows a clash: " + key.Style.IdleImage);
    Check(key.Style.ActiveImage == "Silver.png", "a picture the file didn't carry is left as it is");
    Check(
      key.Ghost.Style.IdleImage == "Ghost.png" && images.Files.ContainsKey("Ghost.png"),
      "a ghost's picture is kept"
    );
    Check(stat.Style.IdleImage == "Badge.png" && stat.Style.ActiveImage == "Badge.png", "a box's pictures are kept");
    ProfileImages.Unpack(new ProfileFile { Content = null, Images = file.Images }, images);
  }

  private static void RenamesNeverChain()
  {
    FakeImages images = new();
    images.Files["A.png"] = new byte[] { 9 };
    // The file's A.png lands as "A (2).png", and its own "A (2).png" lands as "A (2) (2).png".
    KeyViewerSettings viewers = Viewers("A.png", "A (2).png", "", "");
    ProfileFile file = new()
    {
      Content = new ProfileContent { OverlayLayouts = Layouts(), KeyViewers = viewers },
    };
    file.Content.OverlayLayouts[0].Shape.Fill.Formula = "img(\"A.png\")";
    file.Images.Add(new ProfileImage { Name = "A.png", Data = Convert.ToBase64String(new byte[] { 1 }) });
    file.Images.Add(new ProfileImage { Name = "A (2).png", Data = Convert.ToBase64String(new byte[] { 2 }) });
    ProfileImages.Unpack(file, images);
    KeyViewerKey key = viewers.Tabs[0].Keys[0];
    Check(
      key.Style.IdleImage == "A (2).png" && key.Style.ActiveImage == "A (2) (2).png",
      "each picture is renamed once: " + key.Style.IdleImage + ", " + key.Style.ActiveImage
    );
    Check(
      file.Content.OverlayLayouts[0].Shape.Fill.Formula.Contains("img(\"A (2).png\")"),
      "and the layouts the same: " + file.Content.OverlayLayouts[0].Shape.Fill.Formula
    );
  }

  private static void ExportCarriesEachImageOnce()
  {
    FakeImages images = new();
    images.Files["Gold.png"] = new byte[] { 1, 2, 3 };
    images.Files["Silver.png"] = new byte[] { 4, 5 };
    images.Files["Unused.png"] = new byte[] { 9 };
    ProfileFile file = new() { Content = new ProfileContent { OverlayLayouts = Layouts() } };
    ProfileImages.Pack(file, images);
    Check(file.Images.Count == 2, "only the images the layouts can show are carried, once each: " + file.Images.Count);
    Check(
      file.Images.Exists(image =>
        image.Name == "Gold.png" && image.Data == Convert.ToBase64String(new byte[] { 1, 2, 3 })
      ),
      "each with its bytes"
    );
  }

  private static void ImportKeepsImagesAndRenamesClashes()
  {
    FakeImages images = new();
    // The folder already has another picture called Gold.png.
    images.Files["Gold.png"] = new byte[] { 7, 7, 7 };
    ProfileFile file = new() { Content = new ProfileContent { OverlayLayouts = Layouts() } };
    file.Images.Add(new ProfileImage { Name = "Gold.png", Data = Convert.ToBase64String(new byte[] { 1, 2, 3 }) });
    file.Images.Add(new ProfileImage { Name = "Silver.png", Data = Convert.ToBase64String(new byte[] { 4, 5 }) });
    file.Images.Add(new ProfileImage { Name = "Broken.png", Data = "not base64!" });
    ProfileImages.Unpack(file, images);
    Check(images.Files.ContainsKey("Gold (2).png") && images.Files["Gold.png"][0] == 7, "a clash keeps both pictures");
    Check(images.Files.ContainsKey("Silver.png"), "a new picture lands under its own name");
    OverlayColorSettings fill = file.Content.OverlayLayouts[0].Shape.Fill;
    Check(
      fill.Formula.Contains("img(\"Gold (2).png\")") && fill.Formula.Contains("img(\"Silver.png\")"),
      "the imported layouts name the pictures as the folder has them: " + fill.Formula
    );
  }

  private static void TheFolderKeepsOneCopyOfAPicture()
  {
    string folder = Path.Combine(Path.GetTempPath(), "element-images-" + Guid.NewGuid().ToString("N"));
    try
    {
      OverlayImageFolder images = new(folder, null, (_, exception) => throw exception);
      string first = images.Store("Badge.png", new byte[] { 1, 2, 3 });
      string same = images.Store("Other.png", new byte[] { 1, 2, 3 });
      string other = images.Store("Badge.png", new byte[] { 4, 5, 6 });
      Check(first == "Badge.png" && same == "Badge.png", "the same picture is kept once, whatever it is called");
      Check(other == "Badge (2).png", "another picture of that name gets a name of its own: " + other);
      Check(
        images.Names.Count == 2 && images.PathOf("Badge.png") != null && images.PathOf("../x.png") == null,
        "the folder lists both, and nothing outside it"
      );
      Check(images.TryRead("Badge (2).png", out byte[] read) && read[0] == 4, "and reads them back");
      Check(images.Stamp("Badge.png") != 0 && images.Stamp("Missing.png") == 0, "a picture's stamp says it is there");
    }
    finally
    {
      if (Directory.Exists(folder))
        Directory.Delete(folder, true);
    }
  }

  private static List<OverlayLayoutSettings> Layouts()
  {
    OverlayLayoutSettings layout = new() { Shape = new OverlayShapeSettings() };
    layout.Shape.Fill.Formula = "if({combo};>=;100;img(\"Gold.png\");img(\"Silver.png\"))";
    return new List<OverlayLayoutSettings> { layout };
  }

  private sealed class FakeImages : IOverlayImageLibrary
  {
    public readonly Dictionary<string, byte[]> Files = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> Names => new List<string>(Files.Keys);

    public int Revision => Files.Count;

    public bool CanPickFiles => false;

    public void Refresh() { }

    public OverlayImageImport ImportFiles(string title) => new() { Cancelled = true };

    public void OpenFolder() { }

    public string PathOf(string name) => Files.ContainsKey(name) ? name : null;

    public long Stamp(string name) => Files.ContainsKey(name) ? 1 : 0;

    public bool TryRead(string name, out byte[] bytes) => Files.TryGetValue(name, out bytes);

    public string Store(string preferredName, byte[] bytes)
    {
      foreach (KeyValuePair<string, byte[]> file in Files)
        if (Same(file.Value, bytes))
          return file.Key;
      string name = preferredName;
      for (int copy = 2; Files.ContainsKey(name); copy++)
        name = Path.GetFileNameWithoutExtension(preferredName) + " (" + copy + ")" + Path.GetExtension(preferredName);
      Files[name] = bytes;
      return name;
    }

    private static bool Same(byte[] a, byte[] b)
    {
      if (a.Length != b.Length)
        return false;
      for (int i = 0; i < a.Length; i++)
        if (a[i] != b[i])
          return false;
      return true;
    }
  }
}
