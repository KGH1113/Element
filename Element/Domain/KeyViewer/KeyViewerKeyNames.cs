using System.Collections.Generic;
using System.Text;
using Element.Configuration.KeyViewer;

namespace Element.Domain.KeyViewer;

/// <summary>
/// How a key viewer labels a key it has no text for: short
/// names for its key names (KeyMaps.ts), such as "LCtrl" for "LEFT CTRL".
/// Keys pressed together ("+") or that each count ("|") show each name.
/// </summary>
internal static class KeyViewerKeyNames
{
  public static string Stat(KeyViewerStatKind kind) =>
    kind switch
    {
      KeyViewerStatKind.KpsAverage => "AVG",
      KeyViewerStatKind.KpsMax => "MAX",
      KeyViewerStatKind.Total => "Total",
      _ => "KPS",
    };

  private static readonly Dictionary<string, string> Short = new()
  {
    ["LEFT SHIFT"] = "LShift",
    ["RIGHT SHIFT"] = "RShift",
    ["LEFT CTRL"] = "LCtrl",
    ["25"] = "RCtrl",
    ["LEFT ALT"] = "LAlt",
    ["21"] = "RAlt",
    ["SPACE"] = "Space",
    ["RETURN"] = "Enter",
    ["TAB"] = "Tab",
    ["BACKSPACE"] = "Back",
    ["CAPS LOCK"] = "Caps",
    ["91"] = "LWin",
    ["92"] = "RWin",
    ["FN"] = "Fn",
    ["UP ARROW"] = "↑",
    ["DOWN ARROW"] = "↓",
    ["LEFT ARROW"] = "←",
    ["RIGHT ARROW"] = "→",
    ["MINUS"] = "-",
    ["EQUALS"] = "=",
    ["SQUARE BRACKET OPEN"] = "[",
    ["SQUARE BRACKET CLOSE"] = "]",
    ["SEMICOLON"] = ";",
    ["SECTION"] = "`",
    ["BACKSLASH"] = "\\",
    ["COMMA"] = ",",
    ["DOT"] = ".",
    ["FORWARD SLASH"] = "/",
    ["NUMPAD 0"] = "Num0",
    ["NUMPAD 1"] = "Num1",
    ["NUMPAD 2"] = "Num2",
    ["NUMPAD 3"] = "Num3",
    ["NUMPAD 4"] = "Num4",
    ["NUMPAD 5"] = "Num5",
    ["NUMPAD 6"] = "Num6",
    ["NUMPAD 7"] = "Num7",
    ["NUMPAD 8"] = "Num8",
    ["NUMPAD 9"] = "Num9",
    ["NUMPAD MULTIPLY"] = "Num*",
    ["NUMPAD PLUS"] = "Num+",
    ["NUMPAD MINUS"] = "Num-",
    ["NUMPAD DELETE"] = "Num.",
    ["NUMPAD DIVIDE"] = "Num/",
    ["NUMPAD RETURN"] = "NEnt",
    ["ESCAPE"] = "Esc",
    ["PRINT SCREEN"] = "PrtSc",
    ["SCROLL LOCK"] = "ScrLk",
    ["19"] = "Pause",
    ["INS"] = "Ins",
    ["HOME"] = "Home",
    ["PAGE UP"] = "PgUp",
    ["DELETE"] = "Del",
    ["END"] = "End",
    ["PAGE DOWN"] = "PgDn",
    ["CONTEXT MENU"] = "Menu",
    ["MOUSE1"] = "Mouse Left",
    ["MOUSE2"] = "Mouse Right",
    ["MOUSE3"] = "Mouse Middle",
    ["MOUSE4"] = "Mouse 4",
    ["MOUSE5"] = "Mouse 5",
    ["GP_A"] = "Pad A",
    ["GP_B"] = "Pad B",
    ["GP_X"] = "Pad X",
    ["GP_Y"] = "Pad Y",
    ["GP_LB"] = "Pad LB",
    ["GP_RB"] = "Pad RB",
    ["GP_LT"] = "Pad LT",
    ["GP_RT"] = "Pad RT",
    ["GP_BACK"] = "Pad Back",
    ["GP_START"] = "Pad Start",
    ["GP_LS"] = "Pad LS",
    ["GP_RS"] = "Pad RS",
    ["GP_UP"] = "Pad Up",
    ["GP_DOWN"] = "Pad Down",
    ["GP_LEFT"] = "Pad Left",
    ["GP_RIGHT"] = "Pad Right",
  };

  /// <summary>The label for <paramref name="binding"/>; an unshortened name shows as it is.</summary>
  public static string Display(string binding)
  {
    if (string.IsNullOrEmpty(binding))
      return string.Empty;
    if (binding.IndexOf('+') <= 0 && binding.IndexOf('|') <= 0)
      return One(binding);
    StringBuilder label = new();
    int start = 0;
    for (int i = 0; i <= binding.Length; i++)
    {
      if (i < binding.Length && binding[i] != '+' && binding[i] != '|')
        continue;
      // A lone "+" or "|" is a key of its own, not a joint.
      if (i == start && i < binding.Length)
        continue;
      label.Append(One(binding.Substring(start, i - start)));
      if (i < binding.Length)
        label.Append(binding[i]);
      start = i + 1;
    }
    return label.ToString();
  }

  private static string One(string key) => Short.TryGetValue(key, out string name) ? name : key;
}
