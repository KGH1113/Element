using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using Element.Presentation.OverlayEditor.KeyViewerEditor.Column;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;
using F = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerFaceFields;
using N = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerNotesFields;
using Page = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerColumnPage;

namespace Element.Tests.Presentation.OverlayEditor;

// The key viewer editor's property column: its rows write the picked keys
// (their ghosts, stats), one undo step per field, and its pages follow
// what is picked.
internal static class KeyViewerColumnTests
{
  [Suite("the key viewer column edits the picked keys, their ghosts and the viewer's notes, a step per field")]
  public static void Run()
  {
    OneKey();
    SeveralKeys();
    Ghosts();
    StatsAndMixed();
    ViewerNotes();
    Counts();
    PartsOffKeepTheirValues();
    PagesFollowThePick();
    RecordingAKey();
    AddingAndPressing();
  }

  private static (KeyViewerColumnViewModel Vm, Screen Screen) Open(params int[] keys)
  {
    Screen screen = new() { Selection = KeyViewerColumnSelection.OfKeys(keys) };
    return (new KeyViewerColumnViewModel(screen, screen), screen);
  }

  private static int KeyOf(KeyViewerTab tab, string binding) => tab.Keys.FindIndex(key => key.Binding == binding);

  private static void OneKey()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open(3);
    KeyViewerKey key = screen.Tab.Keys[3],
      other = screen.Tab.Keys[4];
    float otherWidth = other.Style.BorderWidth;
    vm.Edit.Set(F.BorderWidth, false, 7);
    Check(key.Style.BorderWidth == 7 && other.Style.BorderWidth == otherWidth, "a row writes the picked key only");
    Check(vm.Edit.Get(F.BorderWidth, false) == 7, "and reads it back");
    vm.Edit.Set(F.BorderWidth, false, 8);
    Check(
      screen.Edits.Count == 2 && screen.Edits[0] == F.BorderWidth && screen.Edits[1] == F.BorderWidth,
      "each change is a step keyed by its field, so a drag merges"
    );
    vm.Edit.Set(F.BorderWidth, false, 8);
    Check(screen.Edits.Count == 2, "writing what it holds is no step");
    vm.Edit.Set(F.Width, false, 90);
    vm.Edit.Set(F.X, false, 12);
    Check(key.Width == 90 && key.X == 12, "position and size write the key");
    vm.Edit.Set(F.Width, false, -5);
    Check(key.Width == 1, "a size never goes under 1");
    vm.Edit.Set(F.NoteOpacity, false, 140);
    Check(key.Note.Opacity == 100, "an opacity stays a percentage");
    vm.Edit.Set(F.Font, false, null);
    Check(key.Style.Font == "", "no font is the default font");
  }

  private static void SeveralKeys()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open(0, 2, 5);
    List<KeyViewerKey> keys = screen.Tab.Keys;
    Color red = Color.red;
    vm.Edit.Set(F.IdleBackground, false, red);
    Check(
      keys[0].Style.IdleBackground == red && keys[2].Style.IdleBackground == red && keys[5].Style.IdleBackground == red,
      "several picked keys are styled together"
    );
    Check(keys[1].Style.IdleBackground != red, "keys not picked keep theirs");
    Check(screen.Edits.Count == 1, "one row's change on several keys is one step");
    KeyViewerColor linked = new(new Color(1, 0, 0, .34f), true);
    vm.Edit.Set(F.IdleBackground, false, linked);
    Check(
      keys[0].Style.IdleBackground == linked
        && keys[5].Style.IdleBackground == linked
        && !keys[1].Style.IdleBackground.Highlight
        && !keys[0].Style.ActiveBackground.Highlight,
      "only the selected idle backgrounds follow the highlight"
    );
    Check(screen.Edits.Count == 2, "link and alpha change together");
    vm.Edit.Set(F.IdleBackground, false, linked.Custom);
    Check(
      !keys[2].Style.IdleBackground.Highlight && keys[2].Style.IdleBackground.a == .34f,
      "changing just the source while retaining the same color is an edit"
    );
    keys[2].Note.Width = 30;
    Check(
      vm.Edit.Differs(F.NoteWidth, false) && vm.Edit.Get(F.NoteWidth, false) == keys[0].Note.Width,
      "rows read the first; they can tell the picked differ"
    );
    vm.Edit.Set(F.NoteWidth, false, 40);
    Check(!vm.Edit.Differs(F.NoteWidth, false), "a change makes them the same");
    Check(
      vm.Fits(KeyViewerColumnViewModel.Code(Page.Look, false))
        && !vm.Fits(KeyViewerColumnViewModel.Code(Page.Ghost, false)),
      "several keys share their look, not a ghost key"
    );
  }

  private static void Ghosts()
  {
    Screen probe = new();
    int two = KeyOf(probe.Tab, "2");
    (KeyViewerColumnViewModel vm, Screen screen) = Open(two);
    KeyViewerKey key = screen.Tab.Keys[two];
    Check(key.Ghost.Enabled && key.Ghost.Binding == "W", "16K's 2 carries W as a ghost key");
    KeyViewerColor keyText = key.Style.IdleText;
    vm.Edit.Set(F.IdleText, true, Color.green);
    Check(
      key.Ghost.Style.IdleText == Color.green && key.Style.IdleText == keyText,
      "a ghost page writes the ghost, not its key"
    );
    vm.Edit.Set(F.NoteColor, true, Color.blue);
    Check(key.Ghost.Note.Color == Color.blue && key.Note.Color != Color.blue, "and the ghost's notes");
    vm.Edit.Set(F.X, true, 999);
    Check(key.X != 999, "a ghost sits on its key: it has no place of its own");
    vm.Edit.Set(F.GhostOn, false, false);
    Check(!key.Ghost.Enabled && key.Ghost.Style.IdleText == Color.green, "the ghost switch keeps what the ghost had");
    vm.Open(Page.Ghost);
    vm.Open(Page.Look, true);
    Check(
      vm.Page.Value == KeyViewerColumnViewModel.Code(Page.Look, true) && vm.Depth == 2,
      "the ghost's look opens over the ghost's page"
    );
    Check(vm.Close() && vm.Page.Value == (int)Page.Ghost && vm.Close() && !vm.Close(), "back goes up a page at a time");
  }

  private static void StatsAndMixed()
  {
    Screen screen = new();
    int statistic = screen.Tab.Stats.FindIndex(s => s.Visual.Kind == KeyViewerVisualKind.Statistic);
    int graph = screen.Tab.Stats.FindIndex(s => s.Visual.Kind == KeyViewerVisualKind.Graph);
    screen.Selection = new KeyViewerColumnSelection(new[] { 0 }, new[] { statistic });
    KeyViewerColumnViewModel vm = new(screen, screen);
    KeyViewerStat stat = screen.Tab.Stats[statistic];
    KeyViewerKey key = screen.Tab.Keys[0];
    vm.Edit.Set(F.Radius, false, 3);
    Check(stat.Style.Radius == 3 && key.Style.Radius == 3, "a key and a stat picked share their look");
    float noteWidth = key.Note.Width;
    vm.Edit.Set(F.NoteWidth, false, noteWidth + 11);
    Check(key.Note.Width == noteWidth + 11, "notes go to the key; a stat has none and is passed by");
    Check(!vm.Fits(KeyViewerColumnViewModel.Code(Page.Notes, false)), "with a stat picked the notes page doesn't open");
    screen.Selection = KeyViewerColumnSelection.OfStats(statistic);
    vm.Show();
    vm.Edit.Set(F.DisplayText, false, "Speed");
    vm.Edit.Set(F.StatKind, false, KeyViewerStatKind.Total);
    Check(stat.Label == "Speed" && stat.Kind == KeyViewerStatKind.Total, "a stat's name and what it counts");
    vm.Open(Page.Counter);
    Check(vm.Page.Value == (int)Page.Counter, "a statistic has a counter page");
    vm.Edit.Set(F.CounterFontSize, false, 32);
    Check(stat.Counter.FontSize == 32, "the counter style belongs to the statistic");
    screen.Selection = KeyViewerColumnSelection.OfStats(graph);
    vm.Show();
    Check(vm.Page.Value == (int)Page.Rows && !vm.Fits((int)Page.Words), "a graph has no words or counter");
    screen.Selection = new KeyViewerColumnSelection(new[] { 0 }, new[] { graph });
    vm.Show();
    Check(
      !vm.Fits((int)Page.Counter) && !vm.Fits((int)Page.Words) && vm.Fits((int)Page.Look),
      "keys and graphs share just the applicable fields"
    );
  }

  private static void ViewerNotes()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open();
    KeyViewerTab tab = screen.Tab;
    KeyViewerNoteSettings shared = screen.Viewers.Notes;
    int sharedSpeed = shared.Speed;
    Check(!vm.Edit.OwnNotes && vm.Edit.Notes(N.Speed) == sharedSpeed, "a viewer starts with every viewer's notes");
    vm.Edit.SetNotes(N.Speed, 900);
    Check(
      tab.OwnNotes && tab.Notes.Speed == 900 && shared.Speed == sharedSpeed,
      "a change makes them its own; every viewer's stay"
    );
    Check(tab.Notes.TrackHeight == shared.TrackHeight, "starting from every viewer's");
    vm.Edit.SetNotes(N.Speed, 1);
    Check(tab.Notes.Speed == KeyViewerNoteSettings.MinSpeed, "a speed stays one notes can fall at");
    vm.Edit.SetNotes(N.Reverse, true);
    vm.Edit.SetNotes(N.FadeFar, 80);
    Check(
      tab.Notes.ReverseFadeBottom == 80 && tab.Notes.FadeTop == shared.FadeTop,
      "fades follow the way notes travel"
    );
    vm.Edit.SameAsEveryViewer();
    Check(
      !tab.OwnNotes && vm.Edit.Notes(N.Speed) == sharedSpeed && !vm.Edit.Notes(N.Reverse),
      "\"same as every viewer\" drops its own"
    );
    Check(screen.Edits[screen.Edits.Count - 1] == null, "as a step of its own");
    vm.Edit.Padding = 12;
    Check(screen.Viewers.Padding == 12, "the padding is every viewer's");
  }

  private static void Counts()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open(1, 2);
    screen.Counts[1] = 40;
    screen.Counts[2] = 7;
    vm.Show();
    Check(vm.Edit.Count == 40, "the count shown is the first picked key's");
    int steps = screen.Edits.Count;
    vm.Edit.SetCount(0);
    Check(screen.Counts[1] == 0 && screen.Counts[2] == 0, "0 starts the picked keys' counts over");
    vm.Edit.SetCount(12);
    Check(screen.Counts[1] == 12 && screen.Edits.Count == steps, "a typed count is kept, and is no undo step");
  }

  private static void PartsOffKeepTheirValues()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open(0);
    KeyViewerKey key = screen.Tab.Keys[0];
    vm.Edit.Set(F.NoteColor, false, Color.cyan);
    vm.Edit.Set(F.CounterGap, false, 13);
    vm.Edit.Set(F.NoteOn, false, false);
    vm.Edit.Set(F.CounterOn, false, false);
    Check(!key.Note.Enabled && !key.Counter.Enabled, "a part switches off");
    Check(key.Note.Color == Color.cyan && key.Counter.Gap == 13, "and keeps its values");
    vm.Edit.Set(F.NoteOn, false, true);
    Check(key.Note.Enabled && key.Note.Color == Color.cyan, "back on, they are as they were");
  }

  private static void PagesFollowThePick()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open(0);
    vm.Open(Page.Notes);
    screen.Selection = KeyViewerColumnSelection.OfKeys(5);
    vm.Show();
    Check(vm.Page.Value == (int)Page.Notes, "an open page stays open when another key is picked");
    vm.Open(Page.Counter);
    screen.Selection = KeyViewerColumnSelection.OfStats(0);
    vm.Show();
    Check(vm.Page.Value == (int)Page.Rows && vm.Depth == 0, "a stat has no notes or count: back to the rows");
    vm.Open(Page.Words);
    screen.Selection = KeyViewerColumnSelection.None;
    vm.Show();
    Check(vm.Page.Value == (int)Page.Rows, "nothing picked: the whole viewer's rows");
    vm.Open(Page.ViewerNotes);
    Check(vm.Page.Value == (int)Page.ViewerNotes, "where the viewer's notes open");
    vm.Open(Page.Look);
    Check(vm.Page.Value == (int)Page.ViewerNotes, "a key's page doesn't open with no key picked");
    screen.Selection = KeyViewerColumnSelection.OfKeys(0);
    vm.Show();
    Check(vm.Page.Value == (int)Page.Rows, "the viewer's pages close when a key is picked");
  }

  private static void RecordingAKey()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open(0);
    KeyViewerKey key = screen.Tab.Keys[0];
    key.DisplayText = key.Binding;
    vm.Record(false);
    Check(vm.Recording.Value == 0, "the input row waits for a key");
    Check(vm.StopRecording() && vm.Recording.Value == KeyViewerColumnViewModel.NotRecording, "Esc stops waiting");
    vm.Record(false);
    vm.Recorded("LEFT CTRL", "Ctrl");
    Check(
      key.Binding == "LEFT CTRL" && key.DisplayText == "Ctrl",
      "the key pressed binds the key; words naming its old key follow"
    );
    key.DisplayText = "Mine";
    vm.Record(false);
    vm.Recorded("SPACE", "Space");
    Check(key.Binding == "SPACE" && key.DisplayText == "Mine", "words of the player's own stay");
    vm.Record(true);
    vm.Recorded("F", "F");
    Check(
      key.Ghost.Binding == "F" && key.Ghost.Enabled && key.Binding == "SPACE",
      "the ghost's input binds the ghost and switches it on"
    );
    (KeyViewerColumnViewModel several, _) = Open(0, 1);
    several.Record(false);
    Check(several.Recording.Value == KeyViewerColumnViewModel.NotRecording, "several keys can't share one input");
  }

  private static void AddingAndPressing()
  {
    (KeyViewerColumnViewModel vm, Screen screen) = Open();
    KeyViewerTab tab = screen.Tab;
    int keys = tab.Keys.Count;
    Vector2 expected = screen.PlaceNew(60, 60);
    vm.AddKey();
    KeyViewerKey added = tab.Keys[keys];
    Check(
      tab.Keys.Count == keys + 1 && added.X == expected.x && added.Y == expected.y,
      "a new key goes in free space in the visible canvas"
    );
    Check(
      screen.Picked != null && screen.Picked.Keys.Count == 1 && screen.Picked.Keys[0] == keys,
      "and the canvas picks it"
    );
    Check(tab.Keys.FindAll(key => key.Id == added.Id).Count == 1, "with an id of its own");
    vm.AddStat(KeyViewerStatKind.KpsMax);
    Check(
      tab.Stats[tab.Stats.Count - 1].Kind == KeyViewerStatKind.KpsMax && screen.Picked.Stats.Count == 1,
      "a stat of the kind asked"
    );

    screen.Selection = KeyViewerColumnSelection.OfKeys(2, 3);
    vm.Show();
    vm.Pressing(true);
    Check(
      screen.Pressed.Contains(2) && screen.Pressed.Contains(3),
      "while a pressed color is picked the picked keys show held"
    );
    screen.Selection = KeyViewerColumnSelection.OfKeys(4);
    vm.Show();
    Check(screen.Pressed.Count == 0, "and let go when the pick changes");
    vm.Pressing(true);
    vm.Pressing(false);
    Check(screen.Pressed.Count == 0, "or the tool closes");
  }

  // The editing screen around the column: 16K's working copy, counts, and what it was asked.
  private sealed class Screen : IKeyViewerColumnContext, IKeyViewerColumnActions
  {
    public readonly Dictionary<int, int> Counts = new();
    public readonly List<object> Edits = new();
    public readonly HashSet<int> Pressed = new();
    public KeyViewerColumnSelection Picked;

    public KeyViewerTab Tab { get; } = KeyViewerFirstRun.Tabs()[0];

    public Vector2 PlaceNew(float width, float height) =>
      KeyViewerPlacement.Find(Tab, new Rect(0, 0, 960, 540), default, width, height, 1);

    public KeyViewerSettings Viewers { get; } = new();

    public KeyViewerColumnSelection Selection { get; set; } = KeyViewerColumnSelection.None;

    public OverlayFonts Fonts => null;

    public OverlayImages Images => null;

    public bool ReduceMotion => true;

    public int CountOf(int key) => Counts.TryGetValue(key, out int count) ? count : 0;

    public string BindingOf(KeyCode key) => key.ToString().ToUpperInvariant();

    public void Edited(object mergeKey) => Edits.Add(mergeKey);

    public void ShowPressed(int key, bool pressed)
    {
      if (pressed)
        Pressed.Add(key);
      else
        Pressed.Remove(key);
    }

    public void SetCount(int key, int count) => Counts[key] = count;

    public void Added(KeyViewerColumnSelection added) => Picked = added;
  }
}
