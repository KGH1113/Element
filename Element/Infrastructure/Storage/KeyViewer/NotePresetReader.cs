using System;
using System.IO;
using System.Text;
using System.Xml;
using Element.Application.KeyViewer;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.Storage.KeyViewer;

/// <summary>Reads data only. No type resolution, script, URL, local asset path or stored app setting is executed.</summary>
internal static class NotePresetReader
{
  public const int MaxMiB = 64;
  public const int MaxTabs = 128;
  public const int MaxElements = 4096;
  public const int MaxPerTab = 512;

  public static KeyViewerPreset Read(string path)
  {
    try
    {
      using var file = File.OpenRead(path);
      if (file.Length > MaxMiB * 1024L * 1024)
        return new() { Problem = KeyViewerPresetProblem.TooLarge };
      using var input = new StreamReader(file, new UTF8Encoding(false, true));
      return Parse(input);
    }
    catch (Exception ex)
      when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
    {
      return new() { Problem = KeyViewerPresetProblem.Read };
    }
  }

  internal static KeyViewerPreset Parse(TextReader input)
  {
    try
    {
      using var reader = new LimitedReader(input);
      JToken data = JToken.ReadFrom(
        reader,
        new JsonLoadSettings
        {
          DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error,
          LineInfoHandling = LineInfoHandling.Ignore,
        }
      );
      if (reader.Read())
        return new() { Problem = KeyViewerPresetProblem.InvalidJson };
      if (data is not JObject root)
        return new() { Problem = KeyViewerPresetProblem.NotPreset };
      return NotePresetLayouts.Convert(root);
    }
    catch (Exception ex) when (ex is JsonException or DecoderFallbackException)
    {
      return new() { Problem = KeyViewerPresetProblem.InvalidJson };
    }
    catch (Exception ex) when (ex is InvalidDataException or XmlException or OverflowException or FormatException)
    {
      return new() { Problem = KeyViewerPresetProblem.InvalidLayout };
    }
    catch (TooLarge)
    {
      return new() { Problem = KeyViewerPresetProblem.TooLarge };
    }
  }

  internal sealed class TooLarge : Exception { }

  // A large file may legitimately hold base64 data. Bound the number of JSON nodes separately.
  private sealed class LimitedReader : JsonTextReader
  {
    private int _remaining = 600000;

    public LimitedReader(TextReader input)
      : base(input)
    {
      DateParseHandling = DateParseHandling.None;
      MaxDepth = 48;
    }

    public override bool Read()
    {
      if (--_remaining < 0)
        throw new TooLarge();
      if (!base.Read())
        return false;
      if (
        TokenType is JsonToken.StartConstructor or JsonToken.Undefined
        || Value is double number && (double.IsInfinity(number) || double.IsNaN(number))
      )
        throw new JsonReaderException("Invalid preset value.");
      return true;
    }
  }
}
