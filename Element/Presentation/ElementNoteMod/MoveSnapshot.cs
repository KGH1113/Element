using System;
using Element.Application.ElementNoteMod;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// What the window knows at one moment, read from the install once a frame;
/// it changes only when the install does.
/// </summary>
internal readonly struct MoveSnapshot : IEquatable<MoveSnapshot>
{
  public MoveSnapshot(
    ElementNoteModStep step,
    ElementNoteModStage stage,
    ElementNoteModFailure failure,
    int attempt,
    bool again,
    long received,
    long total,
    bool canCancel,
    bool hand,
    bool foot,
    int wait,
    bool windows
  )
  {
    Step = step;
    Stage = stage;
    Failure = failure;
    Attempt = attempt;
    Again = again;
    Received = received;
    Total = total;
    CanCancel = canCancel;
    Hand = hand;
    Foot = foot;
    Wait = wait;
    Windows = windows;
  }

  public ElementNoteModStep Step { get; }

  public ElementNoteModStage Stage { get; }

  /// <summary>Why it stopped while failed; null otherwise.</summary>
  public ElementNoteModFailure Failure { get; }

  public int Attempt { get; }

  public bool Again { get; }

  /// <summary>Bytes of the package received so far.</summary>
  public long Received { get; }

  public long Total { get; }

  public bool CanCancel { get; }

  public bool Hand { get; }

  public bool Foot { get; }

  /// <summary>Seconds left before GitHub said to try again; 0 when there is no wait.</summary>
  public int Wait { get; }

  public bool Windows { get; }

  /// <summary>Why it stopped, or null.</summary>
  public ElementNoteModProblem? Problem =>
    Step == ElementNoteModStep.Failed ? Failure?.Problem ?? ElementNoteModProblem.Unknown : null;

  public bool Equals(MoveSnapshot other) =>
    Step == other.Step
    && Stage == other.Stage
    && ReferenceEquals(Failure, other.Failure)
    && Attempt == other.Attempt
    && Again == other.Again
    && Received == other.Received
    && Total == other.Total
    && CanCancel == other.CanCancel
    && Hand == other.Hand
    && Foot == other.Foot
    && Wait == other.Wait
    && Windows == other.Windows;

  public override bool Equals(object obj) => obj is MoveSnapshot other && Equals(other);

  public override int GetHashCode()
  {
    unchecked
    {
      int hash = (int)Step * 397 ^ (int)Stage;
      hash = hash * 397 ^ (Failure?.GetHashCode() ?? 0);
      hash = hash * 397 ^ Received.GetHashCode();
      hash = hash * 397 ^ Total.GetHashCode();
      return hash * 397 ^ Attempt ^ Wait << 8;
    }
  }
}
