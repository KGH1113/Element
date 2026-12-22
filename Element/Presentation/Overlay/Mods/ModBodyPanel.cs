using System;
using System.Collections.Generic;
using System.Reflection;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.Overlay.Mods;

/// <summary>
/// Where a mod's element shows its ElementUI body: a top-left anchored rect
/// sized to what the body takes, drawn in the overlay's look
/// (<see cref="ModOverlayTheme"/>). Only Element's own code reaches UGUI
/// here; a mod's <c>Configure</c> or native view draws nothing. When the
/// overlay's font or the highlight color changes, the body is made again, at
/// most a few times a second while a player drags a color.
/// </summary>
internal sealed class ModBodyPanel : IDisposable
{
  private const float RedrawGap = .25f;

  // Element, ElementKit and ElementUI draw; mods compose.
  private static readonly Assembly[] Trusted =
  {
    typeof(ModBodyPanel).Assembly,
    typeof(ElementKit.OverlayElement).Assembly,
    typeof(UI).Assembly,
    typeof(UguiBackend).Assembly,
  };

  // The parts bodies use (ElementKit's Painting), drawn the way Element's own elements look.
  private static readonly ModOverlayParts Parts = new();

  private readonly Transform _parent;
  private readonly string _name;
  private readonly ModBodyScale _scale = new();
  private OverlayFonts _fonts;
  private ModOverlayTheme _theme;
  private RectTransform _root;
  private UiHost _host;
  private Func<View> _make;
  private int _fontVersion;
  private UiLook _look;
  private float _redrawnAt = float.NegativeInfinity;

  public ModBodyPanel(Transform parent, string name, OverlayFonts fonts)
  {
    _parent = parent;
    _name = name;
    _fonts = fonts;
  }

  /// <summary>The rect the body is drawn in; null before it shows.</summary>
  public RectTransform Root => _root;

  /// <summary>What the body takes, in the element's units; zero before it shows.</summary>
  public Vector2 Size => _root != null ? _root.sizeDelta : Vector2.zero;

  /// <summary>Whether a body is shown.</summary>
  public bool Shown => _host != null;

  /// <summary>The body was laid out at another size (<see cref="Size"/>), as its settings or what it reads changed.</summary>
  public event Action Resized;

  /// <summary>The fonts the body's words asked for, so Element keeps them loaded.</summary>
  public IEnumerable<string> UsedFonts => _theme != null ? _theme.Used : Array.Empty<string>();

  /// <summary>
  /// Shows the body <paramref name="make"/> builds, and builds it again when it
  /// has to be drawn anew. Null and the error when building or mounting it
  /// threw, or when it reached for UGUI on its own; nothing shows then.
  /// </summary>
  public Exception Show(Func<View> make)
  {
    _make = make;
    return Mount();
  }

  public void SetFonts(OverlayFonts fonts)
  {
    if (ReferenceEquals(fonts, _fonts))
      return;
    _fonts = fonts;
    _fontVersion = -1;
  }

  /// <summary>
  /// Once a frame while shown: the edges follow <paramref name="pixelsPerUnit"/>,
  /// and a new overlay font, highlight color or language draws the body anew. Null, or
  /// the error that stopped the new body.
  /// </summary>
  public Exception Tick(float pixelsPerUnit)
  {
    _scale.Set(pixelsPerUnit);
    if (_host == null || _make == null)
      return null;
    bool stale = (_fonts?.Version ?? 0) != _fontVersion || !_look.IsCurrent;
    // Only a dragged color is held back; another language is drawn at once.
    if (!stale || (_look.SpeaksNow && Time.unscaledTime - _redrawnAt < RedrawGap))
      return null;
    return Mount();
  }

  /// <summary>Takes the body away.</summary>
  public void Clear()
  {
    _make = null;
    Unmount();
  }

  public void Dispose() => Clear();

  private Exception Mount()
  {
    Unmount();
    if (_make == null)
      return null;
    global::ElementKit.Painting.Host ??= Parts;
    _redrawnAt = Time.unscaledTime;
    _fontVersion = _fonts?.Version ?? 0;
    _look = UiLook.Now;
    _theme = new ModOverlayTheme(_fonts);
    UguiBackend backend = new(_theme) { NativeAccess = IsTrusted };
    GameObject holder = new(_name, typeof(RectTransform));
    holder.layer = _parent.gameObject.layer;
    _root = holder.GetComponent<RectTransform>();
    _root.SetParent(_parent, false);
    _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
    _root.anchoredPosition = Vector2.zero;
    // A refusal, or an error while the body is first laid out, is the mod's: it stops the element.
    Exception reported = null;
    void Catch(Exception exception) => reported ??= exception;
    ElementUI.Runtime.ErrorReported += Catch;
    try
    {
      View view = _make();
      if (view == null)
        throw new InvalidOperationException("Body returned no view.");
      _host = UiHost.Mount(_root, backend, view.Environment(ModBodyScale.Key, _scale));
      _host.FitContent(float.NaN, followChanges: true);
      // After the host sized its rect: the element follows in the same flush.
      _host.Root.ContentSizeChanged += _ => Resized?.Invoke();
    }
    catch (Exception exception)
    {
      reported ??= exception;
    }
    finally
    {
      ElementUI.Runtime.ErrorReported -= Catch;
    }
    if (reported == null)
      return null;
    Unmount();
    return reported;
  }

  /// <summary>Whether <paramref name="owner"/> may reach UGUI in a mod's body: Element's, ElementKit's and ElementUI's own code.</summary>
  internal static bool IsTrusted(Assembly owner) => owner != null && Array.IndexOf(Trusted, owner) >= 0;

  private void Unmount()
  {
    _host = null;
    if (_root != null)
      UiFactory.Destroy(_root.gameObject);
    _root = null;
  }
}
