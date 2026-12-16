using System;
using System.Collections.Generic;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Ui.Widgets;
using TMPro;
using UnityEngine;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// The overlay fonts' own materials draw the little black drop shadow and the
/// hair of outline every overlay text has had. A key viewer's words (labels,
/// counts, stats) have neither, as in ElementNote: each font's material is
/// copied once without them and every box of the viewer shares the copy. A
/// count's own stroke is set on its text afterwards, as before.
/// </summary>
internal sealed class KeyViewerFontMaterials : IDisposable
{
  private static readonly OverlayTextShadow NoShadow = OverlayTextShadow.From(
    new OverlayShadowLook(Color.clear, 0, 0, 0, 0)
  );

  private readonly Dictionary<int, (Material Source, Material Copy)> _plain = new();
  private readonly List<int> _gone = new();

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

  public void Dispose()
  {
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
