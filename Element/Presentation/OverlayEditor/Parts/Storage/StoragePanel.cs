using System.Collections.Generic;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Popovers;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// Where the storage panel stands: the left of the editor, as wide as the
/// property column on the right, from under the top bar down to the dock,
/// as tall as its cards. The preview keeps to the space between.
/// </summary>
internal sealed class StoragePanel
{
  /// <summary>How wide the panel is: the property column's width.</summary>
  public const float PanelWidth = KeypadView.Width;

  /// <summary>Where the panel ends on the left of every editor, in frame units.</summary>
  public static float RightEdge => EditorFramePanel.Margin + PanelWidth;

  private readonly ScreenPanel _panel;
  private readonly StoragePanelViewModel _model;

  public StoragePanel(EditorFramePanel screen, InputDockPanel dock, IStorageActions actions, IReadOnlyList<StorageCardViewModel> cards)
  {
    Left = EditorFramePanel.Margin;
    float top = EditorFramePanel.TopBar + InspectorPanel.Gap,
      bottom = dock.Top - InspectorPanel.Gap;
    _model = new StoragePanelViewModel(actions);
    _model.Show(cards);
    _panel = screen.Panel("Storage", Color.clear);
    _panel.Mount(screen.NewBackend(), new StoragePanelView(_model, bottom - top), _model, PanelWidth, followsContent: true);
    _panel.Root.anchoredPosition = new Vector2(Mathf.Round(Left), -Mathf.Round(top));
  }

  public float Left { get; }

  /// <summary>The panel's right edge, in frame units; the preview starts after it.</summary>
  public float Right => Left + PanelWidth;

  /// <summary>The panel's model: its cards and the list "+" opens.</summary>
  public StoragePanelViewModel Model => _model;

  /// <summary>The cards are these from now on.</summary>
  public void Show(IReadOnlyList<StorageCardViewModel> cards) => _model.Show(cards);

  public bool Contains(Vector2 screen) => PopoverPlacement.Contains(_panel.Root, screen);

  /// <summary>Once a frame: a press anywhere but the list "+" opened, or "+" itself, closes that list.</summary>
  public void Tick()
  {
    if (!_model.AddMenuOpen.Value || !Input.GetMouseButtonDown(0))
      return;
    Vector2 pointer = Input.mousePosition;
    if (!Over("Storage types", pointer) && !Over("Storage add", pointer))
      _model.AddMenuOpen.Value = false;
  }

  private bool Over(string name, Vector2 screen)
  {
    RectTransform part = Find(_panel.Root, name);
    return part != null && PopoverPlacement.Contains(part, screen);
  }

  private static RectTransform Find(Transform under, string name)
  {
    if (under == null)
      return null;
    if (under.name == name)
      return under as RectTransform;
    for (int i = 0; i < under.childCount; i++)
    {
      RectTransform found = Find(under.GetChild(i), name);
      if (found != null)
        return found;
    }
    return null;
  }
}
