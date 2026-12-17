namespace Element.Application.ElementNoteMod;

/// <summary>The ElementNoteMod install as its window shows and drives it, all on the game thread.</summary>
internal interface IElementNoteModInstall
{
  ElementNoteModStep Step { get; }

  /// <summary>What it is doing while <see cref="ElementNoteModStep.Installing"/>.</summary>
  ElementNoteModStage Stage { get; }

  /// <summary>While <see cref="ElementNoteModStage.Reconnecting"/>: which try this is, 1 or 2.</summary>
  int Attempt { get; }

  /// <summary>Whether the package is on its way a second time, the first having arrived broken.</summary>
  bool Again { get; }

  /// <summary>Bytes of the package received so far.</summary>
  long Received { get; }

  /// <summary>Bytes in the whole package; 0 until known.</summary>
  long Total { get; }

  /// <summary>Why it stopped while <see cref="ElementNoteModStep.Failed"/>; null otherwise.</summary>
  ElementNoteModFailure Failure { get; }

  /// <summary>Whether <see cref="Cancel"/> stops it now: until it starts moving files in.</summary>
  bool CanCancel { get; }

  /// <summary>Whether the player had ElementNote's hand viewer on, which comes back.</summary>
  bool HadHand { get; }

  /// <summary>Whether the player had ElementNote's foot viewer on, which comes back.</summary>
  bool HadFoot { get; }

  /// <summary>Starts the install from the beginning. Returns at once.</summary>
  void Install();

  /// <summary>Goes on from the bytes already received.</summary>
  void Resume();

  /// <summary>Stops the install and goes back to the question.</summary>
  void Cancel();

  /// <summary>After <see cref="ElementNoteModProblem.LayoutNotSaved"/>: moves and saves the viewers again.</summary>
  void Resave();

  /// <summary>Saves the settings and closes the game; a failed save says so instead.</summary>
  void Quit();

  /// <summary>Each frame while the window is open: takes the install's outcome.</summary>
  void Tick();
}
