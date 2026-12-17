namespace Element.Presentation.ElementNoteMod;

/// <summary>One stop on the route (GitHub, the internet, this computer): not reached, working, passed, or where it broke.</summary>
internal enum MoveNodeState : byte
{
  Idle,
  Active,
  Ok,
  Bad,
}
