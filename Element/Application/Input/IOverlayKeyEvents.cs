namespace Element.Application.Input;

internal interface IOverlayKeyEvents
{
  void Resume();
  void Drain(OverlayKeyPump pump, double now, bool missedFrames);
}
