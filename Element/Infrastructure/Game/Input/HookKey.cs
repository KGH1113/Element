using SkyHook;

namespace Element.Infrastructure.Game.Input;

internal readonly struct HookKey
{
  public readonly KeyLabel Label;
  public readonly ushort Native;

  public HookKey(KeyLabel label, ushort native)
  {
    Label = label;
    Native = native;
  }
}
