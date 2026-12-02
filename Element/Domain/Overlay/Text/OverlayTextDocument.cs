using System;
using System.Collections.Generic;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Text;

/// <summary>
/// The editable form of a text element. Positions are caret positions between
/// items, so a value is always selected, deleted and skipped as one character.
/// Colors are shared, never mutated; callers pass a fresh copy to change one.
/// </summary>
internal sealed class OverlayTextDocument
{
  public const int MaxItems = 500;
  private static readonly OverlayColorSettings DefaultColor = OverlayColorSettings.Custom("#FFFFFF");
  private readonly List<OverlayTextItem> _items = new();

  public int Count => _items.Count;
  public OverlayTextItem this[int index] => _items[index];

  public static OverlayTextDocument FromRuns(IEnumerable<OverlayTextRun> runs)
  {
    OverlayTextDocument document = new();
    if (runs == null)
      return document;
    foreach (OverlayTextRun run in runs)
    {
      if (run == null)
        continue;
      OverlayColorSettings color = (run.Color ?? DefaultColor).Clone();
      float size = ValidSize(run.Size);
      string sizeFormula = Formula(run.SizeFormula);
      string font = OverlayFontKey.Normalize(run.Font);
      if (run.IsValue)
      {
        string formula = Formula(run.Value);
        if (formula.Length > 0)
          document._items.Add(
            OverlayTextItem.ValueItem(formula, color, size, sizeFormula, font, run.Animate, Formula(run.AnimateFormula))
          );
      }
      else
        AppendCharacters(document._items, run.Text, color, size, sizeFormula, font);
    }
    return document;
  }

  public List<OverlayTextRun> ToRuns()
  {
    List<OverlayTextRun> runs = new();
    StringBuilder literal = new();
    OverlayTextItem? style = null;
    foreach (OverlayTextItem item in _items)
    {
      if (!item.IsValue && style != null && item.SameStyle(style.Value))
      {
        literal.Append(item.Text);
        continue;
      }
      Flush();
      if (item.IsValue)
      {
        OverlayTextRun run = OverlayTextRun.ValueRun(item.Value, item.Color.Clone());
        run.Size = item.Size;
        run.SizeFormula = item.SizeFormula;
        run.Font = item.Font;
        run.Animate = item.Animate;
        run.AnimateFormula = item.AnimateFormula;
        runs.Add(run);
      }
      else
      {
        style = item;
        literal.Append(item.Text);
      }
    }
    Flush();
    return runs;

    void Flush()
    {
      if (style != null && literal.Length > 0)
      {
        OverlayTextRun run = OverlayTextRun.Literal(literal.ToString(), style.Value.Color.Clone());
        run.Size = style.Value.Size;
        run.SizeFormula = style.Value.SizeFormula;
        run.Font = style.Value.Font;
        runs.Add(run);
      }
      literal.Clear();
      style = null;
    }
  }

  public OverlayTextDocument Clone()
  {
    OverlayTextDocument copy = new();
    copy._items.AddRange(_items);
    return copy;
  }

  public bool SameAs(OverlayTextDocument other)
  {
    if (other == null || other.Count != Count)
      return false;
    for (int i = 0; i < Count; i++)
    {
      OverlayTextItem a = _items[i],
        b = other._items[i];
      if (a.Text != b.Text || a.Value != b.Value || !a.SameStyle(b))
        return false;
    }
    return true;
  }

  /// <summary>Replaces each value <paramref name="literal"/> names with plain characters in its style.</summary>
  public void ReplaceValues(Func<string, string> literal)
  {
    for (int i = _items.Count - 1; i >= 0; i--)
    {
      OverlayTextItem item = _items[i];
      string text = item.IsValue ? literal(item.Value) : null;
      if (text == null)
        continue;
      List<OverlayTextItem> characters = new();
      AppendCharacters(characters, text, item.Color, item.Size, item.SizeFormula, item.Font);
      _items.RemoveAt(i);
      _items.InsertRange(i, characters);
    }
    if (_items.Count > MaxItems)
      _items.RemoveRange(MaxItems, _items.Count - MaxItems);
  }

  /// <summary>Replaces the range with typed or pasted text; returns the caret after it.</summary>
  public int InsertText(
    int start,
    int end,
    string text,
    OverlayColorSettings color,
    float size = 0,
    string sizeFormula = null,
    string font = null
  )
  {
    List<OverlayTextItem> items = new();
    AppendCharacters(
      items,
      text,
      color ?? DefaultColor,
      ValidSize(size),
      Formula(sizeFormula),
      OverlayFontKey.Normalize(font)
    );
    return InsertItems(start, end, items);
  }

  /// <summary>Inserts a value (a saved formula such as a key); returns the caret after it.</summary>
  public int InsertValue(
    int start,
    int end,
    string formula,
    OverlayColorSettings color,
    float size = 0,
    string sizeFormula = null,
    string font = null,
    bool animate = false
  )
  {
    formula = Formula(formula);
    if (formula.Length == 0)
      return Clamp(start);
    return InsertItems(
      start,
      end,
      new[]
      {
        OverlayTextItem.ValueItem(
          formula,
          color ?? DefaultColor,
          ValidSize(size),
          Formula(sizeFormula),
          OverlayFontKey.Normalize(font),
          animate
        ),
      }
    );
  }

  /// <summary>Changes one value's formula; an empty formula removes the value.</summary>
  public void SetValue(int index, string formula)
  {
    if (index < 0 || index >= _items.Count || !_items[index].IsValue)
      return;
    formula = Formula(formula);
    if (formula.Length == 0)
      _items.RemoveAt(index);
    else
      _items[index] = _items[index].WithValue(formula);
  }

  public int InsertItems(int start, int end, IReadOnlyList<OverlayTextItem> items)
  {
    Order(ref start, ref end);
    _items.RemoveRange(start, end - start);
    int room = Math.Max(0, MaxItems - _items.Count);
    int count = Math.Min(room, items.Count);
    for (int i = 0; i < count; i++)
      _items.Insert(start + i, items[i]);
    return start + count;
  }

  public void Delete(int start, int end)
  {
    Order(ref start, ref end);
    _items.RemoveRange(start, end - start);
  }

  public List<OverlayTextItem> Slice(int start, int end)
  {
    Order(ref start, ref end);
    return _items.GetRange(start, end - start);
  }

  public void SetColor(int start, int end, OverlayColorSettings color)
  {
    Order(ref start, ref end);
    for (int i = start; i < end; i++)
      _items[i] = _items[i].WithColor(color.Clone());
  }

  /// <summary>Gives each item's color the same cases (saved text; empty for none), keeping its own color.</summary>
  public void SetColorCases(int start, int end, string cases)
  {
    Order(ref start, ref end);
    cases ??= string.Empty;
    for (int i = start; i < end; i++)
    {
      OverlayColorSettings color = _items[i].Color.Clone();
      color.Formula = cases;
      _items[i] = _items[i].WithColor(color);
    }
  }

  /// <summary>Changes only the opacity of each item's color; formulas give percent.</summary>
  public void SetAlpha(int start, int end, float alpha, string alphaFormula = null)
  {
    Order(ref start, ref end);
    alphaFormula = Formula(alphaFormula);
    for (int i = start; i < end; i++)
    {
      OverlayColorSettings color = _items[i].Color.Clone();
      color.Alpha = alpha;
      color.AlphaFormula = alphaFormula;
      _items[i] = _items[i].WithColor(color);
    }
  }

  /// <summary>
  /// Adds the values the range shows to <paramref name="output"/>, each once
  /// and in order; a calculation adds each value it uses.
  /// </summary>
  public void ValuesIn(int start, int end, List<OverlayValueId> output)
  {
    Order(ref start, ref end);
    for (int i = start; i < end; i++)
    {
      if (!_items[i].IsValue)
        continue;
      Collect(OverlayVariable.Parse(_items[i].Value), output, 0);
    }
  }

  // Every live value a variable reads, its slots included, in order.
  private static void Collect(OverlayVariable variable, List<OverlayValueId> output, int depth)
  {
    if (depth > 16)
      return;
    for (int t = 0; t < variable.Count; t++)
    {
      OverlayPiece piece = variable[t];
      if (piece.Kind == OverlayPieceKind.Value && !output.Contains(piece.Value))
        output.Add(piece.Value);
      foreach (OverlayVariable slot in piece.Slots)
        Collect(slot, output, depth + 1);
    }
  }

  public void SetSize(int start, int end, float size, string sizeFormula = null)
  {
    Order(ref start, ref end);
    size = ValidSize(size);
    sizeFormula = Formula(sizeFormula);
    for (int i = start; i < end; i++)
      _items[i] = _items[i].WithSize(size, sizeFormula);
  }

  /// <summary>Gives the range one font (an OverlayFontKey); empty follows the default font.</summary>
  public void SetFont(int start, int end, string font)
  {
    Order(ref start, ref end);
    font = OverlayFontKey.Normalize(font);
    for (int i = start; i < end; i++)
      _items[i] = _items[i].WithFont(font);
  }

  /// <summary>The range's font, or null when it mixes fonts or is empty.</summary>
  public string RangeFont(int start, int end)
  {
    Order(ref start, ref end);
    if (start == end)
      return null;
    string font = _items[start].Font;
    for (int i = start + 1; i < end; i++)
      if (_items[i].Font != font)
        return null;
    return font;
  }

  /// <summary>Turns animation on or off for the range's values; the text between them never moves.</summary>
  public void SetAnimate(int start, int end, bool animate)
  {
    Order(ref start, ref end);
    for (int i = start; i < end; i++)
      if (_items[i].IsValue)
        _items[i] = _items[i].WithAnimate(animate);
  }

  /// <summary>The range's values grow while <paramref name="formula"/> holds.</summary>
  public void SetAnimateFormula(int start, int end, string formula)
  {
    Order(ref start, ref end);
    for (int i = start; i < end; i++)
      if (_items[i].IsValue)
        _items[i] = _items[i].WithAnimateFormula(formula);
  }

  /// <summary>
  /// The formula all of the range's values grow by; empty while they follow a
  /// plain switch, or differ, or there are none.
  /// </summary>
  public string AnimateFormula(int start, int end)
  {
    Order(ref start, ref end);
    string shared = null;
    for (int i = start; i < end; i++)
    {
      if (!_items[i].IsValue)
        continue;
      string formula = _items[i].AnimateFormula;
      if (shared == null)
        shared = formula;
      else if (shared != formula)
        return string.Empty;
    }
    return shared ?? string.Empty;
  }

  public OverlayAnimateState AnimateState(int start, int end)
  {
    Order(ref start, ref end);
    bool on = false,
      off = false;
    for (int i = start; i < end; i++)
      if (_items[i].IsValue)
      {
        bool grows = _items[i].Animate || _items[i].AnimateFormula.Length > 0;
        on |= grows;
        off |= !grows;
      }
    return on && off ? OverlayAnimateState.Mixed
      : on ? OverlayAnimateState.On
      : off ? OverlayAnimateState.Off
      : OverlayAnimateState.NoValues;
  }

  /// <summary>A new value animates like the nearest value, before the caret first; with none, it doesn't.</summary>
  public bool TypingAnimate(int caret)
  {
    caret = Clamp(caret);
    for (int i = caret - 1; i >= 0; i--)
      if (_items[i].IsValue)
        return _items[i].Animate;
    for (int i = caret; i < _items.Count; i++)
      if (_items[i].IsValue)
        return _items[i].Animate;
    return false;
  }

  /// <summary>New typing continues the nearest literal text's color, size and font.</summary>
  public OverlayColorSettings TypingColor(int caret) => TypingItem(caret)?.Color ?? DefaultColor;

  public float TypingSize(int caret) => TypingItem(caret)?.Size ?? 0;

  public string TypingSizeFormula(int caret) => TypingItem(caret)?.SizeFormula ?? string.Empty;

  public string TypingFont(int caret) => TypingItem(caret)?.Font ?? string.Empty;

  private OverlayTextItem? TypingItem(int caret)
  {
    caret = Clamp(caret);
    for (int i = caret - 1; i >= 0; i--)
      if (!_items[i].IsValue)
        return _items[i];
    for (int i = caret; i < _items.Count; i++)
      if (!_items[i].IsValue)
        return _items[i];
    return null;
  }

  public int WordStart(int caret)
  {
    caret = Clamp(caret);
    while (caret > 0 && IsSpace(caret - 1))
      caret--;
    if (caret > 0 && !IsWordCharacter(caret - 1))
      return caret - 1;
    while (caret > 0 && IsWordCharacter(caret - 1))
      caret--;
    return caret;
  }

  public int WordEnd(int caret)
  {
    caret = Clamp(caret);
    while (caret < _items.Count && IsSpace(caret))
      caret++;
    if (caret < _items.Count && !IsWordCharacter(caret))
      return caret + 1;
    while (caret < _items.Count && IsWordCharacter(caret))
      caret++;
    return caret;
  }

  public string PlainText(int start, int end, Func<string, string> valueText)
  {
    Order(ref start, ref end);
    StringBuilder builder = new();
    for (int i = start; i < end; i++)
      builder.Append(_items[i].IsValue ? valueText(_items[i].Value) : _items[i].Text);
    return builder.ToString();
  }

  public int Clamp(int caret) => Math.Max(0, Math.Min(_items.Count, caret));

  private void Order(ref int start, ref int end)
  {
    start = Clamp(start);
    end = Clamp(end);
    if (end < start)
      (start, end) = (end, start);
  }

  private static float ValidSize(float size) => float.IsNaN(size) || float.IsInfinity(size) || size <= 0 ? 0 : size;

  // The saved form of a formula, or empty when it holds nothing usable.
  private static string Formula(string text)
  {
    if (string.IsNullOrEmpty(text))
      return string.Empty;
    OverlayVariable formula = OverlayVariable.Parse(text);
    return formula.IsEmpty ? string.Empty : formula.Serialize();
  }

  // Values and punctuation are words of their own.
  private bool IsWordCharacter(int index) =>
    !_items[index].IsValue && (char.IsLetterOrDigit(_items[index].Text, 0) || _items[index].Text[0] == '_');

  private bool IsSpace(int index) => !_items[index].IsValue && char.IsWhiteSpace(_items[index].Text, 0);

  private static void AppendCharacters(
    List<OverlayTextItem> items,
    string text,
    OverlayColorSettings color,
    float size,
    string sizeFormula = null,
    string font = null
  )
  {
    if (string.IsNullOrEmpty(text))
      return;
    for (int i = 0; i < text.Length; i++)
    {
      char c = text[i];
      if (c == '\r')
      {
        if (i + 1 < text.Length && text[i + 1] == '\n')
          continue;
        c = '\n';
      }
      if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
      {
        items.Add(OverlayTextItem.Character(text.Substring(i, 2), color, size, sizeFormula, font));
        i++;
        continue;
      }
      if (char.IsSurrogate(c) || (char.IsControl(c) && c != '\n' && c != '\t'))
        continue;
      items.Add(OverlayTextItem.Character(c.ToString(), color, size, sizeFormula, font));
    }
  }
}
