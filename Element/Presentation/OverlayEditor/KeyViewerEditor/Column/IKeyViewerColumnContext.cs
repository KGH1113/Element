using Element.Configuration.KeyViewer;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Images;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// What the key viewer column reads from the editing screen. The column
/// reads it again whenever the screen calls
/// <see cref="KeyViewerColumnViewModel.Show"/>: after the selection or the
/// viewer changed, and after undo.
/// </summary>
internal interface IKeyViewerColumnContext
{
  /// <summary>The viewer being edited: the screen's working copy, which the column changes in place.</summary>
  KeyViewerTab Tab { get; }
  Vector2 PlaceNew(float width, float height);

  /// <summary>
  /// Every viewer's settings, the screen's working copy: the notes every
  /// viewer shares (read only) and the padding around a viewer's keys,
  /// which the column changes in place.
  /// </summary>
  KeyViewerSettings Viewers { get; }

  /// <summary>What is picked on the canvas.</summary>
  KeyViewerColumnSelection Selection { get; }

  /// <summary>How many times the key at <paramref name="key"/> has been pressed.</summary>
  int CountOf(int key);

  /// <summary>The name a viewer's key is bound by (such as "LEFT CTRL") for a key or mouse button pressed.</summary>
  string BindingOf(KeyCode key);

  /// <summary>The overlay fonts, for the font lists.</summary>
  OverlayFonts Fonts { get; }

  /// <summary>The overlay images, for a key's pictures; null hides the picture rows.</summary>
  OverlayImages Images { get; }

  bool ReduceMotion { get; }
}
