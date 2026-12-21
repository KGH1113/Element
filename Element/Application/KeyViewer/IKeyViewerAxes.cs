namespace Element.Application.KeyViewer;

/// <summary>
/// The knobs a key viewer can follow: the game's own controller axes and the mouse wheel,
/// read on the main thread once a frame. An axis is named by a saved id that
/// stays the same between runs; "wheel" is the mouse wheel.
/// </summary>
internal interface IKeyViewerAxes
{
  /// <summary>
  /// How far the axis has turned, in whole turns: where it sits to begin with
  /// (0 to 1 along its travel), then every turn it has made since, so passing the
  /// end of an endless knob goes on to 1.02 rather than back to 0.02 and
  /// the reader shows <c>turns * 360 * sensitivity</c> degrees. False when the axis
  /// is not there now (unplugged, unknown, not supported here); asking again
  /// in the same frame gives the same number.
  /// </summary>
  bool TryRead(string axisId, out float turns);

  /// <summary>
  /// For a binding screen: call it every frame while it waits for the player to move a
  /// knob. The first call only notes where everything rests; later calls say true, with
  /// the id of the one that moved, once an axis has moved well away from there (a
  /// neutral or jittering one never does). Stop calling to cancel; a call after a
  /// pause of half a second or after an answer notes the resting places anew.
  /// </summary>
  bool TryCapture(out string axisId);

  /// <summary>A short name for the axis to show the player: the device and its axis.</summary>
  string Label(string axisId);
}
