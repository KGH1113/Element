namespace Element.Application.Input;

/// <summary>One key transition at Time in seconds on the overlay clock.</summary>
internal readonly struct OverlayKeyEvent
{
  public string Key { get; }
  public string Binding { get; }
  public bool Down { get; }
  public double Time { get; }

  public OverlayKeyEvent(string key, string binding, bool down, double time)
  {
    Key = key;
    Binding = binding;
    Down = down;
    Time = time;
  }
}
