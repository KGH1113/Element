using System;
using System.IO;
using System.Xml;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.Storage.KeyViewer;

/// <summary>Read the optional camelCase fields shared by both exporters. Null means "use the default".</summary>
internal static class NotePresetFields
{
  public static bool Present(this JToken value) => value != null && value.Type != JTokenType.Null;

  public static JObject ObjectOrNull(this JToken value) =>
    !value.Present() ? null : value as JObject ?? throw new InvalidDataException();

  public static JArray ArrayOrNull(this JToken value) =>
    !value.Present() ? null : value as JArray ?? throw new InvalidDataException();

  public static string Text(this JToken value, int max = 256)
  {
    if (!value.Present())
      return "";
    if (value.Type != JTokenType.String)
      throw new InvalidDataException();
    string text = (string)value;
    if (text.Length > max)
      throw new InvalidDataException();
    // Imported names and labels must also survive Element's XML save.
    return XmlConvert.VerifyXmlChars(text);
  }

  public static bool Flag(this JToken value, bool fallback = false) =>
    !value.Present() ? fallback
    : value.Type == JTokenType.Boolean ? (bool)value
    : throw new InvalidDataException();

  public static float Number(this JToken value, float fallback, float min, float max)
  {
    if (!value.Present())
      return fallback;
    if (value.Type != JTokenType.Integer && value.Type != JTokenType.Float)
      throw new InvalidDataException();
    double number = (double)value;
    if (double.IsInfinity(number) || double.IsNaN(number))
      throw new InvalidDataException();
    return (float)Math.Clamp(number, min, max);
  }

  public static int Whole(this JToken value, int fallback, int min, int max) =>
    (int)Math.Round(value.Number(fallback, min, max));
}
