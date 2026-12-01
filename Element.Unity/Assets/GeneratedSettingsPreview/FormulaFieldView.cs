using System;
using System.Globalization;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.Parts.Formula
{

/// <summary>
/// A number field (칸) beside the preview, as a pill: the number mark, its
/// name and what it comes out to, <c># 너비 160 px</c>. A number worked out
/// from a formula reads in the accent; the formula itself is typed in the
/// input dock, which a click points at it. The pill is the button, so it
/// lights up exactly where it is drawn. It grows with what it shows, so
/// callers lay it out after <see cref="Set"/>.
/// </summary>
internal sealed class FormulaFieldView
{
  public const float Height = 32;
  private const float MinimumBody = 34,
    MaximumText = 240,
    MarkSize = 18,
    MarkWidth = MarkSize + 6;

  // Opaque, so the overlay behind never shows through the pill.
  private static readonly Color Rest = UiPalette.Wash(UiPalette.EditorDim, .19f);
  private static readonly Color Hover = UiPalette.Wash(UiPalette.EditorDim, .265f);

  private readonly Button _body;
  private readonly RoundedRect _ring;
  private readonly RectTransform _mark;
  private readonly bool _reduceMotion;
  private readonly TextMeshProUGUI _text,
    _unit,
    _prefix;
  private float _unitWidth,
    _prefixWidth;
  private float _textWidth;
  private bool _active;
  private bool _fills;
  private string _value = "";

  public FormulaFieldView(
    UiFactory ui,
    Transform parent,
    string name,
    string unit,
    Action activate,
    bool reduceMotion,
    string prefix = ""
  )
  {
    _reduceMotion = reduceMotion;
    _body = UiCapsules.CapsuleButton(ui, parent, name, "", 0, 0, 10, Height, 14, activate, false, reduceMotion);
    Root = (RectTransform)_body.transform;
    // The open field's outline, as a row of the column has: drawn over the pill, never pressed.
    _ring = new GameObject("Field ring", typeof(RectTransform)).AddComponent<RoundedRect>();
    _ring.transform.SetParent(Root, false);
    UiFactory.Stretch(_ring.rectTransform, 0, 0, 0, 0);
    _ring.raycastTarget = false;
    _ring.color = Color.clear;
    _ring.Radius = Height / 2;
    Color ink = TypeMarks.InkColor(OverlayValueType.Number);
    _mark = ui.Panel("Number mark", Root, 0, 0, MarkSize, MarkSize, new Color(1, 1, 1, .1f)).rectTransform;
    TextMeshProUGUI glyph = ui.Text(TypeMarks.Glyph(OverlayValueType.Number), _mark, 0, 0, MarkSize, MarkSize, 12, ink);
    glyph.alignment = TextAlignmentOptions.Center;
    glyph.textWrappingMode = TextWrappingModes.NoWrap;
    _prefix = ui.Text(prefix, Root, 0, 0, 10, Height, 13, UiPalette.Foreground);
    _prefix.textWrappingMode = TextWrappingModes.NoWrap;
    _prefixWidth = Measure(_prefix, 5);
    _text = ui.Text("", Root, 0, 0, 10, Height, 15);
    _text.alignment = TextAlignmentOptions.MidlineRight;
    _text.textWrappingMode = TextWrappingModes.NoWrap;
    _text.overflowMode = TextOverflowModes.Ellipsis;
    _unit = ui.Text(unit, Root, 0, 0, 10, Height, 12, UiPalette.Muted);
    _unit.textWrappingMode = TextWrappingModes.NoWrap;
    _unitWidth = Measure(_unit, 3);
    Paint();
  }

  public RectTransform Root { get; }

  public float Width { get; private set; }

  public string Name => Root.name;

  /// <summary>The number shown, without the "=" a worked-out one leads with.</summary>
  public string Text => _value;

  /// <summary>The shown number came from a formula.</summary>
  public bool Computed { get; private set; }

  /// <summary>
  /// Shows a result; <paramref name="computed"/> when a formula produced it,
  /// <paramref name="active"/> while the input dock edits it.
  /// </summary>
  public void Set(string text, bool computed, bool active)
  {
    text ??= "";
    Computed = computed;
    _value = text;
    // What a calculation or a condition works out to reads as a result, as in the column: "= 320".
    string shown = computed && text.Length > 0 ? "= " + text : text;
    _text.text = shown;
    _text.color = computed ? UiPalette.SoftAccent : UiPalette.Foreground;
    _textWidth = Mathf.Min(MaximumText, Mathf.Ceil(_text.GetPreferredValues(shown).x) + 1);
    // A field made while hidden (as in a closed color picker) is measured
    // once it shows.
    if (_prefixWidth == 0)
      _prefixWidth = Measure(_prefix, 5);
    if (_unitWidth == 0)
      _unitWidth = Measure(_unit, 3);
    Width = Mathf.Max(MinimumBody, MarkWidth + _prefixWidth + _textWidth + _unitWidth + 22);
    if (_fills)
      LayOutAcross();
    else
    {
      float left = (Width - MarkWidth - _prefixWidth - _textWidth - _unitWidth) * .5f;
      UiFactory.Place(_mark, left, (Height - MarkSize) * .5f, MarkSize, MarkSize);
      left += MarkWidth;
      UiFactory.Place(_prefix.rectTransform, left, 0, _prefixWidth, Height);
      UiFactory.Place(_text.rectTransform, left + _prefixWidth, 0, _textWidth, Height);
      UiFactory.Place(_unit.rectTransform, left + _prefixWidth + _textWidth + 3, 0, _unitWidth, Height);
    }
    if (_active != active)
    {
      _active = active;
      Paint();
    }
  }

  // Zero for no text, and while hidden, when the text can't be measured yet.
  private static float Measure(TextMeshProUGUI label, float gap) =>
    label.text.Length > 0 && label.gameObject.activeInHierarchy
      ? Mathf.Ceil(label.GetPreferredValues(label.text).x) + gap
      : 0;

  public void Place(float x, float y) => UiFactory.Place(Root, x, y, Width, Height);

  /// <summary>
  /// The pill spans what holds it, whatever size that becomes: its mark and
  /// what it is named on the left (<paramref name="prefix"/>, empty for
  /// nothing), the number and its unit on the right.
  /// </summary>
  public void Fill(string prefix)
  {
    if (!_fills)
    {
      _fills = true;
      float inset = Mathf.Max(0, (((RectTransform)Root.parent).rect.height - Height) * .5f);
      UiFactory.Stretch(Root, 0, inset, 0, inset);
    }
    if (_prefix.text != prefix)
    {
      _prefix.text = prefix;
      _prefixWidth = 0;
    }
    if (_prefixWidth == 0)
      _prefixWidth = Measure(_prefix, 5);
    if (_unitWidth == 0)
      _unitWidth = Measure(_unit, 3);
    LayOutAcross();
  }

  private void LayOutAcross()
  {
    const float inset = 12;
    float room = Root.rect.width - inset * 2 - _prefixWidth - _unitWidth - 3;
    // In a narrow place the number keeps its room; the mark steps aside.
    bool marked = room - MarkWidth >= _textWidth;
    if (_mark.gameObject.activeSelf != marked)
      _mark.gameObject.SetActive(marked);
    float markWidth = marked ? MarkWidth : 0;
    room -= markWidth;
    float text = room > 0 ? Mathf.Min(room, _textWidth) : _textWidth;
    UiFactory.Place(_mark, inset, (Height - MarkSize) * .5f, MarkSize, MarkSize);
    UiFactory.Place(_prefix.rectTransform, inset + markWidth, 0, _prefixWidth, Height);
    FromRight(_unit.rectTransform, inset, _unitWidth);
    FromRight(_text.rectTransform, inset + _unitWidth + 3, text);
  }

  private static void FromRight(RectTransform rect, float right, float width)
  {
    rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
    rect.sizeDelta = new Vector2(width, Height);
    rect.anchoredPosition = new Vector2(-right, 0);
  }

  /// <summary>A result as a field shows it: up to one decimal.</summary>
  public static string Number(double value) =>
    double.IsNaN(value) || double.IsInfinity(value) ? "—" : value.ToString("0.#", CultureInfo.InvariantCulture);

  public bool Contains(Vector2 screen) => PopoverPlacement.Contains(Root, screen);

  public void SetVisible(bool visible)
  {
    if (Root.gameObject.activeSelf != visible)
      Root.gameObject.SetActive(visible);
  }

  // The pill itself carries every state, so hover covers exactly what is drawn.
  private void Paint()
  {
    Color accent = UiPalette.SoftAccent;
    // Open, it is a dark tint of the highlight color inside its outline.
    Color rest = _active ? Color.Lerp(Rest, accent, .2f) : Rest;
    _ring.SetStroke(_active ? accent : Color.clear, FieldLook.Edge);
    ColorBlock colors = _body.colors;
    colors.normalColor = colors.selectedColor = rest;
    colors.highlightedColor = _active ? Color.Lerp(Rest, accent, .3f) : Hover;
    colors.pressedColor = Color.Lerp(Hover, Color.white, .1f);
    colors.fadeDuration = _reduceMotion ? 0 : .08f;
    ((UiButton)_body).SetPalette(colors);
  }
}

}
