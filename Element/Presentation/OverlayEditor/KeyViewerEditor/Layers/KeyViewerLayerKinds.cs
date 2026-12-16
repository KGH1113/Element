using Element.Configuration.KeyViewer;
using Element.Presentation.Ui.Graphics;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;

/// <summary>Which kind a viewer's boxes are, and the icon that stands for it.</summary>
internal static class KeyViewerLayerKinds
{
  /// <summary>A stat box is an image or a knob when its visual says so, a graph when its graph is on, else a stat.</summary>
  public static KeyViewerLayerKind Of(KeyViewerStat stat)
  {
    if (stat?.Visual?.Kind == KeyViewerVisualKind.Image)
      return KeyViewerLayerKind.Image;
    if (stat?.Visual?.Kind == KeyViewerVisualKind.Knob)
      return KeyViewerLayerKind.Knob;
    return stat?.Graph?.Enabled == true ? KeyViewerLayerKind.Graph : KeyViewerLayerKind.Stat;
  }

  public static UiIconKind IconOf(KeyViewerLayerKind kind) =>
    kind switch
    {
      KeyViewerLayerKind.Key => UiIconKind.KeyCap,
      KeyViewerLayerKind.Graph => UiIconKind.Graph,
      KeyViewerLayerKind.Image => UiIconKind.Image,
      KeyViewerLayerKind.Knob => UiIconKind.Knob,
      _ => UiIconKind.Stat,
    };
}
