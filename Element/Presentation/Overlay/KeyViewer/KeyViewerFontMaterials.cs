using System;
using System.Collections.Generic;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Ui.Widgets;
using TMPro;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// Labels share a shadow-free copy per font. Counters can opt into their own
/// stroke. Share those materials by appearance and keep only the current palette.
/// </summary>
internal sealed class KeyViewerFontMaterials : IDisposable
{
  private static readonly OverlayTextShadow NoShadow = OverlayTextShadow.From(
    new OverlayShadowLook(Color.clear, 0, 0, 0, 0)
  );

  private readonly Dictionary<int, (Material Source, Material Copy)> _plain = new();
  private readonly List<int> _gone = new();
  private Dictionary<(int Font, Color32 Color, float Width), Material> _outlines = new();
  private Dictionary<(int Font, Color32 Color, float Width), Material> _next = new();

  /// <summary><paramref name="source"/> without a shadow or an outline; null stays null.</summary>
  public Material Plain(Material source)
  {
    if (source == null)
      return null;
    int id = source.GetInstanceID();
    if (_plain.TryGetValue(id, out var made) && made.Source == source && made.Copy != null)
      return made.Copy;
    if (made.Copy != null)
      UiFactory.Destroy(made.Copy);
    Forget();
    Material copy = new(source) { name = source.name + " Plain" };
    NoShadow.ApplyTo(copy);
    if (copy.HasProperty(ShaderUtilities.ID_OutlineWidth))
      copy.SetFloat(ShaderUtilities.ID_OutlineWidth, 0);
    _plain[id] = (source, copy);
    return copy;
  }

  // TMP caches outlineWidth and outlineColor separately from fontSharedMaterial.
  // Reassigning the plain font on a layout pass can silently drop an unchanged
  // stroke. Assign a complete material for each state, including the atlas.
  public Material Counter(Material plain, Color32 color, float size)
  {
    if (plain == null || color.a == 0)
      return plain;
    float width = Mathf.Clamp01(1.6f / Mathf.Max(1, size));
    var key = (plain.GetInstanceID(), color, width);
    if (_next.TryGetValue(key, out Material copy))
      return copy;
    if (_outlines.TryGetValue(key, out copy))
      _outlines.Remove(key);
    else
    {
      copy = new Material(plain) { name = plain.name + " Counter" };
      copy.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
      copy.SetColor(ShaderUtilities.ID_OutlineColor, color);
    }
    _next.Add(key, copy);
    return copy;
  }

  // Called after all spots have been configured. Dragging a color slider
  // cannot leave hundreds of unused materials attached to the drawing.
  public void FinishLayout()
  {
    foreach (var stale in _outlines.Values)
      UiFactory.Destroy(stale);
    _outlines.Clear();
    (_outlines, _next) = (_next, _outlines);
  }

  public void Dispose()
  {
    foreach (var material in _outlines.Values)
      UiFactory.Destroy(material);
    foreach (var material in _next.Values)
      UiFactory.Destroy(material);
    _outlines.Clear();
    _next.Clear();
    foreach (var made in _plain.Values)
      if (made.Copy != null)
        UiFactory.Destroy(made.Copy);
    _plain.Clear();
  }

  // The copies of fonts that were freed since go with them.
  private void Forget()
  {
    foreach (var pair in _plain)
      if (pair.Value.Source == null)
        _gone.Add(pair.Key);
    foreach (int id in _gone)
    {
      if (_plain[id].Copy != null)
        UiFactory.Destroy(_plain[id].Copy);
      _plain.Remove(id);
    }
    _gone.Clear();
  }
}
