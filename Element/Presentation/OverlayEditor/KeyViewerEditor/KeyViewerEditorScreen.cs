using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Application.Layout;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class KeyViewerEditorScreen : IViewerEditor, IKeyViewerEditorContext, IKeyViewerEditorActions
{
  private readonly Func<Transform> _parent;
  private readonly TMP_FontAsset _font;
  private readonly ElementSettings _settings;
  private readonly Action<string> _resetCounts;
  private readonly Func<IKeyViewerCanvas> _makeCanvas;
  private readonly Func<IKeyViewerColumn> _makeColumn;
  private readonly Func<string, string, int> _countOf;
  private readonly Action<string, string, int> _setCount;
  private readonly Event _event = new();
  private KeyViewerSession _session;
  private Action<bool> _closed;
  private ViewerChooserViewModel _bar;
  private ViewerGalleryPanel _gallery;
  private IKeyViewerCanvas _canvas;
  private IKeyViewerColumn _column;
  private RectTransform _canvasArea,
    _columnArea;
  private KeyViewerLimb _limb;
  private readonly List<int> _keys = new(),
    _stats = new();

  public KeyViewerEditorScreen(
    Transform parent,
    TMP_FontAsset font,
    ElementSettings settings,
    Action<string> resetCounts,
    Func<IKeyViewerCanvas> makeCanvas = null,
    Func<IKeyViewerColumn> makeColumn = null,
    Func<string, string, int> countOf = null,
    Action<string, string, int> setCount = null
  )
    : this(() => parent, font, settings, resetCounts, makeCanvas, makeColumn, countOf, setCount) { }

  // The layout editor creates its canvas only when it first opens.
  public KeyViewerEditorScreen(
    Func<Transform> parent,
    TMP_FontAsset font,
    ElementSettings settings,
    Action<string> resetCounts,
    Func<IKeyViewerCanvas> makeCanvas = null,
    Func<IKeyViewerColumn> makeColumn = null,
    Func<string, string, int> countOf = null,
    Action<string, string, int> setCount = null
  )
  {
    _parent = parent;
    _font = font;
    _settings = settings;
    _resetCounts = resetCounts;
    _makeCanvas = makeCanvas;
    _makeColumn = makeColumn;
    _countOf = countOf;
    _setCount = setCount;
  }

  internal Vector2Int? Viewport { get; set; }
  public EditorFramePanel Frame { get; private set; }
  public bool IsOpen => Frame != null;
  public KeyViewerTab Tab => _session?.Tab;
  public KeyViewerNoteSettings Notes => _session.Working.Notes;
  public IReadOnlyList<int> Keys => _keys;
  public IReadOnlyList<int> Stats => _stats;

  /// <summary>Every viewer as edited now (the padding lives here); null while closed.</summary>
  public KeyViewerSettings Working => _session?.Working;

  /// <summary>How many times the key at <paramref name="key"/> of the open viewer was pressed, as Done will keep it.</summary>
  public int CountOf(int key) =>
    Tab != null && key >= 0 && key < Tab.Keys.Count ? _session.Count(Tab, Tab.Keys[key]) : 0;

  /// <summary>The player typed a key's count (0 starts it over): a step to undo, kept on Done.</summary>
  public void SetCount(int key, int count)
  {
    if (Tab == null || key < 0 || key >= Tab.Keys.Count)
      return;
    _session.SetCount(Tab, Tab.Keys[key], count);
    UpdateBar();
    Refresh(false);
  }

  bool IContentEditor.Open(IOverlayLayoutTarget target, Action<bool> closed)
  {
    if (target?.TemplateId != OverlayElementKinds.KeyViewer)
      return false;
    return Open(_settings.OverlayLayouts.Find(layout => layout.Id == target.Id)?.KeyViewer?.TabId, closed);
  }

  void IViewerEditor.Open(string tabId, Action<bool> closed) => Open(tabId, closed);

  internal bool Open(string tabId, Action<bool> closed)
  {
    Close(false, false);
    _closed = closed;
    _session = new(_settings, tabId, _resetCounts, _countOf, _setCount);
    _limb = Tab?.Limb ?? KeyViewerLimb.Hand;
    Build();
    return true;
  }

  private void Build()
  {
    TearDown();
    _bar = new(ChangeLimb, ToggleGallery);
    UpdateBar();
    Frame = new EditorFramePanel(
      "Key viewer editor",
      _parent(),
      _font,
      () => _settings.ReduceUiMotion,
      L("키뷰어 편집", "Edit key viewer"),
      () => Close(false, true),
      () => Close(true, true),
      false,
      () => _session.Dirty,
      new ViewerChooserView(_bar),
      Viewport
    );
    float top = EditorFramePanel.TopBar + InspectorPanel.Gap;
    float left = Frame.ContentLeft + Frame.ContentWidth - KeypadView.Width;
    float height = Frame.Height - top - 16;
    _canvasArea = Frame
      .Ui.Panel(
        "Viewer canvas",
        Frame.Frame,
        Frame.ContentLeft,
        top,
        left - Frame.ContentLeft - 16,
        height,
        UiPalette.EditorControlOff
      )
      .rectTransform;
    _columnArea = Frame
      .Ui.Panel("Viewer column", Frame.Frame, left, top, KeypadView.Width, height, UiPalette.EditorControl)
      .rectTransform;
    _gallery = new ViewerGalleryPanel(Frame, _session, Changed, UpdateBar);
    MountParts();
    if (Tab == null)
      _gallery.Show(_limb);
  }

  private void MountParts()
  {
    if (Tab == null)
      return;
    _canvas = _makeCanvas?.Invoke();
    _column = _makeColumn?.Invoke();
    _canvas?.Build(_canvasArea, this, this);
    _column?.Build(_columnArea, this, this);
  }

  private void UpdateBar()
  {
    _bar.Limb.Value = _limb;
    _bar.Name.Value = Tab?.Limb == _limb ? Tab.Name : L("키뷰어", "Viewers");
  }

  private void ChangeLimb(KeyViewerLimb limb)
  {
    _gallery.Hide();
    if (Tab?.Limb == limb)
      return;
    _limb = limb;
    KeyViewerTab tab = _session.First(limb);
    _session.Choose(tab);
    Changed();
    if (tab == null)
      _gallery.Show(limb);
  }

  private void ToggleGallery()
  {
    if (_gallery.Visible)
      _gallery.Hide();
    else
      _gallery.Show(_limb);
  }

  private void Changed()
  {
    _keys.Clear();
    _stats.Clear();
    if (Tab != null)
      _limb = Tab.Limb;
    UpdateBar();
    if (Tab == null)
      DisposeParts();
    else if (_canvas == null && _column == null)
      MountParts();
    else
      Refresh(true);
  }

  public void Select(IReadOnlyList<int> keys = null, IReadOnlyList<int> stats = null)
  {
    if (Tab == null || ReferenceEquals(keys, _keys) || ReferenceEquals(stats, _stats))
      return;
    _keys.Clear();
    _stats.Clear();
    if (keys != null)
      Copy(keys, _keys, Tab.Keys.Count);
    if (_keys.Count == 0 && stats != null)
      Copy(stats, _stats, Tab.Stats.Count);
    Refresh(false);
  }

  private static void Copy(IReadOnlyList<int> source, List<int> target, int count)
  {
    for (int i = 0; i < source.Count; i++)
      if (source[i] >= 0 && source[i] < count && !target.Contains(source[i]))
        target.Add(source[i]);
  }

  public void Edited(object mergeKey)
  {
    for (int i = _keys.Count - 1; i >= 0; i--)
      if (_keys[i] >= Tab.Keys.Count)
        _keys.RemoveAt(i);
    for (int i = _stats.Count - 1; i >= 0; i--)
      if (_stats[i] >= Tab.Stats.Count)
        _stats.RemoveAt(i);
    _session.Edited(mergeKey, Time.unscaledTime);
    UpdateBar();
    Refresh(false);
  }

  private void Refresh(bool restored)
  {
    _canvas?.Refresh(restored);
    _column?.Refresh(restored);
  }

  public void ShowPressed(int key, bool pressed) => _canvas?.ShowPressed(key, pressed);

  public void Raise() => Frame?.Root.transform.SetAsLastSibling();

  public void Tick()
  {
    if (!IsOpen)
      return;
    if (!Viewport.HasValue && Frame.ViewChanged)
      Build();
    bool typing = _gallery.Typing || _column?.Typing == true;
    Frame.Tick();
    if (Frame.Asking)
      return;
    _gallery.Tick();
    if (_gallery.Asking)
      return;
    if (!_gallery.Visible)
    {
      _column?.Tick();
      if (!typing && _column?.Typing != true)
        _canvas?.Tick();
    }
    if (typing || _gallery.Typing || _column?.Typing == true)
      return;
    while (IsOpen && EditorKeys.NextKeyDown(_event))
    {
      if (_event.keyCode == KeyCode.Escape)
      {
        Escape();
        return;
      }
      if (EditorKeys.Command(_event, EditorKeys.Mac))
      {
        if (EditorKeys.IsEnter(_event.keyCode))
        {
          Close(true, true);
          return;
        }
        if (_event.keyCode == KeyCode.Z || _event.keyCode == KeyCode.Y)
        {
          _gallery.Hide();
          if (_session.Move(_event.shift || _event.keyCode == KeyCode.Y))
            Changed();
          continue;
        }
      }
      if (!_gallery.Visible)
        _canvas?.Key(_event);
    }
  }

  public void Escape()
  {
    if (!IsOpen || Frame.Asking || _gallery.Escape() || _column?.Escape() == true || _canvas?.Escape() == true)
      return;
    Close(true, true);
  }

  public void Close(bool commit, bool notify)
  {
    if (!IsOpen)
      return;
    Action<bool> closed = _closed;
    _gallery.Hide();
    _session.Finish(commit);
    TearDown();
    _keys.Clear();
    _stats.Clear();
    _closed = null;
    _session = null;
    InputGate.SetTextEditing(false);
    if (notify)
      closed?.Invoke(commit);
  }

  private void DisposeParts()
  {
    _canvas?.Dispose();
    _column?.Dispose();
    _canvas = null;
    _column = null;
  }

  private void TearDown()
  {
    _gallery?.Dispose();
    _gallery = null;
    DisposeParts();
    Frame?.Dispose();
    Frame = null;
    _bar?.Dispose();
    _bar = null;
    _canvasArea = _columnArea = null;
  }

  public void Dispose() => Close(false, false);
}
