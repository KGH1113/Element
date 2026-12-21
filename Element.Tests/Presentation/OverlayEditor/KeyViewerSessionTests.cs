using System;
using Element.Application.KeyViewer;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.OverlayEditor;

internal static class KeyViewerSessionTests
{
  [Suite("viewer edits and count resets wait for Done and share fifty steps")]
  public static void Run()
  {
    TypedCounts();
    Switching();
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

  [Suite("overlay cancellation also restores shared layouts and preserves real counts")]
  public static void LayoutDraft()
  {
    var settings = new ElementSettings { KeyViewers = KeyViewerFirstRun.Settings() };
    var saved = settings.KeyViewers.Clone();
    string viewer = KeyViewerFirstRun.HandTab;
    string key = saved.Find(viewer).Keys[0].Id;
    var counts = new KeyViewerCounts();
    counts.SetCount(viewer, key, 88);
    var draft = new KeyViewerLayoutDraft(settings, counts);
    KeyViewerSession Open() => new(settings, viewer, draft.Reset, draft.Count, draft.SetCount);

    draft.Open();
    var first = Open();
    first.Rename(first.Tab, "Warm up");
    first.ResetCounts(first.Tab);
    first.Finish(true);
    Check(draft.Edited && counts.Count(viewer, key) == 88, "viewer Done waits for the outer Save");
    Check(draft.Count(viewer, key) == 0 && Open().Tab.Name == "Warm up", "the open overlay sees pending edits");
    draft.Close(false);
    Check(settings.KeyViewers.SameAs(saved) && counts.Count(viewer, key) == 88, "discard restores layout and counts");
    draft.Open();
    var second = Open();
    second.ResetCounts(second.Tab);
    second.SetCount(second.Tab, second.Tab.Keys[0], 6);
    second.Finish(true);
    Check(draft.Edited && draft.Count(viewer, key) == 6, "counts alone prompt before discarding");
    draft.Close(true);
    Check(counts.Count(viewer, key) == 6 && !draft.Edited, "save applies resets before typed counts");
  }

  [Suite("overlay undo restores the exact viewer, including removed presets and pending counts")]
  public static void LayoutUndo()
  {
    var settings = new ElementSettings { KeyViewers = KeyViewerFirstRun.Settings() };
    var original = settings.KeyViewers.Find("hand-12k");
    var other = settings.KeyViewers.Find(KeyViewerFirstRun.FootTab);
    var placement = new OverlayLayoutSettings
    {
      Id = "viewer",
      TemplateId = OverlayElementKinds.KeyViewer,
      KeyViewer = KeyViewerLayout.Select(original),
    };
    var layouts = settings.OverlayLayouts;
    layouts.Add(placement);
    var counts = new KeyViewerCounts();
    string key = other.Keys[0].Id;
    counts.SetCount(other.Id, key, 42);
    var draft = new KeyViewerLayoutDraft(settings, counts);
    draft.Open();
    var history = new LayoutHistory();
    history.Reset(layouts, draft.Capture());
    history.Commit(layouts, draft.Capture());
    Check(!history.CanUndo, "accepting an unchanged layout does not add a step");
    placement.KeyViewer = KeyViewerLayout.Select(other);
    history.Commit(layouts);
    var edit = new KeyViewerSession(settings, other.Id, draft.Reset, draft.Count, draft.SetCount);
    edit.Delete(edit.Working.Find(original.Id));
    edit.ResetCounts(edit.Tab);
    edit.Finish(true);
    history.Commit(layouts, draft.Capture());
    Check(
      settings.KeyViewers.Find(original.Id) == null && draft.Count(other.Id, key) == 0,
      "the freed preset was deleted"
    );
    var changed = draft.Capture();
    placement.OffsetX = 15;
    history.Commit(layouts);
    draft.Restore(history.Undo(layouts));
    Check(draft.Capture() == changed && placement.OffsetX == 0, "ordinary moves reuse the viewer snapshot");
    draft.Restore(history.Undo(layouts));
    Check(
      settings.KeyViewers.Find(original.Id) != null && draft.Count(other.Id, key) == 42,
      "undo restores the preset and counts"
    );
    draft.Restore(history.Undo(layouts));
    Check(KeyViewerLayout.Resolve(settings.KeyViewers, placement.KeyViewer)?.Id == original.Id, "no fallback on undo");
    draft.Restore(history.Redo(layouts));
    draft.Restore(history.Redo(layouts));
    Check(
      settings.KeyViewers.Find(original.Id) == null && draft.Count(other.Id, key) == 0,
      "redo reapplies the deletion"
    );
    Check(placement.KeyViewer.TabId == other.Id && counts.Count(other.Id, key) == 42, "redo has not yet saved counts");
    draft.Close(true);
    Check(counts.Count(other.Id, key) == 0, "save applies the redone reset");
  }

  [Suite("a layout in use by an overlay survives deletion, including legacy and hidden placements")]
  public static void Placed()
  {
    var settings = new ElementSettings { KeyViewers = KeyViewerFirstRun.Settings() };
    settings.OverlayLayouts.Add(new OverlayLayoutSettings { TemplateId = OverlayElementKinds.KeyViewer });
    settings.OverlayLayouts.Add(
      new OverlayLayoutSettings
      {
        TemplateId = OverlayElementKinds.KeyViewer,
        Enabled = false,
        KeyViewer = new OverlayKeyViewerSettings { Limb = KeyViewerLimb.Foot },
      }
    );
    var edit = new KeyViewerSession(settings, KeyViewerFirstRun.HandTab, null);
    int count = edit.Working.Tabs.Count;
    edit.Delete(edit.Tab);
    var legacy = KeyViewerLayout.Resolve(settings.KeyViewers, settings.OverlayLayouts[1].KeyViewer);
    Check(legacy.Limb == KeyViewerLimb.Foot && edit.InUse(legacy), "a hidden placement uses its resolved layout");
    edit.Delete(edit.Working.Find(legacy.Id));
    Check(!edit.Dirty && edit.Working.Tabs.Count == count, "a resolved default is still in use");
    Check(edit.PlacementCount == 1, "only this placement uses the first layout");
    edit.Choose(edit.Working.Find(legacy.Id));
    Check(edit.PlacementCount == 2, "the pending switch shares a hidden layout");
    edit.Duplicate(edit.Tab);
    Check(edit.PlacementCount == 1, "the copy is private to the edited placement");
    edit.Move(false);
    edit.Move(false);
    settings.OverlayLayouts.Add(new OverlayLayoutSettings { TemplateId = OverlayElementKinds.KeyViewer });
    Check(edit.PlacementCount == 2, "both original placements are counted");
    settings.OverlayLayouts.Clear();
    edit.Delete(edit.Tab);
    Check(edit.Working.Tabs.Count == count - 1, "unused layouts can be removed");
  }

  private static void Switching()
  {
    var settings = new ElementSettings { KeyViewers = KeyViewerFirstRun.Settings() };
    var session = new KeyViewerSession(settings, KeyViewerFirstRun.HandTab, null);
    session.Choose(session.Working.Find(KeyViewerFirstRun.FootTab));
    Check(session.CanUndo && session.Dirty, "changing a placement is an edit");
    Check(session.Move(false) && !session.Dirty, "undo restores original layout");
    Check(session.Move(true) && session.Tab.Id == KeyViewerFirstRun.FootTab, "redo returns to chosen layout");
    var original = session.Tab;
    session.Duplicate(original);
    Check(session.Tab.Id != original.Id && session.Tab.Name != original.Name, "new identity and readable name");
    session.Tab.Keys[0].X++;
    Check(original.Keys[0].X != session.Tab.Keys[0].X, "copies are independent");
    string copy = session.Tab.Id;
    session.Finish(false);
    Check(settings.KeyViewers.Find(copy) == null, "cancel discards new layout");
    session.Finish(true);
    Check(settings.KeyViewers.Find(copy) != null, "done saves new layout");
  }

  // A count typed in the column (0 starts it over) is a step like any edit: undone, kept on Done, dropped on Cancel.
  private static void TypedCounts()
  {
    var settings = new ElementSettings { KeyViewers = KeyViewerFirstRun.Settings() };
    var saved = new System.Collections.Generic.Dictionary<string, int>();
    string reset = null;
    KeyViewerSession Open() =>
      new(
        settings,
        KeyViewerFirstRun.HandTab,
        id => reset = id,
        (tab, key) => saved.TryGetValue(tab + "/" + key, out int count) ? count : 0,
        (tab, key, count) => saved[tab + "/" + key] = count
      );
    KeyViewerSession edit = Open();
    KeyViewerKey key = edit.Tab.Keys[0];
    string id = edit.Tab.Id + "/" + key.Id;
    saved[id] = 40;
    Equal(40, edit.Count(edit.Tab, key));
    edit.SetCount(edit.Tab, key, 0);
    Check(edit.Count(edit.Tab, key) == 0 && saved[id] == 40 && edit.Dirty, "a typed count waits for Done");
    Check(edit.Move(false) && edit.Count(edit.Tab, key) == 40 && !edit.Dirty, "and undoes");
    Check(edit.Move(true) && edit.Count(edit.Tab, key) == 0, "and redoes");
    edit.Finish(false);
    Equal(40, saved[id]);
    edit = Open();
    edit.SetCount(edit.Tab, key, 7);
    edit.ResetCounts(edit.Tab);
    Check(edit.Count(edit.Tab, key) == 0, "a reset after a typed count starts it over");
    edit.SetCount(edit.Tab, key, 3);
    edit.Finish(true);
    Check(reset == edit.Tab.Id && saved[id] == 3, "Done resets, then keeps what was typed after: " + saved[id]);
    settings.KeyViewers = KeyViewerFirstRun.Settings();
  }
}
