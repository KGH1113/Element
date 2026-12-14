using System;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.OverlayEditor;

internal static class KeyViewerSessionTests
{
  [Suite("viewer edits and count resets wait for Done and share fifty steps")]
  public static void Run()
  {
    var settings = new ElementSettings { KeyViewers = KeyViewerFirstRun.Settings() };
    var original = settings.KeyViewers.Clone();
    string reset = null;
    KeyViewerSession Open() => new(settings, KeyViewerFirstRun.HandTab, id => reset = id);
    var edit = Open();
    edit.Tab.Keys[0].Binding = "A";
    edit.Working.Notes.Speed = 123;
    edit.Edited(null, 1);
    edit.ResetCounts(edit.Tab);
    edit.Finish(false);
    Check(
      original.SameAs(settings.KeyViewers) && reset == null,
      "Cancel leaves the shared notes, keys and counts alone"
    );

    edit = Open();
    void Speed(int value, float time, object key)
    {
      edit.Working.Notes.Speed = value;
      edit.Edited(key, time);
    }
    Speed(1, 0, "speed");
    Speed(2, .49f, "speed");
    Speed(3, 1, "speed");
    Speed(4, 1.1f, "other");
    void Undo() => Check(edit.Move(false), "can undo");
    void Redo() => Check(edit.Move(true), "can redo");
    Undo();
    Equal(3f, edit.Working.Notes.Speed);
    Undo();
    Equal(2f, edit.Working.Notes.Speed);
    Undo();
    Check(!edit.Dirty, "one step for the quick edits");
    Redo();
    Equal(2f, edit.Working.Notes.Speed);
    Speed(5, 1.2f, "speed");
    Check(!edit.Move(true), "a new edit drops redo");

    edit = Open();
    for (int i = 1; i <= 51; i++)
      Speed(i, i, null);
    for (int i = 0; i < 50; i++)
      Undo();
    Check(!edit.Move(false), "only fifty steps");
    Equal(1f, edit.Working.Notes.Speed);

    edit = Open();
    edit.Add(KeyViewerLimb.Foot, "Extra");
    string id = edit.Tab.Id;
    edit.Rename(edit.Tab, "1234567890xx");
    Equal("1234567890", edit.Tab.Name);
    edit.Delete(edit.Tab);
    Undo();
    Equal(id, edit.Tab.Id);
    Undo();
    Equal("Extra", edit.Tab.Name);
    Undo();
    Check(!edit.Dirty && edit.Tab.Id == KeyViewerFirstRun.HandTab, "undo new viewer");
    Redo();
    Equal(id, edit.Tab.Id);
    edit.Choose(edit.First(KeyViewerLimb.Hand));
    edit.Tab.Keys.Clear();
    edit.Edited(null, 0);
    edit.ResetLayout(edit.Tab);
    Check(original.Tabs[0].SameAs(edit.Tab), "restore first layout");
    Undo();
    Equal(0, edit.Tab.Keys.Count);
    Redo();
    edit.ResetCounts(edit.Tab);
    Undo();
    edit.Finish(true);
    Check(reset == null && settings.KeyViewers.Find(id) != null, "undo reset before Done");
    Redo();
    edit.Finish(true);
    Equal(KeyViewerFirstRun.HandTab, reset);
    edit.Tab.Keys.Clear();
    Check(settings.KeyViewers.Tabs[0].Keys.Count > 0, "saved keys are detached");

    edit = Open();
    Check(!edit.Dirty, "newly open");
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1000; i++)
      Check(edit.Tab != null && edit.Working.Notes != null && !edit.Dirty, "unchanged");
    Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
  }
}
