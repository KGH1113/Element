namespace Element.Presentation.ElementNoteMod;

/// <summary>Where one of the window's three rows is: not yet, now, done, or where it stopped.</summary>
internal enum MoveRowState
{
  Idle,
  Active,
  Done,
  Bad,
}
