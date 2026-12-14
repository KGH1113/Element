namespace Element.Application.ElementNoteMod;

/// <summary>ElementNoteMod's folder in the game's Mods folder.</summary>
internal interface IElementNoteModFolder
{
  /// <summary>ElementNoteMod is there, whether UMM loaded it yet or not.</summary>
  bool IsInstalled { get; }

  /// <summary>A path next to the Mods folder for the package while it downloads; nothing is there yet.</summary>
  string NewDownload();

  /// <summary>Unpacks <paramref name="archive"/> into the Mods folder as ElementNoteMod. Worker thread.</summary>
  void Install(string archive);

  /// <summary>Removes a download, whatever happened to it.</summary>
  void Discard(string download);
}
