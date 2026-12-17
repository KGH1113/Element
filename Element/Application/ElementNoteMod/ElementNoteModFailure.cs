using System;

namespace Element.Application.ElementNoteMod;

/// <summary>Why the install stopped, with what the window needs to say it in numbers.</summary>
internal sealed class ElementNoteModFailure
{
  public ElementNoteModFailure(ElementNoteModProblem problem) => Problem = problem;

  public ElementNoteModProblem Problem { get; }

  /// <summary>What the install was doing when it stopped.</summary>
  public ElementNoteModStage Stage { get; set; }

  /// <summary>Bytes of the package received before it stopped.</summary>
  public long Received { get; set; }

  /// <summary>Bytes in the whole package; 0 when it wasn't known yet.</summary>
  public long Total { get; set; }

  /// <summary><see cref="ElementNoteModProblem.DiskFull"/>: how many more bytes must be freed.</summary>
  public long NeededBytes { get; set; }

  /// <summary><see cref="ElementNoteModProblem.DiskFull"/>: the Windows drive's letter, such as "C"; null elsewhere.</summary>
  public string Drive { get; set; }

  /// <summary><see cref="ElementNoteModProblem.SiteTrouble"/>: when GitHub said to come back (UTC); null when it didn't say.</summary>
  public DateTime? RetryAt { get; set; }

  /// <summary><see cref="ElementNoteModProblem.Unknown"/>: what happened, for the player to copy and ask about.</summary>
  public string Details { get; set; }
}
