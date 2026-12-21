using System;
using System.IO;
using System.Linq;
using Element.Application.Files;
using Element.Application.KeyViewer;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Infrastructure.Storage;
using Element.Infrastructure.Storage.KeyViewer;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Storage.KeyViewer;

internal static class NotePresetImportTests
{
  private static ElementSettings Original()
  {
    var settings = new ElementSettings { KeyViewers = new KeyViewerSettings() };
    settings.KeyViewers.Tabs.Add(new KeyViewerTab { Id = "original", Name = "4K" });
    return settings;
  }

  [Suite("multiple imported layouts are one undo step with new ids, unique names and no inherited counts")]
  public static void Session()
  {
    var settings = Original();
    var editor = new KeyViewerSession(settings, "original", _ => throw new InvalidOperationException());
    var preset = NotePresetReader.Parse(
      new StringReader(
        """
        {"keys":{"4key":["A"],"long":["B"],"other":["C"]},"selectedKeyType":"long",
          "keyPositions":{"4key":[{"dx":1}],"long":[{"dx":2}],"other":[{"dx":3}]},
          "tabs":[{"id":"long","name":"123456789😀end"},{"id":"other","name":"4K"}]}
        """
      )
    );
    var saved = settings.KeyViewers.Clone();
    Check(editor.Import(preset, preset.Tabs, null), "import did not require pictures");
    Sequence(new[] { "4K", "4K 2", "123456789", "4K 3" }, editor.Working.Tabs.Select(t => t.Name).ToArray());
    string chosen = editor.Tab.Id;
    Equal("B", editor.Tab.Keys[0].Binding);
    Check(chosen != preset.Preferred.Id, "the selection uses its new id");
    Check(saved.SameAs(settings.KeyViewers), "the draft did not change settings");
    Check(editor.Move(false) && !editor.CanUndo && !editor.Dirty, "undo the whole file");
    Equal("original", editor.Tab.Id);
    Check(editor.Move(true) && !editor.CanRedo, "redo the whole file");
    Equal(chosen, editor.Tab.Id);
    editor.Import(preset, new[] { preset.Tabs[0] }, null);
    Equal("4K 4", editor.Tab.Name);
    Equal(5, editor.Working.Tabs.Select(t => t.Id).Distinct().Count());
    editor.Tab.Keys[0].DisplayText = "copy";
    Equal("", editor.Working.Tabs[1].Keys[0].DisplayText);
    Equal("", preset.Tabs[0].Keys[0].DisplayText);
    editor.Finish(false);
    Check(saved.SameAs(settings.KeyViewers), "cancel leaves everything intact");
    editor.Finish(true);
    Check(editor.Working.SameAs(settings.KeyViewers), "done applies the imported layouts");
  }

  private const string Pixel =
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";
  private const string OtherPixel =
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/aZkAAAAASUVORK5CYII=";

  [Suite(
    "embedded pictures use only chosen layouts, resolve all references once, and never overwrite a different image"
  )]
  public static void Images()
  {
    string folder = Path.Combine(Path.GetTempPath(), "viewer-import-" + Guid.NewGuid().ToString("N"));
    try
    {
      var library = new OverlayImageFolder(folder, null, (_, error) => throw error);
      string original = library.Store("KeyViewer 1.png", new byte[] { 1, 2, 3 });
      var preset = NotePresetReader.Parse(
        new StringReader(
          $$$$"""
          {
            "keys":{"one":["A"],"two":["B"]},
            "keyPositions":{"one":[{"dx":0,"inactiveImage":"dmnote-local-image://id","activeImage":"data:image/png;base64,{{{{Pixel}}}}",
              "ghost":{"enabled":true,"key":"V","settings":{"activeImage":"dmnote-local-image://id"}}}],
              "two":[{"dx":0,"activeImage":"data:image/png;base64,{{{{OtherPixel}}}}"}]},
            "spritePositions":{"one":[{"dx":5,"baseImage":"dmnote-local-image://id"}]},
            "embeddedLocalImages":[{"imageId":"id","fileName":"../../outside.png","dataBase64":"{{{{Pixel}}}}"}]
          }
          """
        )
      );
      Equal(KeyViewerPresetProblem.None, preset.Problem);
      Equal(KeyViewerPresetWarning.None, preset.Warnings);
      Equal(1, library.Names.Count);
      var editor = new KeyViewerSession(Original(), "original", null);
      var chosen = new[] { preset.Tabs[0] };
      Check(editor.Import(preset, chosen, library), "stored");
      var key = editor.Tab.Keys.Single();
      string name = key.Style.IdleImage;
      Equal("KeyViewer 1 (2).png", name);
      Equal(name, key.Style.ActiveImage);
      Equal(name, key.Ghost.Style.ActiveImage);
      Equal(name, editor.Tab.Stats.Single().Style.IdleImage);
      Check(
        Convert.FromBase64String(Pixel).SequenceEqual(File.ReadAllBytes(Path.Combine(folder, name))),
        "exact bytes"
      );
      Check(
        File.ReadAllBytes(Path.Combine(folder, original)).SequenceEqual(new byte[] { 1, 2, 3 }),
        "existing file intact"
      );
      Equal(2, library.Names.Count);
      editor.Import(preset, chosen, library);
      Equal(2, library.Names.Count);
      Check(!editor.Import(preset, chosen, null), "a failed store is reported");
      Equal("", editor.Tab.Keys[0].Style.IdleImage);
      Check(!string.IsNullOrEmpty(chosen[0].Keys[0].Style.IdleImage), "source is untouched");
    }
    finally
    {
      if (Directory.Exists(folder))
        Directory.Delete(folder, true);
    }
  }

  [Suite("broken, missing and oversize images leave the layout usable and cannot become file names")]
  public static void Missing()
  {
    byte[] large = Convert.FromBase64String(Pixel);
    large[16] = 1;
    var preset = NotePresetReader.Parse(
      new StringReader(
        $$$"""
        {"keyPositions":{"p":[
          {"dx":0,"activeImage":"dmnote-local-image://missing","inactiveImage":"data:image/png;base64,____"},
          {"dx":90,"activeImage":"data:image/png;base64,{{{Convert.ToBase64String(
          large
        )}}}","inactiveImage":"../../x.png"}
        ]}}
        """
      )
    );
    Equal(KeyViewerPresetProblem.None, preset.Problem);
    Check(preset.Warnings.HasFlag(KeyViewerPresetWarning.Images), "shows missing pictures");
    Equal(0, preset.Pictures.Count);
    Check(preset.Preferred.Keys.All(k => k.Style.ActiveImage == "" && k.Style.IdleImage == ""), "no unsafe references");
  }

  private sealed class Dialog : IFileDialogs
  {
    public FileDialogResult File;

    public FileDialogResult Open(FileDialogRequest request)
    {
      Equal("json", request.Extension);
      return File;
    }

    public FileDialogResult Save(FileDialogRequest request) => throw new InvalidOperationException();
  }

  [Suite("a cancelled or unavailable native picker reads nothing, a real choice goes to the JSON reader")]
  public static void Dialogs()
  {
    var picker = new Dialog { File = FileDialogResult.Cancelled };
    bool logged = false;
    var import = new KeyViewerImport(picker, NotePresetReader.Read, null, (_, _) => logged = true);
    Check(import.Open("Choose a file") == null && !logged, "cancellation is not an error");
    picker.File = FileDialogResult.Unavailable(new IOException());
    Equal(KeyViewerPresetProblem.Dialog, import.Open("Choose a file").GetAwaiter().GetResult().Problem);
    Check(logged, "log the unavailable dialog");
    string path = Path.GetTempFileName();
    try
    {
      File.WriteAllText(path, """{"keys":{"4key":["J"]},"keyPositions":{"4key":[{"dx":90}]}}""");
      picker.File = FileDialogResult.Chosen(path);
      var preset = import.Open("Choose a file").GetAwaiter().GetResult();
      Equal("J", preset.Tabs.Single().Keys.Single().Binding);
    }
    finally
    {
      File.Delete(path);
    }
  }
}
