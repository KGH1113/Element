using System;
using System.Collections.Generic;
using System.IO;
using Element.Application.KeyViewer;
using Element.Infrastructure.Game.Input;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.Storage.KeyViewer;

internal static class NotePresetBindings
{
  // Modern files store chords as {keys, match}. Older exporters wrote single names.
  public static string Read(JToken slot, KeyViewerPreset preset)
  {
    if (!slot.Present())
      return "";
    if (slot is JObject multi)
    {
      string mode = multi["match"].Text();
      if (mode != "all" && mode != "any" || multi["keys"] is not JArray keys || keys.Count > 8)
        throw new InvalidDataException();
      var members = new List<string>();
      foreach (var token in keys)
      {
        string key = Single(token.Text(64), preset);
        if (key.Contains("+") || key.Contains("|"))
          throw new InvalidDataException();
        if (key.Length > 0 && !members.Contains(key))
          members.Add(key);
      }
      return string.Join(mode == "all" ? "+" : "|", members);
    }
    string raw = slot.Type == JTokenType.Integer ? slot.ToString() : slot.Text();
    if (raw.Length < 2 || (!raw.Contains("+") && !raw.Contains("|")))
      return Single(raw, preset);
    char separator = raw.Contains("|") ? '|' : '+';
    string[] parts = raw.Split(separator);
    for (int i = 0; i < parts.Length; i++)
      parts[i] = Single(parts[i], preset);
    return string.Join(separator.ToString(), parts);
  }

  private static string Single(string name, KeyViewerPreset preset)
  {
    name = name.Trim();
    if (name.Length == 0)
      return "";
    string canonical = KeyNames.CanonicalBinding(name);
    if (canonical != null)
      return canonical;
    // Keep the source label for rebinding; never invent a nearby physical key.
    preset.Warnings |= KeyViewerPresetWarning.Binding;
    return name;
  }
}
