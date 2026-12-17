using System;
using Element.Configuration.Overlay;
using Element.Presentation.Ui.ColorPicker;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// Element's color picker as a tool of the column, for a mod's plain
/// <see cref="Color"/>: the color square, hue and opacity, and HEX, in the
/// property column where the text editor's picker shows the color's own controls. It writes the color as the player picks,
/// and the screen takes it like any control's edit.
/// </summary>
internal sealed class ModColorToolView : NativeView
{
  private readonly string _title;
  private readonly Binding<Color> _color;
  private readonly bool _opacity;
  private readonly OverlayColorSettings _source;
  private readonly Action<Color, bool> _changeSource;
  private UiColorPicker _picker;

  public ModColorToolView(string title, Binding<Color> color, bool opacity)
  {
    _title = title;
    _color = color;
    _opacity = opacity;
  }

  /// <summary>A solid color with a choice of Highlight or Custom and its own opacity.</summary>
  public ModColorToolView(string title, OverlayColorSettings source, Action<Color, bool> changeSource)
  {
    _title = title;
    _source = source;
    _changeSource = changeSource;
  }

  /// <summary>The picker widget, for checks.</summary>
  internal UiColorPicker Picker => _picker;

  protected override void Build(RectTransform rect)
  {
    _picker = new UiColorPicker(rect, UguiTheme.Font, () => UguiTheme.MotionSeconds <= 0);
    // The color square's width: it ends with the column, as the text editor's does.
    _picker.LayOutAsColumn(ColorPickerLayout.Column);
    if (_source == null)
      _picker.Show(_title, _color.Value, _opacity, Changed);
    else
      _picker.ShowSource(_title, _source, SourceChanged, gradient: false);
    // Its size is known only now: whatever holds it (a popover's panel) lays out again.
    SizeChanged();
  }

  private void SourceChanged(OverlayColorSettings source)
  {
    _changeSource(_picker.Model.Value, source.Highlight);
    Runtime.Probe();
    NotifyEdited();
  }

  private void Changed(Color color)
  {
    _color.Value = _opacity ? color : new Color(color.r, color.g, color.b, 1);
    Runtime.Probe();
    NotifyEdited();
  }

  protected override Size PreferredSize(Proposal proposal) =>
    _picker == null ? Size.Zero : new Size(_picker.CurrentWidth, _picker.Height);

  protected override void Resized(float width, float height)
  {
    if (_picker != null)
      _picker.Root.anchoredPosition = Vector2.zero;
  }

  protected override void Teardown()
  {
    if (_picker == null)
      return;
    _picker.Hide();
    _picker.Dispose();
    _picker = null;
  }
}
