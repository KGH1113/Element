using System;
using System.IO;
using UnityEngine;

namespace Element.Infrastructure.Storage;

/// <summary>The rain shader is optional. A missing or incompatible bundle leaves the CPU renderer available.</summary>
internal sealed class KeyViewerRainBundle : IDisposable
{
  private AssetBundle _bundle;

  public Shader Load(string runtimePath, Action<string> warn)
  {
    string platform = BundlePlatform.Directory;
    if (platform == null || !SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat))
      return null;

    string path = Path.Combine(runtimePath, "Assets", "Rain", platform, "elementrain");
    try
    {
      if (File.Exists(path))
        _bundle = AssetBundle.LoadFromFile(path);
      Shader shader = _bundle?.LoadAsset<Shader>("Assets/KeyViewerRain.shader");
      if (shader != null && shader.isSupported)
        return shader;
      warn("Key viewer is using CPU rendering. Rain shader unavailable at " + path);
    }
    catch (Exception error)
    {
      warn("Key viewer is using CPU rendering. Could not load the rain shader. " + error.Message);
    }

    Dispose();
    return null;
  }

  public void Dispose()
  {
    _bundle?.Unload(true);
    _bundle = null;
  }
}
