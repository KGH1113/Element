namespace Element.Infrastructure.Game.Input;

/// <summary>Reconciles one binding's ordered events with its sampled physical state.</summary>
internal struct ViewerKeyState
{
  private const double SettleSeconds = .05;
  private bool _seen;
  private bool _suppressed;
  private bool _confirmed;
  private double _until;
  public bool Down { get; private set; }
  public bool Recovered { get; private set; }

  public void Edge(bool down, double now)
  {
    if (down && Down)
      return;
    _seen = true;
    _suppressed = _confirmed = Recovered = false;
    Down = down;
    _until = now + SettleSeconds;
  }

  // Return true only when the sample supplies a missing transition.
  public bool Changed(bool held, double now)
  {
    // A viewer may attach long after focus returned or a private test ended.
    // A binding first seen already held cannot be counted as a new press.
    if (!_seen)
    {
      _seen = true;
      _suppressed = held;
    }
    if (_suppressed)
    {
      _suppressed = held;
      return false;
    }
    if (held && Down)
      _confirmed = true;
    // A sample can lag a real edge. Do not truncate a real press if this
    // reader has never actually seen the key held.
    if (held == Down || now < _until || (!held && !_confirmed))
      return false;
    Down = _confirmed = Recovered = held;
    return true;
  }
}
