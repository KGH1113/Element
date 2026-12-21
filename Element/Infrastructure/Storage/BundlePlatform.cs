using UnityEngine;

namespace Element.Infrastructure.Storage;

internal static class BundlePlatform
{
  public static string Directory =>
    UnityEngine.Application.platform switch
    {
      RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor => "Windows",
      RuntimePlatform.LinuxPlayer or RuntimePlatform.LinuxEditor => "Linux",
      RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor => "Mac",
      _ => null,
    };
}
