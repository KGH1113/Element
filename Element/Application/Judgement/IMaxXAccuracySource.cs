namespace Element.Application.Judgement;

/// <summary>Reads the best X-Accuracy still possible from the game; Infrastructure implements it.</summary>
internal interface IMaxXAccuracySource
{
  /// <param name="tile">The tile the player is on; null reads it from the game.</param>
  /// <returns>0 to 1, or null while no level is there.</returns>
  float? Read(int? tile);

  /// <summary>
  /// Whether this judgment leaves the player on their tile, such as Too Early. After any
  /// other the planet moves on, and only then are the tiles left right again.
  /// </summary>
  bool StaysOnTile(HitMargin hit);
}
