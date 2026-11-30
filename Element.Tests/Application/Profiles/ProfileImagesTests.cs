using System;
using System.Collections.Generic;
using System.IO;
using Element.Application.Images;
using Element.Application.Profiles;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Infrastructure.Storage;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Application.Profiles;

internal static class ProfileImagesTests
{
  [Suite("profile files carry the images their layouts use")]
  public static void Run()
  {
    ExportCarriesEachImageOnce();
    ImportKeepsImagesAndRenamesClashes();
    TheFolderKeepsOneCopyOfAPicture();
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
