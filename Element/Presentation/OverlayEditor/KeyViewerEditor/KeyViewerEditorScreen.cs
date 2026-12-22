using System;
using System.Collections.Generic;
using Element.Application.Input;
using Element.Application.KeyViewer;
using Element.Application.Layout;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.KeyViewer;
using Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.KeyViewerEditor;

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
  private Action<bool, KeyViewerTab> _closed;
  private ViewerChooserViewModel _bar;
  private ViewerGalleryPanel _gallery;
  private IKeyViewerCanvas _canvas;
  private IKeyViewerColumn _column;
  private RectTransform _canvasArea,
    _columnArea;
  private KeyViewerLayersPanel _layers;
  private bool _testing;
  internal bool Testing => _testing;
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
  internal KeyViewerImport Import { get; set; }
  public EditorFramePanel Frame { get; private set; }
  public bool IsOpen => Frame != null;
  public bool CanNavigate =>
    IsOpen && !Frame.Asking && !_gallery.Visible && !_gallery.Asking && (_testing || _column?.Typing != true);
  public KeyViewerTab Tab => _session?.Tab;

  public Vector2 PlaceNew(float width, float height) => _canvas?.PlaceNew(width, height) ?? Vector2.zero;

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
    var layout = _settings.OverlayLayouts.Find(item => item.Id == target.Id);
    return Open(KeyViewerLayout.Resolve(_settings.KeyViewers, layout?.KeyViewer)?.Id, closed);
  }

  void IViewerEditor.Open(string tabId, Action<KeyViewerTab> closed) =>
    OpenSession(tabId, (commit, selected) => closed?.Invoke(commit ? selected : null));

  internal bool Open(string tabId, Action<bool> closed) => OpenSession(tabId, (commit, _) => closed?.Invoke(commit));

  private bool OpenSession(string tabId, Action<bool, KeyViewerTab> closed)
  {
    Close(false, false);
    _closed = closed;
    _session = new(_settings, tabId, _resetCounts, _countOf, _setCount);
    if (Tab == null)
      _session.Add(KeyViewerLimb.Hand);
    Build();
    return true;
  }

  private void Build()
  {
    TearDown();
    _bar = new(ToggleGallery, History, () => SetTesting(!_testing));
    UpdateBar();
    Frame = new EditorFramePanel(
      "Key viewer editor",
      _parent(),
      _font,
      () => _settings.ReduceUiMotion,
      T.Screen.Title,
      () => Close(false, true),
      () => Close(true, true),
      false,
      () => _session.Dirty,
      new ViewerChooserView(_bar),
      Viewport
    );
    float top = EditorFramePanel.TopBar;
    float height = Frame.Height - top;
    float width = KeypadView.Width;
    float right = Frame.Width - width - 32;
    Color chrome = new Color32(20, 20, 22, 255);
    Color divider = new Color32(42, 42, 45, 255);
    Frame.Ui.Panel("Viewer header", Frame.Frame, 0, 0, Frame.Width, top, chrome, false).transform.SetAsFirstSibling();
    Frame.Ui.Panel("Header divider", Frame.Frame, 0, top - 1, Frame.Width, 1, divider, false);
    float left = KeyViewerLayersPanel.Width;
    var layersArea = Frame.Ui.Rect("Viewer layers", Frame.Frame, 0, top, left, height);
    _layers = new KeyViewerLayersPanel(layersArea, this, this);
    Frame.Ui.Panel("Layers divider", Frame.Frame, left, top, 1, height, divider, false);
    _canvasArea = Frame
      .Ui.Panel(
        "Viewer canvas",
        Frame.Frame,
        left + 1,
        top,
        right - left - 1,
        height,
        new Color32(28, 28, 30, 255),
        false
      )
      .rectTransform;
    Frame.Ui.Panel("Inspector backdrop", Frame.Frame, right, top, width + 32, height, chrome, false);
    Frame.Ui.Panel("Inspector divider", Frame.Frame, right, top, 1, height, divider, false);
    _columnArea = Frame.Ui.Rect("Viewer column", Frame.Frame, right + 16, top + 16, width, height - 32);
    _gallery = new ViewerGalleryPanel(Frame, _session, Changed, UpdateBar, Import);
    MountParts();
    ApplyTesting();
  }

  private void MountParts()
  {
    if (Tab == null)
      return;
    _canvas = _makeCanvas?.Invoke();
    _column = _makeColumn?.Invoke();
    _canvas?.Build(_canvasArea, this, this);
    _column?.Build(_columnArea, this, this);
    if (_canvas != null)
      InputGate.TrackpadViewport = _canvas;
  }

  private void UpdateBar()
  {
    _bar.Name.Value = Tab == null ? Strings.Common.KeyViewer : ViewerOverlayElement.NameOf(Tab);
    _bar.Placements.Value = _session.PlacementCount;
    _bar.CanUndo.Value = _session.CanUndo;
    _bar.CanRedo.Value = _session.CanRedo;
    _bar.Testing.Value = _testing;
  }

  private void History(bool redo)
  {
    if (_testing || _gallery.Asking)
      return;
    _gallery.Hide();
    if (_session.Move(redo))
      Changed();
  }

  private void SetTesting(bool testing)
  {
    if (_testing == testing || Frame.Asking || _gallery.Asking)
      return;
    _gallery.Hide();
    if (testing)
    {
      UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
    }
    _testing = testing;
    ApplyTesting();
    UpdateBar();
  }

  private void ApplyTesting()
  {
    _canvas?.SetTesting(_testing);
    _layers?.SetTesting(_testing);
    _column?.SetTesting(_testing);
  }

  private void ToggleGallery()
  {
    if (_gallery.Visible)
      _gallery.Hide();
    else
      _gallery.Show();
  }

  private void Changed()
  {
    _keys.Clear();
    _stats.Clear();
    UpdateBar();
    Refresh(true);
  }

  public void Select(IReadOnlyList<int> keys = null, IReadOnlyList<int> stats = null)
  {
    if (Tab == null)
      return;
    if (!ReferenceEquals(keys, _keys))
    {
      _keys.Clear();
      if (keys != null)
        Copy(keys, _keys, Tab.Keys.Count);
    }
    if (!ReferenceEquals(stats, _stats))
    {
      _stats.Clear();
      if (stats != null)
        Copy(stats, _stats, Tab.Stats.Count);
    }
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
    _layers?.Refresh(restored);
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
    {
      if (_testing)
      {
        _testing = false;
        ApplyTesting();
        UpdateBar();
      }
      return;
    }
    if (_testing)
    {
      if (!UnityEngine.Application.isFocused && !Viewport.HasValue)
        SetTesting(false);
      else
      {
        _canvas?.Tick();
        // Consume the entire frame, including shortcuts such as Backspace and Cmd+Z.
        while (EditorKeys.NextKeyDown(_event))
          if (_event.keyCode == KeyCode.Escape)
            SetTesting(false);
      }
      return;
    }
    _gallery.Tick();
    if (_gallery.Asking)
      return;
    if (!_gallery.Visible)
    {
      _layers?.Tick();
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
          History(_event.shift || _event.keyCode == KeyCode.Y);
          continue;
        }
      }
      if (!_gallery.Visible)
        _canvas?.Key(_event);
    }
  }

  public void Escape()
  {
    if (_testing)
    {
      SetTesting(false);
      return;
    }
    if (!IsOpen || Frame.Asking || _gallery.Escape() || _column?.Escape() == true || _canvas?.Escape() == true)
      return;
    Close(true, true);
  }

  public void Close(bool commit, bool notify)
  {
    if (!IsOpen)
      return;
    var closed = _closed;
    _gallery.Hide();
    string selected = Tab?.Id;
    _session.Finish(commit);
    TearDown();
    _keys.Clear();
    _stats.Clear();
    _closed = null;
    _session = null;
    _testing = false;
    InputGate.SetTextEditing(false);
    if (notify)
      closed?.Invoke(commit, commit ? _settings.KeyViewers.Find(selected) : null);
  }

  private void DisposeParts()
  {
    if (InputGate.TrackpadViewport == _canvas)
      InputGate.TrackpadViewport = null;
    _canvas?.Dispose();
    _column?.Dispose();
    _canvas = null;
    _column = null;
    _layers?.Dispose();
    _layers = null;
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
