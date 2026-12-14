namespace Element.Application.Input;

internal interface IOverlayKeySubscriber
{
  void OnKey(in OverlayKeyEvent key);
}
