namespace Element.Application.ElementNoteMod;

/// <summary>ElementNoteMod's folder in the game's Mods folder.</summary>
internal interface IElementNoteModFolder
{
  /// <summary>ElementNoteMod is there and whole, whether UMM loaded it yet or not.</summary>
  bool IsInstalled { get; }

  /// <summary>A path next to the Mods folder for the package while it downloads; nothing is there yet.</summary>
  string NewDownload();

  /// <summary>
  /// Before a download: throws <see cref="ElementNoteModException"/> when the
  /// Mods folder can't be written, or hasn't room for <paramref name="downloadBytes"/>
  /// more and the <paramref name="unpackedBytes"/> it unpacks to (0: not known).
  /// </summary>
  void Prepare(long downloadBytes, long unpackedBytes);

  /// <summary>
  /// Unpacks <paramref name="archive"/> into the Mods folder as ElementNoteMod.
  /// An ElementNoteMod already there counts as done. Worker thread; throws
  /// <see cref="ElementNoteModException"/> for a cause it knows.
  /// </summary>
  void Install(string archive);

  /// <summary>Removes a download, whatever happened to it.</summary>
  void Discard(string download);
}
