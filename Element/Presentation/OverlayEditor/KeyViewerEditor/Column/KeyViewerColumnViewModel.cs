using System;
using System.Collections.Generic;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using ElementUI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// The key viewer editor's property column: which page is open (a row opens
/// its page in the column, the back row goes up one), the key being
/// recorded for a key's input, and what the rows edit (<see cref="Edit"/>).
/// An open page stays open while another key is picked; one that doesn't
/// apply to the new pick (notes for a stat) goes back to the rows.
/// </summary>
internal sealed class KeyViewerColumnViewModel : ViewModel
{
  /// <summary>Added to a page's code for the ghost key's page of the same kind.</summary>
  public const int GhostPage = 100;

  /// <summary><see cref="Recording"/> while no key is being recorded.</summary>
  public const int NotRecording = -1;
  public const int AxisRecording = 2;
  public IKeyViewerAxes Axes { get; }

  private readonly IKeyViewerColumnActions _actions;
  private readonly List<int> _under = new();
  private readonly List<int> _pressed = new();

  public KeyViewerColumnViewModel(
    IKeyViewerColumnContext context,
    IKeyViewerColumnActions actions,
    IKeyViewerAxes axes = null
  )
  {
    Axes = axes;
    _actions = actions;
    Edit = new KeyViewerColumnEdit(context, actions);
    Back = Command(() => Close());
    Edit.Load();
    UpdateAxis();
  }

  /// <summary>What the rows read and change.</summary>
  public readonly KeyViewerColumnEdit Edit;

  /// <summary>The open page: a <see cref="KeyViewerColumnPage"/>, plus <see cref="GhostPage"/> for a ghost key's.</summary>
  public readonly State<int> Page = new((int)KeyViewerColumnPage.Rows);

  /// <summary>Whose key is being recorded: 0 the key's, 1 its ghost's, or <see cref="NotRecording"/>.</summary>
  public readonly State<int> Recording = new(NotRecording);

  /// <summary>The back row: up one page.</summary>
  public Command Back { get; }

  public static int Code(KeyViewerColumnPage page, bool ghost) => (int)page + (ghost ? GhostPage : 0);

  public static KeyViewerColumnPage PageOf(int code) => (KeyViewerColumnPage)(code % GhostPage);

  public static bool IsGhost(int code) => code >= GhostPage;

  /// <summary>How many pages are open over the rows.</summary>
  public int Depth => _under.Count;

  /// <summary>
  /// The screen changed what is picked, the viewer or (with undo) the
  /// settings: the rows read them again. The open page stays when it still
  /// applies; a key being recorded stops.
  /// </summary>
  public void Show()
  {
    Pressing(false);
    StopRecording();
    Edit.Load();
    UpdateAxis();
    // Up to the nearest page that applies to the new pick.
    while (!Fits(Page.Value) && _under.Count > 0)
      Close();
    if (!Fits(Page.Value))
      Page.Value = (int)KeyViewerColumnPage.Rows;
  }

  /// <summary>Opens <paramref name="page"/> over the one open now.</summary>
  public void Open(KeyViewerColumnPage page, bool ghost = false)
  {
    int code = Code(page, ghost);
    if (code == Page.Value || !Fits(code))
      return;
    _under.Add(Page.Value);
    Page.Value = code;
  }

  /// <summary>Back up one page; false at the rows.</summary>
  public bool Close()
  {
    if (_under.Count == 0)
      return false;
    StopRecording();
    Page.Value = _under[_under.Count - 1];
    _under.RemoveAt(_under.Count - 1);
    return true;
  }

  /// <summary>Whether the page <paramref name="code"/> has anything to edit for what is picked.</summary>
  public bool Fits(int code)
  {
    int keys = Edit.KeyCount,
      stats = Edit.StatCount;
    bool ghost = IsGhost(code),
      nothing = keys + stats == 0,
      oneKey = keys == 1 && stats == 0;
    if (ghost && !oneKey)
      return false;
    return PageOf(code) switch
    {
      KeyViewerColumnPage.Rows => true,
      KeyViewerColumnPage.Place => !nothing && !ghost,
      KeyViewerColumnPage.Look => !nothing,
      KeyViewerColumnPage.Words or KeyViewerColumnPage.Counter => Edit.HasText,
      KeyViewerColumnPage.Notes or KeyViewerColumnPage.Images => keys > 0 && stats == 0,
      KeyViewerColumnPage.Ghost => oneKey && !ghost,
      KeyViewerColumnPage.ViewerNotes => nothing,
      _ => false,
    };
  }

  // ---- Recording a key ----

  /// <summary>The next key or mouse button pressed binds the picked key (<paramref name="ghost"/>: its ghost).</summary>
  public void Record(bool ghost)
  {
    if (Edit.KeyCount != 1 || Edit.StatCount != 0)
      return;
    Recording.Value = ghost ? 1 : 0;
  }

  /// <summary>Stops recording without changing anything; false when nothing was recorded.</summary>
  public bool StopRecording()
  {
    if (Recording.Value == NotRecording)
      return false;
    Recording.Value = NotRecording;
    return true;
  }

  /// <summary>The key pressed while recording, by its binding name and how it reads on a key.</summary>
  public void Recorded(string binding, string label)
  {
    int recording = Recording.Value;
    if (recording == NotRecording)
      return;
    Recording.Value = NotRecording;
    bool ghost = recording == 1;
    Edit.Bind(ghost, binding, label, Edit.Binding(ghost));
  }

  public void ToggleAxis()
  {
    if (!StopRecording() && Axes != null)
      Recording.Value = AxisRecording;
  }

  public void RecordAxis(string axis)
  {
    if (Recording.Value != AxisRecording || string.IsNullOrEmpty(axis))
      return;
    StopRecording();
    Edit.Set(KeyViewerFaceFields.Axis, false, axis);
    UpdateAxis();
  }

  /// <summary>The picked knob's axis, empty when it has none.</summary>
  public readonly State<string> AxisId = new("");

  /// <summary>What the device calls that axis.</summary>
  public readonly State<string> AxisDevice = new("");

  private void UpdateAxis()
  {
    if (Edit.StatCount != 1)
      return;
    string id = Edit.Get(KeyViewerFaceFields.Axis, false);
    AxisId.Value = id ?? "";
    AxisDevice.Value = string.IsNullOrEmpty(id) || id == KeyViewerVisual.Wheel ? "" : Axes?.Label(id) ?? id;
  }

  // ---- Showing pressed colors ----

  /// <summary>The canvas shows the picked keys held (true) while their pressed colors are picked, and lets them go.</summary>
  public void Pressing(bool on)
  {
    if (on)
    {
      if (_pressed.Count > 0)
        return;
      _pressed.AddRange(Edit.Keys);
      foreach (int key in _pressed)
        _actions.ShowPressed(key, true);
      return;
    }
    foreach (int key in _pressed)
      _actions.ShowPressed(key, false);
    _pressed.Clear();
  }

  // ---- Adding ----

  public void AddKey()
  {
    int key = Edit.AddKey();
    if (key >= 0)
      _actions.Added(KeyViewerColumnSelection.OfKeys(key));
  }

  public void AddStat(KeyViewerStatKind kind)
  {
    int stat = Edit.AddStat(kind);
    if (stat >= 0)
      _actions.Added(KeyViewerColumnSelection.OfStats(stat));
  }

  public void AddGraph() => AddedPanel(Edit.AddGraph());

  public void AddVisual(KeyViewerVisualKind kind) => AddedPanel(Edit.AddVisual(kind));

  private void AddedPanel(int index)
  {
    if (index >= 0)
      _actions.Added(KeyViewerColumnSelection.OfStats(index));
  }

  protected override void OnDisposed() => Pressing(false);
}
