using System.Collections.Generic;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Popovers;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// Where the storage panel stands: the left of the editor, from under the
/// top bar down to the dock, as tall as its rows. The preview keeps to the
/// space right of it.
/// </summary>
internal sealed class StoragePanel
{
  /// <summary>How wide the panel is.</summary>
  public const float PanelWidth = 248;

  /// <summary>Where the panel ends on the left of every editor, in frame units.</summary>
  public static float RightEdge => EditorFramePanel.Margin + PanelWidth;

  private readonly ScreenPanel _panel;
  private readonly StoragePanelViewModel _model = new();

  public StoragePanel(EditorFramePanel screen, InputDockPanel dock, IReadOnlyList<PropertyButtonViewModel> rows)
  {
    Left = EditorFramePanel.Margin;
    float top = EditorFramePanel.TopBar + InspectorPanel.Gap,
      bottom = dock.Top - InspectorPanel.Gap;
    _model.Show(rows);
    _panel = screen.Panel("Storage", Color.clear);
    _panel.Mount(screen.NewBackend(), new StoragePanelView(_model, bottom - top), _model, PanelWidth, followsContent: true);
    _panel.Root.anchoredPosition = new Vector2(Mathf.Round(Left), -Mathf.Round(top));
  }

  public float Left { get; }

  /// <summary>The panel's right edge, in frame units; the preview starts after it.</summary>
  public float Right => Left + PanelWidth;

  /// <summary>The rows are these from now on.</summary>
  public void Show(IReadOnlyList<PropertyButtonViewModel> rows) => _model.Show(rows);

  public bool Contains(Vector2 screen) => PopoverPlacement.Contains(_panel.Root, screen);
}
