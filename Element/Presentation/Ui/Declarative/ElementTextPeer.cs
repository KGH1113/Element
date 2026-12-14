using System;
using ElementUI;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.Ui.Declarative;

/// <summary>ElementUI's text, drawn with <see cref="ElementTextGraphic"/> so Korean lines break between words.</summary>
internal sealed class ElementTextPeer : RectPeer, ITextPeer
{
  private readonly ElementTextGraphic _text;
  private readonly UguiTheme _theme;

  public ElementTextPeer(Transform parent, UguiTheme theme)
    : base(parent, "Text")
  {
    _theme = theme;
    // As ElementUI's own text peer sets it up.
    _text = GameObject.AddComponent<ElementTextGraphic>();
    _text.raycastTarget = false;
    _text.richText = false;
    _text.overflowMode = TextOverflowModes.Overflow;
    _text.margin = Vector4.zero;
    _text.alignment = TextAlignmentOptions.TopLeft;
    if (theme.Font != null)
      _text.font = theme.Font;
  }

  public void SetText(string text)
  {
    if (_text.text != text)
      _text.text = text;
  }

  public void SetChars(char[] chars, int length) => _text.SetCharArray(chars, 0, length);

  public void SetStyle(in TextStyle style) => TextPeer.Apply(_text, in style, _theme);

  public override object GetNative(Type type) =>
    type == typeof(TMP_Text)
    || type == typeof(TextMeshProUGUI)
    || type == typeof(Graphic)
    || type == typeof(ElementTextGraphic)
      ? _text
      : base.GetNative(type);
}
