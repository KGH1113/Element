using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Element.Presentation.Overlay.Fonts;

/// <summary>
/// Copies of the overlay fonts' materials with another 그림자, one per font
/// and shadow, shared by every text that draws that shadow. Made the first
/// time a text asks; a font's copies go with the font. TMP's tag registry
/// can't forget a name, so every copy gets one of its own.
/// </summary>
internal sealed class OverlayShadowMaterials : IDisposable
{
  private static int s_serial;

  private readonly Dictionary<(int Source, OverlayTextShadow Shadow), Shadowed> _made = new();
  private readonly List<(int Source, OverlayTextShadow Shadow)> _forgetting = new();

  /// <summary>
  /// <paramref name="source"/> with <paramref name="shadow"/>; its tag
  /// switches a run to it in the font <paramref name="fontName"/> (null for
  /// a text's own font, which takes the material itself).
  /// </summary>
  public Shadowed Get(Material source, string fontName, in OverlayTextShadow shadow)
  {
    var key = (source.GetInstanceID(), shadow);
    if (_made.TryGetValue(key, out Shadowed made) && made.Material != null)
    {
      if (fontName != null && made.Tag == null)
        made.Tag = Register(made.Material, fontName);
      return made;
    }
    Material copy = new(source) { name = source.name + "Shadow" + ++s_serial };
    shadow.ApplyTo(copy);
    made = new Shadowed(copy, fontName != null ? Register(copy, fontName) : null);
    _made[key] = made;
    return made;
  }

  /// <summary>Frees the copies of <paramref name="source"/>, a font's material that is going.</summary>
  public void Forget(Material source)
  {
    if (source == null)
      return;
    int id = source.GetInstanceID();
    foreach (var key in _made.Keys)
      if (key.Source == id)
        _forgetting.Add(key);
    foreach (var key in _forgetting)
    {
      Object.Destroy(_made[key].Material);
      _made.Remove(key);
    }
    _forgetting.Clear();
  }

  public void Dispose()
  {
    foreach (Shadowed made in _made.Values)
      if (made.Material != null)
        Object.Destroy(made.Material);
    _made.Clear();
  }

  private static string Register(Material material, string fontName)
  {
    MaterialReferenceManager.AddFontMaterial(TMP_TextUtilities.GetHashCode(material.name), material);
    return "<font=\"" + fontName + "\" material=\"" + material.name + "\">";
  }

  internal sealed class Shadowed
  {
    public Shadowed(Material material, string tag)
    {
      Material = material;
      Tag = tag;
    }

    public Material Material { get; }

    public string Tag { get; set; }
  }
}
