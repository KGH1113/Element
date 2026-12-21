using System;

namespace Element.Application.KeyViewer;

// A readable layout may contain features the in-game viewer cannot reproduce.
[Flags]
internal enum KeyViewerPresetWarning
{
  None = 0,
  Images = 1,
  Fonts = 2,
  Effects = 4,
  Axis = 8,
  Adjusted = 16,
  Binding = 32,
}
