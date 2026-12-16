using System;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>
/// A picker's tool opened from a mod's toolbar (a color, a font list, the
/// nine points, a shortcut), on a popover over the bar, named at its top.
/// Its edits go to the toolbar, each one a layout undo step.
/// </summary>
internal sealed class ModToolPopover : IPopover
{
  private ScreenPanel _panel;

  public RectTransform Root => _panel?.Root;

  public bool Visible => _panel != null;

  public RectTransform Anchor => null;

  /// <summary>The tool open now, by its name; null while closed.</summary>
  public string Title { get; private set; }

  public Vector2 Size => _panel != null ? _panel.Size : Vector2.zero;

  /// <summary>Opens <paramref name="tool"/> on <paramref name="parent"/>; <paramref name="edited"/> and <paramref name="editing"/> hear its controls.</summary>
  public void Open(
    Transform parent,
    IBackend backend,
    string title,
    Func<ModCommandsViewModel, View> tool,
    float width,
    ToolHeight height,
    Action edited,
    Action<bool> editing
  )
  {
    Hide();
    Title = title;
    _panel = new ScreenPanel("Toolbar tool", parent, UiPalette.Popover, keyboard: true);
    View content = VStack(
        spacing: 8,
        UI.Text(title).Font(Font.Caption.Bolded()).Foreground(Colors.Muted).LineLimit(1),
        ModParts.PopoverTool(tool, width, height)
      )
      .Padding(new Insets(10, 12, 12, 12));
    // A tool sizes itself once built (the color square, the font list): the panel follows it.
    _panel.Mount(backend, content, null, float.NaN, followsContent: true);
    if (_panel.Host?.Root == null)
      return;
    _panel.Host.Root.Edited += edited;
    _panel.Host.Root.Editing += editing;
    _panel.Host.Root.ContentSizeChanged += _ => Resized?.Invoke();
  }

  /// <summary>The tool took another size (it sized itself once built): its owner places it again.</summary>
  public Action Resized { get; set; }

  /// <summary>Once a frame: controls shown for the first time get the panel's rules.</summary>
  public void Sync() => _panel?.Sync();

  public bool Contains(Vector2 screen) => Visible && PopoverPlacement.Contains(Root, screen);

  public void Hide()
  {
    if (_panel == null)
      return;
    _panel.Dispose();
    _panel = null;
    Title = null;
  }
}
