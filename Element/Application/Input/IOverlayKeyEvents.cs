namespace Element.Application.Input;

internal interface IOverlayKeyEvents
{
  void Resume();
  void SetTest(bool active);
  void Drain(OverlayKeyPump pump, double now, bool missedFrames);
}
