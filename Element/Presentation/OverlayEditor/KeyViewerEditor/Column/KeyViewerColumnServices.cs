using System;
using Element.Configuration.KeyViewer;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// What the key viewer column needs besides the editing screen's context,
/// handed over where the screen is made: the overlay's fonts and images,
/// every viewer as edited (for the padding), the press counts of the open
/// viewer as the edit will keep them, and the name a pressed key is bound by.
/// Anything left null leaves its rows out or falls back quietly.
/// </summary>
internal sealed class KeyViewerColumnServices
{
  public Func<OverlayFonts> Fonts { get; set; }

  public OverlayImages Images { get; set; }

  public Element.Application.KeyViewer.IKeyViewerAxes Axes { get; set; }

  /// <summary>The viewer's name for a key or mouse button, such as "LEFT CTRL".</summary>
  public Func<KeyCode, string> BindingOf { get; set; }

  /// <summary>Every viewer as edited now.</summary>
  public Func<KeyViewerSettings> Viewers { get; set; }

  /// <summary>How many times the open viewer's key at a place was pressed.</summary>
  public Func<int, int> CountOf { get; set; }

  /// <summary>The player typed a key's count; 0 starts it over.</summary>
  public Action<int, int> SetCount { get; set; }

  public Func<bool> ReduceMotion { get; set; }
}
