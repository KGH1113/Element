using System;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using ElementKit;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Font = ElementUI.Font;
using Row = Element.Presentation.OverlayEditor.Parts.Inspector.InspectorRowStyle;
using Strings = Element.Presentation.Localization.Strings;
using T = Element.Presentation.Localization.Strings.ModEditor;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// Element's own pickers on a mod's editing screen, as rows of the property
/// column bound to a value: a color or paint (its swatch and HEX), a font,
/// one of nine points and a shortcut, each opening its tool in the column
/// as the text editor's rows do. A mod's screen binds them to its settings
/// through <see cref="ElementKit.EditorParts"/>.
/// </summary>
internal static class ModParts
{
  private const int FontNameLength = 18;

  private static readonly UiColor Missing = UiPalette.Error;

  /// <summary>A swatch with its HEX (and opacity) that opens Element's color picker.</summary>
  public static View ColorPicker(string label, Binding<Color> color, bool opacity, ModPickerContext context)
  {
    string title = Title(label, Strings.Common.Paint.Color);
    return Opener(
      context,
      "Color " + label,
      _ => new SwatchDot(() => Opaque(color.Value), () => NoGradient()),
      title,
      environment => Row.Value(() => ColorCaption(color.Value, opacity), () => Ink(environment.IsEnabled)),
      // The color's own controls end with the column, as the text editor's do.
      _ =>
        new ModColorToolView(title, color, opacity).Frame(
          maxWidth: float.PositiveInfinity,
          alignment: Alignment.TopTrailing
        )
    );
  }

  /// <summary>A swatch that opens the full picker: the highlight color, a color of one's own, or a gradient.</summary>
  public static View PaintPicker(string label, Binding<Paint> paint, ModPickerContext context, bool gradient)
  {
    string title = Title(label, Strings.Common.Paint.Color);
    return Opener(
      context,
      "Paint " + label,
      _ => new SwatchDot(() => SwatchOf(paint.Value), () => NoGradient()),
      title,
      environment => Row.Value(() => PaintCaption(paint.Value, gradient), () => Ink(environment.IsEnabled)),
      _ => new ModPaintPickerView(title, paint, gradient),
      ModPaintPickerView.PopoverWidth(gradient),
      columnTool: _ => new ModPaintPickerView(title, paint, gradient, stacked: true)
    );
  }

  /// <summary>The font's name (or that it is missing on this computer) that opens Element's font list.</summary>
  public static View FontPicker(string label, Binding<string> font, ModPickerContext context)
  {
    OverlayFonts fonts = context.Fonts;
    string title = Title(label, Strings.Common.Font);
    return Opener(
      context,
      "Font " + label,
      environment => Row.Icon(UiIconKind.Font, () => Ink(environment.IsEnabled)),
      title,
      environment =>
        Row.Value(() => FontName(font.Value, fonts), () => FontInk(font.Value, fonts, environment.IsEnabled)),
      _ => new FontList(
        new FontListRequest
        {
          Fonts = fonts,
          // The column's back row names the list.
          Title = "",
          Current = OverlayFontKey.Normalize(font.Value),
          DefaultName = Strings.Common.DefaultFont,
          DefaultDetail = T.Picker.FontDefaultDetail,
          ReduceMotion = context.ReduceMotion,
          Bare = true,
          Picked = key => PickFont(font, key, context),
          Ticks = context.FontTicks,
        }
      ),
      UiFontPopover.PreferredWidth,
      ToolHeight.Fill
    );
  }

  /// <summary>The nine points of a box; the row names the one picked and opens them.</summary>
  public static View AnchorPicker(string label, Binding<Anchor> anchor, ModPickerContext context) =>
    AnchorPicker(label, anchor, context, () => AnchorModel(anchor, context));

  /// <summary>Like <see cref="AnchorPicker(string, Binding{Anchor}, ModPickerContext)"/>, with the points' model made by <paramref name="points"/> when they open.</summary>
  public static View AnchorPicker(
    string label,
    Binding<Anchor> anchor,
    ModPickerContext context,
    Func<GrowPickerViewModel> points
  )
  {
    string title = Title(label, Strings.Common.Measure.Position);
    return Opener(
      context,
      "Anchor " + label,
      environment => Row.Icon(UiIconKind.GrowFrom, () => Ink(environment.IsEnabled)),
      title,
      environment => Row.Value(() => AnchorName(anchor.Value), () => Ink(environment.IsEnabled)),
      commands => AnchorTool(points(), anchor)
    );
  }

  /// <summary>What the nine points show and do for <paramref name="anchor"/>.</summary>
  public static GrowPickerViewModel AnchorModel(Binding<Anchor> anchor, ModPickerContext context)
  {
    GrowPickerViewModel picker = null;
    void Show() => picker.Show((OverlayGrowth)(int)anchor.Value, (Anchor9)(int)anchor.Value);
    // Only the nine points: an element's own Auto and caption don't apply here.
    picker = new GrowPickerViewModel(growth =>
    {
      if (!Enum.IsDefined(typeof(Anchor), (int)growth) || (Anchor)(int)growth == anchor.Value)
        return;
      anchor.Value = (Anchor)(int)growth;
      Show();
    });
    Show();
    context.OnRestored(Show);
    return picker;
  }

  /// <summary>A shortcut's keys; the row opens the recorder: a click records the next key with at most one modifier, × clears it.</summary>
  public static View ShortcutField(string label, Binding<ElementKit.Shortcut> shortcut, ModPickerContext context) =>
    ShortcutField(label, ShortcutModel(shortcut, context), context);

  public static View ShortcutField(string label, ShortcutFieldViewModel model, ModPickerContext context)
  {
    string title = Title(label, Strings.Common.Shortcut);
    return Opener(
      context,
      "Shortcut " + label,
      null,
      title,
      on =>
        Row.Value(
          () =>
            ShortcutCaption(
              model.HasShortcut.Value,
              model.HasModifier.Value,
              model.ModifierText.Value,
              model.KeyText.Value
            ),
          () => Ink(on.IsEnabled)
        ),
      _ =>
        new ShortcutField(model, UiIconKind.Close, Strings.Common.Clear, "Shortcut field " + label).Padding(
          new Insets(2, 0, 0, 0)
        )
    );
  }

  /// <summary>What a shortcut field shows and records for <paramref name="shortcut"/>; made once per part.</summary>
  public static ShortcutFieldViewModel ShortcutModel(Binding<ElementKit.Shortcut> shortcut, ModPickerContext context)
  {
    ShortcutFieldViewModel model = new(
      () => shortcut.Value.Key,
      () => shortcut.Value.Modifier,
      (key, modifier) =>
      {
        ElementKit.Shortcut next = new(key, modifier);
        if (next.Key != shortcut.Value.Key || next.Modifier != shortcut.Value.Modifier)
        {
          shortcut.Value = next;
          context.Edited();
        }
        return null;
      },
      () => shortcut.Value = default,
      T.Picker.ShortcutExample,
      Strings.Common.None,
      actNeedsShortcut: true
    );
    context.Track(model);
    return model;
  }

  /// <summary>
  /// A row that opens a tool: <paramref name="lead"/>, the name,
  /// <paramref name="value"/> and a chevron, read muted while the screen
  /// turns the row off (each gets whether it is on). In a property column the
  /// tool opens in it, as the text editor's rows do; anywhere else on a mod's
  /// screen it opens in a popover beside the row. <paramref name="tool"/>
  /// makes the tool each time it opens. A <paramref name="columnTool"/> can use
  /// the column's normal width and scroll instead of asking for a wide popover.
  /// </summary>
  public static View Opener(
    ModPickerContext context,
    string name,
    Func<EnvironmentValues, View> lead,
    string title,
    Func<EnvironmentValues, View> value,
    Func<ModCommandsViewModel, View> tool,
    float width = float.NaN,
    ToolHeight height = ToolHeight.Own,
    Func<ModCommandsViewModel, View> columnTool = null
  )
  {
    return EnvironmentReader(environment =>
    {
      View row = Row.Of(
        lead?.Invoke(environment),
        Row.Name(title, () => Ink(environment.IsEnabled)),
        false,
        value(environment),
        Row.Chevron()
      );
      IModToolOpener toolbar = environment.Get(ModToolOpener.Key);
      if (toolbar != null)
        return Compact(
          name,
          title,
          lead?.Invoke(environment),
          value(environment),
          () => toolbar.Open(title, tool, width, height)
        );
      ModEditorColumn column = environment.Get(ModEditorColumn.Key) ?? context.Column;
      if (column != null)
      {
        void OpenColumn()
        {
          if (columnTool != null)
            column.Open(title, columnTool, height: ToolHeight.Scroll);
          else
            column.Open(title, tool, width, height);
        }
        return Button(row, OpenColumn, ButtonStyle.Plain)
          .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
          .Named(name);
      }
      State<bool> open = new(false);
      return Button(row, () => open.Value = !open.Value, ButtonStyle.Plain)
        .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
        .Named(name)
        .Popover(Bind(() => open.Value), () => PopoverTool(tool, width, height));
    });
  }

  // In a toolbar: what leads the row and its value on a button as tall as the bar's, its name on the status line.
  private static View Compact(string name, string title, View lead, View value, Action open) =>
    Button(HStack(spacing: 8, lead, value).Padding(new Insets(0, 12, 0, 12)).Frame(minWidth: 44), open)
      .Named(name)
      .Hint(title)
      .Frame(height: 40);

  /// <summary>Most a tool in a popover is tall: the font list scrolls within it.</summary>
  private const float PopoverHeight = 420;

  /// <summary>A tool as a popover holds it: the column's width (a wide tool its own), the font list a set height.</summary>
  internal static View PopoverTool(Func<ModCommandsViewModel, View> tool, float width, ToolHeight height)
  {
    ModCommandsViewModel commands = new();
    View content = tool(commands)
      .Frame(width: float.IsNaN(width) ? ModEditorColumn.Width : width, alignment: Alignment.TopLeading);
    content = height switch
    {
      ToolHeight.Fill => content.Frame(height: PopoverHeight, alignment: Alignment.TopLeading),
      ToolHeight.Scroll => ScrollView(content).Frame(maxHeight: PopoverHeight, alignment: Alignment.Top),
      _ => content,
    };
    return content.OnDisappear(commands.Dispose);
  }

  // The nine points on the popover's panel, the picked one named beside them.
  private static View AnchorTool(GrowPickerViewModel points, Binding<Anchor> anchor) =>
    HStack(
        spacing: 14,
        new GrowPointsView(points),
        UI.Text(() => AnchorName(anchor.Value))
          .Font(Font.Caption.Sized(13))
          .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      )
      .Padding(new Insets(12, 14, 14, 14))
      .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
      .Background(UiPalette.Popover, 8);

  private static string Title(string label, string fallback) => string.IsNullOrEmpty(label) ? fallback : label;

  private static void PickFont(Binding<string> font, string key, ModPickerContext context)
  {
    string next = OverlayFontKey.Normalize(key);
    if (OverlayFontKey.Same(next, OverlayFontKey.Normalize(font.Value)))
      return;
    font.Value = next;
    Runtime.Probe();
    context.Edited();
  }

  [ElementUI.Pure]
  private static Color Opaque(Color color) => new(color.r, color.g, color.b, 1);

  [ElementUI.Pure]
  private static string ColorCaption(Color color, bool opacity) =>
    "#" + ColorUtility.ToHtmlStringRGB(color) + Percent(opacity ? color.a : 1);

  [ElementUI.Pure]
  private static Color SwatchOf(Paint paint)
  {
    Color color = (paint ?? Paint.Solid(Color.white)).ToColor(UiTheme.Accent);
    color.a = 1;
    return color;
  }

  [ElementUI.Pure]
  private static OverlayResolvedGradient NoGradient() => null;

  [ElementUI.Pure]
  private static string PaintCaption(Paint paint, bool gradient)
  {
    paint ??= Paint.Solid(Color.white);
    if (gradient && paint.IsGradient)
      return Strings.Common.Paint.Gradient;
    return paint.Highlight
      ? Strings.Common.Paint.Highlight + Percent(paint.Color.a)
      : "#" + ColorUtility.ToHtmlStringRGB(paint.Color) + Percent(paint.Color.a);
  }

  // Short, as the text editor's Font row names it.
  [ElementUI.Pure]
  private static string FontName(string font, OverlayFonts fonts)
  {
    string key = OverlayFontKey.Normalize(font);
    if (key.Length == 0)
      return Strings.Common.Default;
    string name = OverlayFonts.DisplayName(key);
    if (StatusOf(key, fonts) == OverlayFontStatus.Missing)
      return Strings.Common.NotOnThisComputer;
    return name.Length > FontNameLength ? name.Substring(0, FontNameLength - 1).TrimEnd() + "…" : name;
  }

  [ElementUI.Pure]
  private static UiColor FontInk(string font, OverlayFonts fonts, bool on)
  {
    string key = OverlayFontKey.Normalize(font);
    return !on ? Colors.Muted
      : key.Length > 0 && StatusOf(key, fonts) == OverlayFontStatus.Missing ? Missing
      : Colors.Foreground;
  }

  [ElementUI.Pure]
  private static UiColor Ink(bool on) => on ? Colors.Foreground : Colors.Muted;

  [ElementUI.Pure]
  private static string AnchorName(Anchor anchor) => GrowPickerViewModel.ShortName((OverlayGrowth)(int)anchor);

  [ElementUI.Pure]
  private static string ShortcutCaption(bool has, bool modifier, string modifierText, string key) =>
    !has ? Strings.Common.None
    : modifier ? modifierText + " + " + key
    : key;

  private static OverlayFontStatus StatusOf(string key, OverlayFonts fonts) =>
    fonts?.Status(key) ?? OverlayFontStatus.Missing;

  private static string Percent(float alpha) => alpha < .995f ? "  " + Mathf.RoundToInt(alpha * 100) + "%" : "";
}
