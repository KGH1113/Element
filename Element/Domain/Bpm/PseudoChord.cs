namespace Element.Domain.Bpm;

/// <summary>
/// What <see cref="PseudoChordDetector"/> found from the current tile: a pseudo chord
/// (keys pressed so close together they are played as one), a run of equally short
/// tiles, or neither. Both hold the values through <see cref="HeldThrough"/>.
/// </summary>
internal readonly struct PseudoChord
{
  private PseudoChord(int keys, double bpm, int heldThrough)
  {
    Keys = keys;
    Bpm = bpm;
    HeldThrough = heldThrough;
  }

  public static PseudoChord None => new(0, 0d, -1);

  public static PseudoChord Run(int lastTile) => new(0, 0d, lastTile);

  public static PseudoChord Chord(int keys, double bpm, int lastTile) => new(keys, bpm, lastTile);

  public bool IsChord => Keys > 1;

  /// <summary>Keys in the chord; 0 when it is not one.</summary>
  public int Keys { get; }

  /// <summary>The chord's BPM as one beat, from its first key to the key after it.</summary>
  public double Bpm { get; }

  /// <summary>The last tile the values stay the same through; -1 for none.</summary>
  public int HeldThrough { get; }
}
