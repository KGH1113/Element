using System.Collections.Generic;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Mods;
using UnityEngine;

namespace Element.Presentation.Overlay.Covers;

/// <summary>Placed elements with their own layer, and the editor panels above them.</summary>
internal sealed class ScreenSurfaces
{
  public List<ModOverlayElement> Elements { get; } = new();
  public bool SettingsOpen { get; private set; }
  public List<Rect> Panels { get; } = new();
  public int PanelVersion { get; private set; }

  public void SetSettingsOpen(bool open)
  {
    SettingsOpen = open;
    if (open)
      Hide();
  }

  public void Hide()
  {
    for (int i = Elements.Count - 1; i >= 0; i--)
      Elements[i].HideSurface();
  }

  public void SetPanels(IReadOnlyList<LayoutExclusion> panels)
  {
    int count = panels?.Count ?? 0;
    bool changed = Panels.Count != count;
    for (int i = 0; i < count; i++)
    {
      LayoutBounds bounds = panels[i].Bounds;
      Rect rect = new(bounds.X, bounds.Y, bounds.Width, bounds.Height);
      if (i >= Panels.Count)
        Panels.Add(rect);
      else if (!Panels[i].Equals(rect))
      {
        Panels[i] = rect;
        changed = true;
      }
    }
    if (Panels.Count > count)
      Panels.RemoveRange(count, Panels.Count - count);
    if (changed)
      PanelVersion++;
  }
}
