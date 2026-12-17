using System;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.OverlayEditor.Parts.Dock;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// The key viewer editor's property column where the screen places it:
/// right of the canvas, the rows for what is picked one under another,
/// scrolling when taller than the screen, in the same column and look as
/// the text and mod editors'. A row's page opens in the column under a back
/// row; a color, font or picture opens its tool there too. While a key's
/// input is being recorded, the next key or mouse button (outside the
/// column) is the key's.
/// </summary>
internal sealed class KeyViewerColumnPanel : IDisposable
{
  /// <summary>As wide as the other editors' property column.</summary>
  public const float Width = ModEditorColumn.Width;

  private readonly ModEditorColumn _column;
  private readonly ModPickerContext _pickers;
  private readonly KeyViewerImagePicker _images;
  private readonly IKeyViewerColumnContext _context;

  /// <param name="frame">The editor's controls, in frame units.</param>
  /// <param name="area">Where the column stands, in frame units (<see cref="Width"/> wide).</param>
  /// <param name="backend">Draws a screen in the editor's look.</param>
  /// <param name="measure">How wide words are at the rows' size (13).</param>
  public KeyViewerColumnPanel(
    RectTransform frame,
    Rect area,
    Func<IBackend> backend,
    Func<string, float> measure,
    IKeyViewerColumnContext context,
    IKeyViewerColumnActions actions,
    Element.Application.KeyViewer.IKeyViewerAxes axes = null
  )
  {
    _context = context;
    ViewModel = new KeyViewerColumnViewModel(context, actions, axes);
    _pickers = new ModPickerContext(() => context.Fonts, context.ReduceMotion);
    // Each row's binding hands its edit to the screen itself, the field being the step.
    _column = new ModEditorColumn(frame, area, backend, null, null);
    _pickers.Column = _column;
    _images = context.Images != null ? new KeyViewerImagePicker(context.Images) : null;
    KeyViewerColumnParts parts = new(ViewModel, _pickers, _images);
    _column.Mount(new KeyViewerColumnView(ViewModel, parts), new KeyViewerColumnStyle(_column, measure), ViewModel);
  }

  /// <summary>The page open and what the rows edit. After the selection, the viewer or (with undo) the settings changed, call <see cref="Refresh"/>.</summary>
  public KeyViewerColumnViewModel ViewModel { get; }

  /// <summary>The rows' panel.</summary>
  public RectTransform Root => _column.Root;

  /// <summary>The open tool's panel (a color, a font list, pictures); null while none is open.</summary>
  public RectTransform ToolRoot => _column.ToolRoot;

  /// <summary>Where the column and its open tool start on the left, in frame units: the canvas keeps left of it.</summary>
  public float Left => _column.Left;

  /// <summary>
  /// Whether the keyboard (and, while recording, the mouse) is the column's:
  /// a field has it, or a key's input is being recorded. The screen leaves
  /// its keys (and canvas clicks) alone meanwhile.
  /// </summary>
  public bool Typing => Recording || _column.Typing;

  /// <summary>Whether a key's input is waiting for the next key.</summary>
  public bool Recording => ViewModel.Recording.Value != KeyViewerColumnViewModel.NotRecording;

  /// <summary>Whether something Esc would close is open: recording, a tool, a list, or a page.</summary>
  public bool HasPopover => Recording || _column.HasPopover || ViewModel.Depth > 0;

  /// <summary>
  /// The selection, the viewer or the settings changed (undo, redo): the
  /// rows read them again. An open tool closes, since it showed the old
  /// value; the open page stays while it still applies.
  /// </summary>
  public void Refresh()
  {
    _column.CloseTool();
    _pickers.Restored();
    ViewModel.Show();
  }

  /// <summary>
  /// Esc: stops recording, else closes the open tool or list, else goes back
  /// one page. False when nothing was open: the screen finishes.
  /// </summary>
  public bool Escape()
  {
    if (ViewModel.StopRecording())
      return true;
    if (_column.CloseTopPopover())
      return true;
    return ViewModel.Close();
  }

  /// <summary>Once a frame: a closed tool lets its keys go, counts follow presses, and a key being recorded is taken.</summary>
  public void Tick()
  {
    _column.Tick();
    _pickers.Tick();
    // A pressed color's tool closed: the keys show at rest again.
    if (_column.OpenTool == null)
      ViewModel.Pressing(false);
    ViewModel.Edit.Poll();
    if (ViewModel.Recording.Value == KeyViewerColumnViewModel.AxisRecording)
    {
      if (Input.GetKeyDown(KeyCode.Escape))
        ViewModel.StopRecording();
      else if (ViewModel.Axes != null && ViewModel.Axes.TryCapture(out string axis))
        ViewModel.RecordAxis(axis);
    }
    else if (Recording)
      TakeRecordedKey();
  }

  private void TakeRecordedKey()
  {
    KeyCode pressed = KeyCode.None;
    if (KeyCapture.TryPressed(out string name) && Enum.TryParse(name, false, out KeyCode key))
      pressed = key;
    else if (!OverColumn())
      for (int button = 0; button < 5 && pressed == KeyCode.None; button++)
        if (Input.GetMouseButtonDown(button))
          pressed = KeyCode.Mouse0 + button;
    if (pressed == KeyCode.None)
      return;
    string binding = _context.BindingOf(pressed);
    if (string.IsNullOrEmpty(binding))
    {
      ViewModel.StopRecording();
      return;
    }
    ViewModel.Recorded(binding, KeyViewerKeyLabels.Of(pressed));
  }

  // Clicks on the column are its own: pressing the input row again stops recording.
  private bool OverColumn() =>
    RectTransformUtility.RectangleContainsScreenPoint(_column.Root, Input.mousePosition, null)
    || (
      _column.ToolRoot != null
      && RectTransformUtility.RectangleContainsScreenPoint(_column.ToolRoot, Input.mousePosition, null)
    );

  public void Dispose()
  {
    ViewModel.Pressing(false);
    _pickers.Clear();
    _column.Dispose();
    _images?.Dispose();
  }
}
