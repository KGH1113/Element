using System;
using System.Collections.Generic;
using Element.Application.KeyViewer;
using Element.Domain.Overlay.Images;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.Storage.KeyViewer;

/// <summary>Resolve only embedded pictures. Names are ours, even when an image id looks like a file name.</summary>
internal sealed class NotePresetImages
{
  private const string Prefix = "dmnote-local-image://";
  private readonly KeyViewerPreset _preset;
  private readonly Dictionary<string, string> _data = new(StringComparer.Ordinal);
  private readonly Dictionary<string, string> _names = new(StringComparer.Ordinal);

  public NotePresetImages(JObject root, KeyViewerPreset preset)
  {
    _preset = preset;
    if (root["embeddedLocalImages"] is not JArray images)
      return;
    foreach (var token in images)
    {
      if (token is not JObject item || item["dataBase64"]?.Type != JTokenType.String)
        continue;
      string id = item["imageId"].Text();
      if (id.Length > 0)
        _data[Prefix + id] = (string)item["dataBase64"];
    }
  }

  public string Resolve(JToken token)
  {
    if (!token.Present())
      return "";
    if (token.Type != JTokenType.String)
      return Missing();
    string key = (string)token;
    if (string.IsNullOrWhiteSpace(key))
      return "";
    if (_names.TryGetValue(key, out var name))
      return name;
    return _names[key] = Decode(key);
  }

  private string Decode(string key)
  {
    if (!_data.TryGetValue(key, out string encoded))
    {
      int comma = key.IndexOf(',');
      if (
        comma < 0
        || comma > 64
        || !key.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)
        || !key.Substring(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase)
      )
        return Missing();
      encoded = key.Substring(comma + 1);
    }
    if (encoded.Length > (OverlayImageFiles.MostBytes + 2) / 3 * 4)
      return Missing();
    byte[] bytes;
    try
    {
      bytes = Convert.FromBase64String(encoded);
    }
    catch (FormatException)
    {
      return Missing();
    }
    if (
      bytes.Length > OverlayImageFiles.MostBytes
      || !OverlayImageFiles.TryReadSize(bytes, bytes.Length, out int width, out int height)
      || !OverlayImageFiles.Fits(width, height)
    )
      return Missing();
    string name = "KeyViewer " + (_preset.Pictures.Count + 1) + (bytes[0] == 0x89 ? ".png" : ".jpg");
    _preset.Pictures.Add(name, bytes);
    return name;
  }

  private string Missing()
  {
    _preset.Warnings |= KeyViewerPresetWarning.Images;
    return "";
  }
}
