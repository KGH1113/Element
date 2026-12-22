using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Localization;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.KeyViewerEditor;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>
/// The Elements list: a row for each box of the open viewer, the one drawn
/// last (in front) at the top, in the viewer's one drawing order
/// (<see cref="KeyViewerOrder"/>): keys, stats, graphs, images and knobs
/// stand among each other, and a row carried up or down lands anywhere, the
/// whole pick with it. A click picks a
/// box, Shift or Cmd/Ctrl adds it to or takes it off the pick. Every change
/// goes through the editor's actions, so it is one step to undo.
/// <see cref="Refresh"/> only changes what differs, and tells the screen once.
/// </summary>
internal sealed class KeyViewerLayersViewModel : ViewModel
{
  /// <summary>How tall a row stands, and the gap between two.</summary>
  public const float RowHeight = 42,
    RowGap = 2;

  private static readonly Color TileDark = new(.055f, .055f, .06f);

  private readonly IKeyViewerEditorContext _context;
  private readonly IKeyViewerEditorActions _actions;
  private readonly Dictionary<string, KeyViewerLayerRowViewModel> _keyRows = new(),
    _statRows = new();
  private readonly List<KeyViewerLayerRowViewModel> _next = new();
  private readonly List<KeyViewerLayer> _layers = new(),
    _order = new();
  private readonly List<string> _goneKeys = new();
  private readonly List<int> _pickKeys = new(),
    _pickStats = new(),
    _pasteKeys = new(),
    _pasteStats = new();
  private bool[] _keyPicked = Array.Empty<bool>(),
    _statPicked = Array.Empty<bool>();
  private int _pass;
  private int _orderVersion;
  private int _selectionHash;
  private int _pickedShown = -1;
  private int _lineBefore = -1;
  private bool _ownPick,
    _carrying,
    _dirty;

  public KeyViewerLayersViewModel(IKeyViewerEditorContext context, IKeyViewerEditorActions actions)
  {
    _context = context;
    _actions = actions;
  }

  /// <summary>The rows, front-most first; replaced only when the order or the boxes changed, so the list keeps its scroll.</summary>
  public KeyViewerLayerRowViewModel[] Rows = Array.Empty<KeyViewerLayerRowViewModel>();

  /// <summary>How many of the rows are stats (stats, graphs, images, knobs); the rest are keys. They stand among each other.</summary>
  public int StatRows;

  /// <summary>How many boxes the viewer has, as the heading shows it.</summary>
  public string CountText = "0";

  /// <summary>Whether anything is picked: duplicate and delete work on the pick.</summary>
  public bool HasSelection;

  /// <summary>"3 picked", or nothing.</summary>
  public string SelectionText = "";

  /// <summary>How many rows are scrolled out under the list's bottom edge, and the words for it.</summary>
  public int Below;

  public string BelowText = "";

  /// <summary>While the editor tests the viewer the list does nothing.</summary>
  public bool Testing;

  /// <summary>Scrolls the list to its last row; set by the panel that holds it.</summary>
  public Action ScrollEnd;

  /// <summary>The row to bring into view the next frame (the first picked from outside the list); -1 for none.</summary>
  public int RevealRow = -1;

  /// <summary>Whether a row is being carried over the list; the rows hold still meanwhile.</summary>
  public bool Carrying => _carrying;

  /// <summary>Follows the viewer as it is now. Cheap when nothing changed: it makes no garbage and tells the screen only about what differs.</summary>
  public void Refresh(bool restored)
  {
    if (restored && _carrying)
    {
      _carrying = false;
      ClearLine();
    }
    if (_carrying)
      return;
    KeyViewerTab tab = _context.Tab;
    int stats = tab?.Stats.Count ?? 0,
      keys = tab?.Keys.Count ?? 0;
    MarkPicked(keys, stats);
    _pass++;
    _next.Clear();
    int first = -1;
    // The viewer's order, back to front, read into a list kept for it; the rows stand front first.
    if (tab != null)
      KeyViewerOrder.Read(tab, _layers);
    else
      _layers.Clear();
    for (int i = _layers.Count - 1; i >= 0; i--)
    {
      KeyViewerLayer layer = _layers[i];
      KeyViewerLayerRowViewModel row = layer.Stat
        ? Bind(tab.Stats[layer.Index], layer.Index)
        : Bind(tab.Keys[layer.Index], layer.Index);
      if (first < 0 && row.Selected)
        first = _next.Count;
      _next.Add(row);
    }
    bool same = Rows.Length == _next.Count;
    for (int i = 0; same && i < Rows.Length; i++)
      same = ReferenceEquals(Rows[i], _next[i]);
    if (restored || !same)
      _orderVersion++;
    if (!same)
    {
      Forget();
      Rows = _next.ToArray();
      StatRows = stats;
      _dirty = true;
      // The one carried is gone or moved: no line is shown any more.
      _lineBefore = -1;
    }
    Set(ref CountText, same ? CountText : (stats + keys).ToString());
    int picked = (_context.Keys?.Count ?? 0) + (_context.Stats?.Count ?? 0);
    Set(ref HasSelection, picked > 0);
    if (!same || picked != _pickedShown)
    {
      _pickedShown = picked;
      Set(ref SelectionText, picked == 0 ? "" : Strings.Common.SelectedCount(picked));
    }
    // A pick made somewhere else (the canvas, undo) is brought into view; a click in the list stays where it is.
    int hash = SelectionHash();
    if (hash != _selectionHash)
    {
      _selectionHash = hash;
      if (!_ownPick && first >= 0)
        RevealRow = first;
    }
    _ownPick = false;
    Publish();
  }

  /// <summary>
  /// A row was clicked: it picks its box; with Shift or Cmd/Ctrl it joins
  /// the pick (or leaves it when it was in), keys and stats together.
  /// </summary>
  public void Pick(KeyViewerLayerRowViewModel row, bool adding)
  {
    if (Testing || row == null || _context.Tab == null)
      return;
    CopyPick();
    List<int> list = row.Stat ? _pickStats : _pickKeys;
    if (!adding)
    {
      _pickKeys.Clear();
      _pickStats.Clear();
      list.Add(row.Index);
    }
    else if (!list.Remove(row.Index))
      list.Add(row.Index);
    _ownPick = true;
    _actions.Select(_pickKeys, _pickStats);
  }

  /// <summary>
  /// Hides the row's box from the viewer, or shows it again. A row in the
  /// pick takes every picked box along, as the layer lists of drawing tools do.
  /// </summary>
  public void ToggleHidden(KeyViewerLayerRowViewModel row)
  {
    KeyViewerTab tab = _context.Tab;
    if (Testing || row == null || tab == null)
      return;
    bool hide = !row.Hidden;
    if (!row.Selected)
    {
      if (row.Stat)
        tab.Stats[row.Index].Hidden = hide;
      else
        tab.Keys[row.Index].Hidden = hide;
    }
    else
    {
      foreach (int i in _context.Keys)
        if (i >= 0 && i < tab.Keys.Count)
          tab.Keys[i].Hidden = hide;
      foreach (int i in _context.Stats)
        if (i >= 0 && i < tab.Stats.Count)
          tab.Stats[i].Hidden = hide;
    }
    _ownPick = true;
    _actions.Edited(null);
  }

  /// <summary>Puts a copy of every picked box on top, 20 pixels down and right, and picks the copies.</summary>
  public void Duplicate()
  {
    KeyViewerTab tab = _context.Tab;
    if (Testing || tab == null || !HasSelection)
      return;
    KeyViewerClipboard copy = KeyViewerLayoutEdit.Copy(tab, _context.Keys, _context.Stats);
    KeyViewerLayoutEdit.Paste(tab, copy, _pasteKeys, _pasteStats);
    _actions.Select(_pasteKeys, _pasteStats);
    _actions.Edited(null);
  }

  /// <summary>Removes every picked box.</summary>
  public void Delete()
  {
    KeyViewerTab tab = _context.Tab;
    if (Testing || tab == null || !HasSelection)
      return;
    KeyViewerLayoutEdit.Delete(tab, _context.Keys, _context.Stats);
    _actions.Select();
    _actions.Edited(null);
  }

  /// <summary>
  /// What a row carries when it is dragged: itself, or every picked box, keys and
  /// stats together, when it is one of them; in the viewer's drawing order.
  /// </summary>
  public KeyViewerLayerDrag DragOf(KeyViewerLayerRowViewModel row)
  {
    if (Testing || row == null || _context.Tab == null)
      return null;
    List<KeyViewerLayer> carried = new();
    if (row.Selected)
    {
      for (int i = 0; i < _layers.Count; i++)
      {
        KeyViewerLayer layer = _layers[i];
        bool[] picked = layer.Stat ? _statPicked : _keyPicked;
        if (layer.Index < picked.Length && picked[layer.Index])
          carried.Add(layer);
      }
    }
    else
      carried.Add(new KeyViewerLayer(row.Stat, row.Index));
    return new KeyViewerLayerDrag(_orderVersion, carried, row.Name);
  }

  /// <summary>
  /// The carried row is over the list, to land just above row
  /// <paramref name="before"/> (the end of the list: under its last row).
  /// The line shows where; nothing moves until it is let go.
  /// </summary>
  public bool Over(KeyViewerLayerDrag drag, int before)
  {
    if (Testing || drag?.OrderVersion != _orderVersion)
      return false;
    _carrying = true;
    before = Landing(before);
    if (before == _lineBefore)
      return true;
    ClearLine();
    _lineBefore = before;
    if (before < Rows.Length)
      Rows[before].InsertAbove = true;
    else if (Rows.Length > 0)
      Rows[Rows.Length - 1].InsertBelow = true;
    Runtime.Probe();
    return true;
  }

  /// <summary>The carried row left the list, or the drag ended elsewhere: nothing moves.</summary>
  public void Leave()
  {
    _carrying = false;
    ClearLine();
    Runtime.Probe();
    Refresh(false);
  }

  /// <summary>
  /// The carried row was let go above row <paramref name="before"/> (front-first; the row count: at the back):
  /// the boxes it carries move there together, one undo step.
  /// </summary>
  public void Drop(KeyViewerLayerDrag drag, int before)
  {
    KeyViewerTab tab = _context.Tab;
    before = Landing(before);
    ClearLine();
    _carrying = false;
    Runtime.Probe();
    // Rows were frozen while carrying. A shortcut may have deleted or
    // reordered boxes in the meantime, invalidating the original indices.
    Refresh(false);
    if (Testing || tab == null || drag?.OrderVersion != _orderVersion)
      return;
    CopyPick();
    if (!Reorder(tab, drag.Layers, before))
      return;
    _ownPick = true;
    _actions.Select(_pickKeys, _pickStats);
    _actions.Edited(null);
  }

  /// <summary>Sets how many rows the list is scrolled past at its bottom; tells the screen when it changes.</summary>
  public void SetBelow(int rows)
  {
    rows = Mathf.Clamp(rows, 0, Rows.Length);
    if (rows == Below)
      return;
    Below = rows;
    BelowText = rows == 0 ? "" : T.Layers.MoreBelow(rows);
    Runtime.Probe();
  }

  protected override void OnDisposed()
  {
    foreach (KeyViewerLayerRowViewModel row in Rows)
      row.Dispose();
    _keyRows.Clear();
    _statRows.Clear();
    Rows = Array.Empty<KeyViewerLayerRowViewModel>();
  }

  // ---- Rows ----

  private KeyViewerLayerRowViewModel Bind(KeyViewerKey key, int index)
  {
    KeyViewerLayerRowViewModel row = Resolve(false, key.Id, index);
    Set(ref row.Index, index);
    Set(ref row.Kind, KeyViewerLayerKind.Key);
    Set(ref row.Hidden, key.Hidden);
    Set(ref row.Selected, index < _keyPicked.Length && _keyPicked[index]);
    // Strings are only read again after another one was set.
    if (
      !ReferenceEquals(row.SourceLayer, key.LayerName)
      || !ReferenceEquals(row.SourceText, key.DisplayText)
      || !ReferenceEquals(row.SourceBinding, key.Binding)
    )
    {
      row.SourceLayer = key.LayerName;
      row.SourceText = key.DisplayText;
      row.SourceBinding = key.Binding;
      string label = !string.IsNullOrEmpty(key.DisplayText) ? key.DisplayText : KeyViewerKeyNames.Display(key.Binding);
      Set(ref row.Name, !string.IsNullOrWhiteSpace(key.LayerName) ? key.LayerName.Trim() : label);
      Set(ref row.Tile, label.Length > 5 ? label.Substring(0, 5) : label);
    }
    KeyViewerKeyStyle style = key.Style ?? new KeyViewerKeyStyle();
    Color fill = style.IdleBackground.Resolve(UiTheme.Accent),
      ink = (style.IdleText.a >= .1f ? style.IdleText : style.ActiveText).Resolve(UiTheme.Accent);
    Set(ref row.TileFill, Color.Lerp(TileDark, new Color(fill.r, fill.g, fill.b, 1), Mathf.Max(.5f, fill.a)));
    Set(ref row.TileInk, new Color(ink.r, ink.g, ink.b, 1));
    return row;
  }

  private KeyViewerLayerRowViewModel Bind(KeyViewerStat stat, int index)
  {
    KeyViewerLayerRowViewModel row = Resolve(true, stat.Id, index);
    Set(ref row.Index, index);
    Set(ref row.Kind, KeyViewerLayerKinds.Of(stat));
    Set(ref row.Hidden, stat.Hidden);
    Set(ref row.Selected, index < _statPicked.Length && _statPicked[index]);
    string label = stat.Label?.Trim();
    Set(
      ref row.Name,
      !string.IsNullOrWhiteSpace(stat.LayerName) ? stat.LayerName.Trim()
        : row.Kind == KeyViewerLayerKind.Graph ? GraphName(stat.Kind)
        : row.Kind == KeyViewerLayerKind.Knob ? Strings.Common.Knob
        : row.Kind == KeyViewerLayerKind.Image ? Strings.Common.Image
        : !string.IsNullOrEmpty(label) ? label
        : KeyViewerKeyNames.Stat(stat.Kind)
    );
    return row;
  }

  // The row kept for a box by its id; a box without an id, or a second with the same one, is found by its place.
  private KeyViewerLayerRowViewModel Resolve(bool stat, string id, int index)
  {
    Dictionary<string, KeyViewerLayerRowViewModel> rows = stat ? _statRows : _keyRows;
    string key = id;
    if (
      string.IsNullOrEmpty(key) || (rows.TryGetValue(key, out KeyViewerLayerRowViewModel taken) && taken.Pass == _pass)
    )
      key = "#" + index;
    if (!rows.TryGetValue(key, out KeyViewerLayerRowViewModel row))
    {
      row = new KeyViewerLayerRowViewModel((stat ? "s:" : "k:") + key, stat);
      rows[key] = row;
      _dirty = true;
    }
    row.Pass = _pass;
    return row;
  }

  // Rows of boxes that are gone leave with them.
  private void Forget()
  {
    ForgetIn(_keyRows);
    ForgetIn(_statRows);
  }

  private void ForgetIn(Dictionary<string, KeyViewerLayerRowViewModel> rows)
  {
    _goneKeys.Clear();
    foreach (KeyValuePair<string, KeyViewerLayerRowViewModel> pair in rows)
      if (pair.Value.Pass != _pass)
        _goneKeys.Add(pair.Key);
    foreach (string key in _goneKeys)
    {
      rows[key].Dispose();
      rows.Remove(key);
    }
    _goneKeys.Clear();
  }

  private void Set<T>(ref T field, T value)
  {
    if (EqualityComparer<T>.Default.Equals(field, value))
      return;
    field = value;
    _dirty = true;
  }

  private void Publish()
  {
    if (!_dirty)
      return;
    _dirty = false;
    Runtime.Probe();
  }

  private static string GraphName(KeyViewerStatKind kind) =>
    kind switch
    {
      KeyViewerStatKind.KpsAverage => T.Layers.Graphs.AverageKps,
      KeyViewerStatKind.KpsMax => T.Layers.Graphs.MaxKps,
      KeyViewerStatKind.Total => T.Layers.Graphs.Total,
      _ => T.Layers.Graphs.Kps,
    };

  // ---- The pick ----

  // Which boxes are picked now, as flags by index.
  private void MarkPicked(int keys, int stats)
  {
    if (_keyPicked.Length != keys)
      _keyPicked = new bool[keys];
    else
      Array.Clear(_keyPicked, 0, keys);
    if (_statPicked.Length != stats)
      _statPicked = new bool[stats];
    else
      Array.Clear(_statPicked, 0, stats);
    IReadOnlyList<int> k = _context.Keys,
      s = _context.Stats;
    for (int i = 0; k != null && i < k.Count; i++)
      if (k[i] >= 0 && k[i] < keys)
        _keyPicked[k[i]] = true;
    for (int i = 0; s != null && i < s.Count; i++)
      if (s[i] >= 0 && s[i] < stats)
        _statPicked[s[i]] = true;
  }

  private int SelectionHash()
  {
    unchecked
    {
      int hash = 17;
      for (int i = 0; i < _keyPicked.Length; i++)
        if (_keyPicked[i])
          hash = hash * 31 + i + 1;
      hash = hash * 31 + 7;
      for (int i = 0; i < _statPicked.Length; i++)
        if (_statPicked[i])
          hash = hash * 31 + i + 1;
      return hash;
    }
  }

  private void CopyPick()
  {
    _pickKeys.Clear();
    _pickStats.Clear();
    if (_context.Keys != null)
      _pickKeys.AddRange(_context.Keys);
    if (_context.Stats != null)
      _pickStats.AddRange(_context.Stats);
  }

  // ---- Carrying ----

  // Where a row let go above row `before` lands: anywhere from the front to under the last row.
  private int Landing(int before) => Mathf.Clamp(before, 0, Rows.Length);

  private void ClearLine()
  {
    _lineBefore = -1;
    foreach (KeyViewerLayerRowViewModel row in Rows)
      row.InsertAbove = row.InsertBelow = false;
  }

  /// <summary>
  /// Moves the <paramref name="moving"/> boxes together, keeping their order, to stand in front of the
  /// row that is <paramref name="before"/> from the front (the layer count: behind all); the pick in
  /// the pick lists follows them to their new places. False when that is where they were.
  /// Expects the layer list to be the viewer's order now.
  /// </summary>
  private bool Reorder(KeyViewerTab tab, IReadOnlyList<KeyViewerLayer> moving, int before)
  {
    int count = _layers.Count;
    bool[] carried = new bool[count];
    for (int m = 0; m < moving.Count; m++)
    for (int i = 0; i < count; i++)
      if (_layers[i].Stat == moving[m].Stat && _layers[i].Index == moving[m].Index)
        carried[i] = true;
    // The row `before` counts from the front; back to front it is count - 1 - before, and the boxes land
    // after it. One dropped on itself lands in front of the nearest one behind it that stays.
    int anchor = count - 1 - before;
    while (anchor >= 0 && carried[anchor])
      anchor--;
    _order.Clear();
    for (int i = 0; i <= anchor; i++)
      if (!carried[i])
        _order.Add(_layers[i]);
    for (int i = 0; i < count; i++)
      if (carried[i])
        _order.Add(_layers[i]);
    for (int i = anchor + 1; i < count; i++)
      if (!carried[i])
        _order.Add(_layers[i]);
    return KeyViewerOrder.Apply(tab, _order, _pickKeys, _pickStats);
  }
}
