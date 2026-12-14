namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>What the key viewer column asks of the editing screen.</summary>
internal interface IKeyViewerColumnActions
{
  /// <summary>
  /// The column changed the working tab (or the padding): one undo step.
  /// Edits with the same non-null <paramref name="mergeKey"/> in a row (a
  /// drag, typing in one field, a color being picked) are one step; null is
  /// always a step of its own.
  /// </summary>
  void Edited(object mergeKey);

  /// <summary>
  /// The canvas shows the key at <paramref name="key"/> held down while its
  /// pressed colors are being picked, and lets it go after.
  /// </summary>
  void ShowPressed(int key, bool pressed);

  /// <summary>The player typed how many times the key at <paramref name="key"/> was pressed; 0 starts it over.</summary>
  void SetCount(int key, int count);

  /// <summary>
  /// The column added a key or a stat to the tab (after <see cref="Edited"/>
  /// for it): the canvas picks it.
  /// </summary>
  void Added(KeyViewerColumnSelection added);
}
