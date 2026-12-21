using System;
using ElementUI;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// Where a picker in a mod's toolbar opens its tool: a popover over the bar,
/// which the layout editor owns. The toolbar hands it down to its views
/// (<see cref="Key"/>); a picker there draws itself as a small button.
/// </summary>
internal interface IModToolOpener
{
  /// <summary>Opens <paramref name="tool"/> named <paramref name="title"/> over the bar, or closes it when it is the one open.</summary>
  void Open(string title, Func<ModCommandsViewModel, View> tool, float width, ToolHeight height);
}
