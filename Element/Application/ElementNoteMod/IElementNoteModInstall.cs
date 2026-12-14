namespace Element.Application.ElementNoteMod;

/// <summary>The ElementNoteMod install as its window shows and drives it.</summary>
internal interface IElementNoteModInstall
{
  ElementNoteModStep Step { get; }

  /// <summary>Bytes of the package received so far.</summary>
  long Received { get; }

  /// <summary>Bytes in the whole package; 0 until known.</summary>
  long Total { get; }

  /// <summary>Starts the install, or tries it again after a failure. Returns at once.</summary>
  void Install();

  /// <summary>Game thread, each frame while the window is open: takes the install's outcome.</summary>
  void Tick();
}
