using System.Collections.Generic;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Ui.Widgets;
using ElementKit;
using ElementUI;
using TMPro;
using UnityEngine;

namespace Element.Presentation.Overlay.Mods;

/// <summary>
/// ElementUI reapplies the base material on font and text style changes.
/// Follow TMP's material notification so fallback glyphs inherit the same
/// distance field edge. No extra text meshes or per-frame work.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent]
internal sealed class ModTextOutline : MonoBehaviour
{
  // Only live colors hold a material. Dragging a color picker must not leave
  // a permanent material for every intermediate value.
  private sealed class Shared
  {
    public Material Material;
    public int Users;
  }

  // At full dilation the unlit pixels of a small SDF glyph can acquire
  // opacity, leaving a rectangle on a bright scene. Reserve a little of
  // the field for antialiasing and sharpen the transition on this copy.
  private const float EdgeScale = .92f;
  private static readonly int Sharpness = Shader.PropertyToID("_Sharpness");
  private static readonly Dictionary<(int, OverlayTextShadow), Shared> Materials = new();
  private TMP_Text _text;
  private OverlayTextShadow _look;
  private Material _base;
  private Shared _shared;
  private (int, OverlayTextShadow) _key;

  [Pure]
  public static OverlayTextShadow Resolve(Paint color, float width) =>
    width > 0 && color != null
      ? OverlayTextShadow.From(new OverlayShadowLook(Painting.Solid(color), 0, 0, Mathf.Min(width, 5) * EdgeScale, 0))
      : default;

  public static void Draw(TMP_Text text, OverlayTextShadow look)
  {
    if (!text.TryGetComponent<ModTextOutline>(out var edge))
    {
      if (!look.Shows)
        return;
      edge = text.gameObject.AddComponent<ModTextOutline>();
    }
    edge._look = look;
    if (edge.isActiveAndEnabled)
      edge.Sync();
  }

  private void OnEnable()
  {
    _text = GetComponent<TMP_Text>();
    _text.RegisterDirtyMaterialCallback(Sync);
    Sync();
  }

  private void Sync()
  {
    var current = _text.fontSharedMaterial;
    if (current == null)
      return;
    if (_shared == null || current != _shared.Material)
      _base = current;
    var key = (_base.GetInstanceID(), _look);
    if (!_look.Shows)
    {
      Release();
      if (current != _base)
        _text.fontSharedMaterial = _base;
      return;
    }
    if (_shared == null || !_key.Equals(key))
    {
      Release();
      _key = key;
      if (!Materials.TryGetValue(key, out _shared))
      {
        var material = new Material(_base) { name = "Element text outline" };
        _look.ApplyTo(material);
        if (material.HasProperty(Sharpness))
        {
          float edge = .35f * _look.Dilate / (100f * EdgeScale);
          material.SetFloat(Sharpness, Mathf.Max(edge, material.GetFloat(Sharpness)));
        }
        _shared = new Shared { Material = material };
        Materials.Add(key, _shared);
      }
      _shared.Users++;
    }
    if (current != _shared.Material)
      _text.fontSharedMaterial = _shared.Material;
  }

  private void OnDisable()
  {
    if (_text != null)
    {
      _text.UnregisterDirtyMaterialCallback(Sync);
      if (_shared != null && _base != null && _text.fontSharedMaterial == _shared.Material)
        _text.fontSharedMaterial = _base;
    }
    Release();
    _base = null;
  }

  private void Release()
  {
    if (_shared == null)
      return;
    if (--_shared.Users == 0)
    {
      Materials.Remove(_key);
      UiFactory.Destroy(_shared.Material);
    }
    _shared = null;
  }
}
