namespace Element.Application.ElementNoteMod;

/// <summary>ElementNoteMod's folder, for bringing a version without its own updater to one that has it.</summary>
internal interface IElementNoteModUpgradeFolder : IElementNoteModFolder
{
  /// <summary>ElementNoteMod is there, and it is one that can't update itself (1.0.0 and older).</summary>
  bool NeedsUpgrade { get; }

  /// <summary>
  /// Puts the version in <paramref name="archive"/> beside the one that runs now,
  /// for the next start. The running version's files, its settings and its
  /// profiles are left alone, and a game closed halfway keeps the old version.
  /// Worker thread; throws <see cref="ElementNoteModException"/> for a cause it knows.
  /// </summary>
  void Upgrade(string archive);
}
