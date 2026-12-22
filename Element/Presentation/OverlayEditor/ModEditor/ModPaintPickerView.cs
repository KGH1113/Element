using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.Ui.ColorPicker;
using ElementKit;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// Element's full color picker as a view, for a mod's <see cref="Paint"/>:
/// the player's highlight color, a color of their own with opacity, or a
/// gradient, laid out as the overlay editors' column. It writes the paint
/// as the player picks, and the screen takes it like any control's edit.
/// Inspectors stack the same controls in one column. A free-standing popover
/// can use a second column to keep the controls short.
/// </summary>
internal sealed class ModPaintPickerView : NativeView
{
  public static float PopoverWidth(bool gradient) =>
    gradient ? ColorPickerColumnsView.TwoColumnWidth : ColorPickerLayout.Column;

  private readonly bool _stacked;
  private readonly bool _gradient;
  private float Width => _stacked ? ModEditorColumn.Width : PopoverWidth(_gradient);

  private readonly string _title;
  private readonly Binding<Paint> _paint;
  private UiColorPicker _picker;

  public ModPaintPickerView(string title, Binding<Paint> paint, bool gradient, bool stacked = false)
  {
    _title = title;
    _stacked = stacked;
    _gradient = gradient;
    _paint = paint;
  }

  /// <summary>The picker widget, for checks.</summary>
  internal UiColorPicker Picker => _picker;

  protected override void Build(RectTransform rect)
  {
    // It sits on the editor's dimmed view, as the text editor's does.
    _picker = new UiColorPicker(rect, UguiTheme.Font, () => UguiTheme.MotionSeconds <= 0);
    _picker.LayOutAsColumn(ModEditorColumn.Width, stackControls: _stacked, gradient: _gradient);
    var color = ModPaints.ToSettings(_paint.Value);
    if (!_gradient)
      color.Gradient = null;
    _picker.ShowSource(_title, color, Changed, gradient: _gradient);
    Align();
  }

  // It ends with the column, whichever of its widths it shows.
  private void Align() => _picker.Root.anchoredPosition = new Vector2(Width - _picker.CurrentWidth, 0);

  private void Changed(OverlayColorSettings color)
  {
    _paint.Value = ModPaints.FromSettings(color);
    Runtime.Probe();
    NotifyEdited();
    // A gradient adds its bar: the picker may be another size now.
    SizeChanged();
    Align();
  }

  protected override Size PreferredSize(Proposal proposal) =>
    _picker == null ? Size.Zero : new Size(Width, _picker.Height);

  protected override void Resized(float width, float height)
  {
    if (_picker != null)
      Align();
  }

  protected override void Teardown()
  {
    if (_picker == null)
      return;
    // Hiding ends typing in its fields.
    _picker.Hide();
    _picker.Dispose();
    _picker = null;
  }
}
