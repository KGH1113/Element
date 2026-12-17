using System;
using System.IO;
using System.Linq;
using Element.Application.KeyViewer;
using Element.Infrastructure.Storage.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Storage.KeyViewer;

internal static class NotePresetValidationTests
{
  private static KeyViewerPreset Parse(string text)
  {
    using var reader = new StringReader(text);
    return NotePresetReader.Parse(reader);
  }

  [Suite("invalid presets never offer a partial import or leak an internal exception")]
  public static void Invalid()
  {
    foreach (
      var text in new[]
      {
        "",
        "{",
        "{}{}",
        "{\"keys\":{},\"keys\":{}}",
        "{\"n\":NaN}",
        new string('[', 50) + new string(']', 50),
      }
    )
      Equal(KeyViewerPresetProblem.InvalidJson, Parse(text).Problem);
    foreach (
      var text in new[]
      {
        "null",
        "[]",
        "{}",
        "{\"noteSettings\":{}}",
        "{\"keys\":{\"a\":[\"A\"]}}",
        "{\"keyPositions\":{}}",
        "{\"keyPositions\":{\"x\":[]}}",
      }
    )
      Equal(KeyViewerPresetProblem.NotPreset, Parse(text).Problem);

    foreach (
      var text in new[]
      {
        """{"keys":{"x":["A"]},"keyPositions":{"x":[{"dx":1}],"y":[null]}}""",
        """{"keyPositions":{"x":[{"dx":0,"displayText":"\u0001"}]}}""",
        """{"keyPositions":{"x":[{"dx":"not a number"}]}}""",
        """{"keyPositions":{"x":[{"dx":1,"shadow":false}]}}""",
        """{"keyPositions":{"x":[{"dx":1,"counter":{"animation":[]}}]}}""",
        """{"keys":{"x":[{"match":"any","keys":"hi"}]},"keyPositions":{"x":[]}}""",
        """{"keys":{"x":[{"match":"all","keys":["X+Z","A"]}]},"keyPositions":{"x":[]}}""",
        """{"graphPositions":{"x":[{"dx":0,"statType":"not-a-stat"}]}}""",
        """{"spritePositions":{"x":[{}]}}""",
      }
    )
    {
      var result = Parse(text);
      Equal(KeyViewerPresetProblem.InvalidLayout, result.Problem);
      Equal(0, result.Tabs.Count);
      Equal(0, result.Pictures.Count);
    }
    Equal(
      KeyViewerPresetProblem.Read,
      NotePresetReader.Read(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).Problem
    );
  }

  [Suite("bound file, tab, element and nesting costs and reject malformed UTF-8")]
  public static void Size()
  {
    var path = Path.GetTempFileName();
    try
    {
      File.WriteAllBytes(path, new byte[] { 123, 34, 0xc3, 40, 34, 125 });
      Equal(KeyViewerPresetProblem.InvalidJson, NotePresetReader.Read(path).Problem);
      using (var file = File.Create(path))
        file.SetLength(NotePresetReader.MaxMiB * 1024L * 1024 + 1);
      Equal(KeyViewerPresetProblem.TooLarge, NotePresetReader.Read(path).Problem);
    }
    finally
    {
      File.Delete(path);
    }

    string Positions(int tabs, int elements)
    {
      string items = "[" + string.Join(",", Enumerable.Repeat("{\"dx\":0}", elements)) + "]";
      string map = string.Join(",", Enumerable.Range(0, tabs).Select(i => "\"" + i + "\":" + items));
      return "{\"keyPositions\":{" + map + "}}";
    }
    Equal(KeyViewerPresetProblem.TooLarge, Parse(Positions(1, NotePresetReader.MaxPerTab + 1)).Problem);
    Equal(KeyViewerPresetProblem.TooLarge, Parse(Positions(NotePresetReader.MaxTabs + 1, 1)).Problem);
    Equal(
      KeyViewerPresetProblem.TooLarge,
      Parse(
        Positions(1 + NotePresetReader.MaxElements / NotePresetReader.MaxPerTab, NotePresetReader.MaxPerTab)
      ).Problem
    );
  }

  [Suite("missing positions and unbound boxes remain editable, external resources are not loaded")]
  public static void Repair()
  {
    var result = Parse(
      """
      {
        "keys":{"a":["ONE-UNKNOWN","C"]},
        "keyPositions":{"a":[{"dx":0,"activeImage":"https://example.invalid/image.jpg","fontFamily":"TestFont-Bold",
          "backgroundColor":"bad","shadow":null}],"b":[{"dy":55,"inactiveImage":"file:///outside.png"}]},
        "useCustomJS":true,"customJS":{"code":"ignored"},"$type":"System.String"
      }
      """
    );
    Equal(KeyViewerPresetProblem.None, result.Problem);
    Equal(
      KeyViewerPresetWarning.Binding
        | KeyViewerPresetWarning.Adjusted
        | KeyViewerPresetWarning.Effects
        | KeyViewerPresetWarning.Images
        | KeyViewerPresetWarning.Fonts,
      result.Warnings
    );
    Equal(0, result.Pictures.Count);
    var keys = result.Tabs[0].Keys;
    Equal(2, keys.Count);
    Equal("ONE-UNKNOWN", keys[0].Binding);
    Equal("", keys[0].Style.ActiveImage);
    Equal(66f, keys[1].X);
    Equal("", result.Tabs[1].Keys[0].Binding);
    Equal(55f, result.Tabs[1].Keys[0].Y);
  }
}
