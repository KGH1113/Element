using System;
using System.Linq;
using System.Threading.Tasks;
using Element.Application.Files;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using ElementUI.Ugui;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Editor
{
  public static partial class SettingsPreview
  {
    // The OS dialog and the actual JSON reader have separate checks. Exercise the real service
    // and editor with a deterministic file choice, including cancellation and a failed read.
    private sealed class ViewerPresetPicker : IFileDialogs
    {
      public KeyViewerPreset Result;

      public FileDialogResult Open(FileDialogRequest request)
      {
        Assert(request.Extension == "json" && request.Title.Length > 0, "key viewer asks for JSON");
        return Result == null ? FileDialogResult.Cancelled : FileDialogResult.Chosen("viewer.json");
      }

      public FileDialogResult Save(FileDialogRequest request) => throw new InvalidOperationException();
      public KeyViewerImport Service() => new KeyViewerImport(this, _ => Result, null, null);
    }

    private static void CheckViewerImport(KeyViewerEditorScreen screen, ViewerPresetPicker picker,
      Camera camera, RenderTexture target, string name)
    {
      var gallery = Field<ViewerGalleryPanel>(screen, "_gallery");
      var before = screen.Working.Clone();
      string original = screen.Tab.Id;
      void Click(string control)
      {
        // Play Mode keeps closed popovers around until the end of the frame.
        Transform root = gallery.Visible ? gallery.Root : screen.Frame.Root.transform;
        var button = ByName<Pressable>(root, control);
        Assert(Shown(button) && button.IsInteractable(), name + ": active " + control);
        Press(button);
        var reading = Field<Task<KeyViewerPreset>>(gallery, "_reading");
        if (reading != null)
          Assert(reading.Wait(5000), name + ": preset read completed");
        if (gallery.Visible)
          gallery.Sync();
        else
          screen.Tick();
        Settle();
      }
      void Shot(string suffix)
      {
        Rect pop = ViewerPixels(gallery.Root, camera);
        Assert(pop.xMin >= 0 && pop.yMin >= 0 && pop.xMax <= target.width && pop.yMax <= target.height,
          name + ": import stays inside viewport " + pop);
        SaveFrame(camera, target, target.width, target.height, name + "-import-" + suffix);
      }
      Click("Viewer chooser");
      Click("Import viewer");
      Assert(gallery.Visible && screen.Tab.Id == original && screen.Working.SameAs(before), name + ": cancelled file picker changes nothing");
      picker.Result = new KeyViewerPreset { Problem = KeyViewerPresetProblem.InvalidJson };
      Click("Import viewer");
      Shot("error");
      var choice = new KeyViewerPreset
      {
        Warnings = KeyViewerPresetWarning.Fonts | KeyViewerPresetWarning.Images,
      };
      if (target.width < 1000)
        choice.Warnings |= KeyViewerPresetWarning.Binding | KeyViewerPresetWarning.Axis
          | KeyViewerPresetWarning.Adjusted | KeyViewerPresetWarning.Effects;
      choice.Tabs.AddRange(KeyViewerFirstRun.Tabs());
      choice.Preferred = choice.Tabs[0];
      picker.Result = choice;
      Click("Viewer import retry");
      Shot("list");
      var list = ByName<ScrollRect>(gallery.Root, "Viewer import list");
      Assert(list.content.rect.height > list.viewport.rect.height, name + ": all preset layouts are reachable");
      Click("Viewer import all");
      var model = Field<ViewerImportViewModel>(gallery, "_preview");
      Assert(model.Chosen().Count == 0, name + ": clear the selection");
      Assert(!ByName<Pressable>(gallery.Root, "Viewer import confirm").IsInteractable(),
        name + ": importing zero layouts is disabled");
      Click("Viewer import row 1");
      Assert(model.Chosen().Single().Name == "12K", name + ": choose one layout out of a complete preset");
      Shot("chosen");
      Click("Viewer import cancel");
      Assert(screen.Working.SameAs(before) && gallery.Visible, name + ": a preview can be cancelled without importing");
      Click("Import viewer");
      Click("Viewer import all");
      Click("Viewer import row 1");
      Click("Viewer import confirm");
      Assert(!gallery.Visible && screen.Tab.Name == "12K 2" && screen.Tab.Keys.Count == 12
        && screen.Working.Tabs.Count == before.Tabs.Count + 1,
        name + ": import is additive and chooses the copy " + screen.Tab.Name + " in " + screen.Working.Tabs.Count);
      Click("Viewer undo");
      Assert(screen.Tab.Id == original && screen.Working.SameAs(before), name + ": undo restores all layouts and selection");
      Click("Viewer redo");
      Assert(screen.Tab.Name == "12K 2", name + ": redo restores the imported layout");
      Click("Viewer undo");
      screen.Frame.ViewModel.HeaderNotice.Value = "";
      screen.Frame.ViewModel.Noticing.Value = false;
      picker.Result = null;
      Settle();
    }
  }
}
