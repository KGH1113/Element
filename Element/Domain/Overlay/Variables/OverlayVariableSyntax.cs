using System;
using System.Globalization;
using System.Text;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Values;

namespace Element.Domain.Overlay.Variables;

/// <summary>
/// How a variable is written and saved. One value alone saves as its key, so
/// texts from 1.1 read unchanged; otherwise values go in braces
/// (<c>{combo}*2</c>), words in quotes (<c>"FC"</c>), colors as #RRGGBB,
/// true or false as such, a point as <c>at(TopLeft)</c>, an image as
/// <c>img("badge.png")</c>, a font as <c>font("Pretendard|Bold")</c>, a
/// function by its key with its slots (<c>clamp({combo};0;300)</c>), a
/// comparison between its two sides (<c>{combo}&gt;=100</c>) and a group in
/// parentheses. Pieces side by side are kept apart by a space. A condition
/// saved before functions, <c>if(left;sign;right;result;default)</c>, reads
/// as a condition with two operands and a sign, like the current editor.
/// </summary>
internal static class OverlayVariableSyntax
{
  private const int MaxDepth = 16;

  // An identifier this long is never a function's key.
  private const int LongestKey = 12;

  public static OverlayVariable Parse(string text)
  {
    if (string.IsNullOrEmpty(text))
      return new OverlayVariable();
    string trimmed = text.Trim();
    if (
      OverlayValueCatalog.TryResolve(trimmed, out OverlayValueDefinition single)
      && single.Id != OverlayValueId.CustomColor
    )
      return new OverlayVariable(OverlayPiece.ValuePiece(single.Id));
    int at = 0;
    OverlayVariable variable = ReadVariable(trimmed, ref at, 0);
    return Listed(variable);
  }

  public static string Serialize(OverlayVariable variable)
  {
    if (variable == null)
      return string.Empty;
    // One value read as it is shows is saved by its name alone.
    if (variable.IsSingleValue(out OverlayValueId only) && variable[0].Digits < 0)
      return OverlayValueCatalog.Get(only).Key;
    StringBuilder builder = new();
    Write(builder, variable);
    return builder.ToString();
  }

  /// <summary>Readable form for tooltips, in the caller's words.</summary>
  public static string Describe(
    OverlayVariable variable,
    Func<OverlayValueDefinition, string> name,
    OverlayVariableWords words
  )
  {
    StringBuilder builder = new();
    DescribeInto(builder, variable, name, words ?? OverlayVariableWords.Plain, 0);
    return builder.ToString();
  }

  /// <summary>How a comparison's sign is saved: &lt;= for ≤, != for ≠, ~ for "contains".</summary>
  public static string CompareText(char op) =>
    op switch
    {
      '≤' => "<=",
      '≥' => ">=",
      '≠' => "!=",
      _ => op.ToString(),
    };

  // The decimals chosen after a value's name ("progress-current:1"), taken off the name; -1 for none.
  private static int Digits(ref string key)
  {
    int colon = key.LastIndexOf(':');
    if (
      colon <= 0
      || colon == key.Length - 1
      || !int.TryParse(key.Substring(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int digits)
    )
      return -1;
    key = key.Substring(0, colon);
    return Math.Min(digits, OverlayValueNumbers.Most);
  }

  // ---- Writing ----

  private static void Write(StringBuilder builder, OverlayVariable variable)
  {
    for (int i = 0; i < variable.Count; i++)
    {
      OverlayPiece piece = variable[i];
      // Pieces side by side need a space; a calculation needs none.
      if (i > 0 && piece.Kind != OverlayPieceKind.Operator && variable[i - 1].Kind != OverlayPieceKind.Operator)
        builder.Append(' ');
      switch (piece.Kind)
      {
        case OverlayPieceKind.Number:
          builder.Append(piece.Text);
          break;
        case OverlayPieceKind.Text:
          AppendQuoted(builder, piece.Text);
          break;
        case OverlayPieceKind.Image:
          builder.Append("img(");
          AppendQuoted(builder, piece.Text);
          builder.Append(')');
          break;
        case OverlayPieceKind.Font:
          builder.Append("font(");
          AppendQuoted(builder, piece.Text);
          builder.Append(')');
          break;
        case OverlayPieceKind.Color:
          builder.Append(piece.Text);
          break;
        case OverlayPieceKind.Bool:
          builder.Append(piece.Bool ? "true" : "false");
          break;
        case OverlayPieceKind.Compare:
          builder.Append(CompareText(piece.Op));
          break;
        case OverlayPieceKind.Point:
          builder.Append("at(").Append(piece.Point.ToString()).Append(')');
          break;
        case OverlayPieceKind.Operator:
          builder.Append(piece.Op);
          break;
        case OverlayPieceKind.Value:
          // Decimals chosen here follow the name: {progress-current:1}.
          builder.Append('{').Append(OverlayValueCatalog.Get(piece.Value).Key);
          if (piece.Digits >= 0)
            builder.Append(':').Append(piece.Digits);
          builder.Append('}');
          break;
        case OverlayPieceKind.Function:
          WriteFunction(builder, piece);
          break;
        case OverlayPieceKind.Group:
          builder.Append('(');
          Write(builder, piece.Slots[0]);
          builder.Append(')');
          break;
        case OverlayPieceKind.Time:
          builder.Append("time(");
          AppendQuoted(builder, piece.Text);
          builder.Append(')');
          break;
        case OverlayPieceKind.Key:
          builder.Append("key(");
          AppendQuoted(builder, piece.Text);
          builder.Append(')');
          break;
      }
    }
  }

  // A comparison with one sign between two sides reads as it is written; anything else by its key.
  private static void WriteFunction(StringBuilder builder, OverlayPiece piece)
  {
    // Keep the readable preset spelling and compatibility with earlier releases.
    if (OverlayFunctions.Is(piece, OverlayFunctions.If) && piece.Slots.Length == 5)
    {
      OverlayVariable[] slots = piece.Slots;
      builder.Append("if(all(");
      WriteFunction(builder, OverlayPiece.FunctionPiece(OverlayFunctions.Comparison, slots[0], slots[1], slots[2]));
      builder.Append(");");
      Write(builder, slots[OverlayFunctions.Then]);
      builder.Append(';');
      Write(builder, slots[OverlayFunctions.Otherwise]);
      builder.Append(')');
      return;
    }
    if (Infix(piece))
    {
      Write(builder, piece.Slots[OverlayFunctions.Left]);
      builder.Append(CompareText(piece.Slots[OverlayFunctions.Sign][0].Op));
      Write(builder, piece.Slots[OverlayFunctions.Right]);
      return;
    }
    builder.Append(piece.Text).Append('(');
    for (int s = 0; s < piece.Slots.Length; s++)
    {
      if (s > 0)
        builder.Append(';');
      Write(builder, piece.Slots[s]);
    }
    builder.Append(')');
  }

  private static bool Infix(OverlayPiece piece) =>
    OverlayFunctions.Is(piece, OverlayFunctions.Comparison)
    && piece.Slots.Length == 3
    && !piece.Slots[OverlayFunctions.Left].IsEmpty
    && !piece.Slots[OverlayFunctions.Right].IsEmpty
    && piece.Slots[OverlayFunctions.Sign].Count == 1
    && piece.Slots[OverlayFunctions.Sign][0].Kind == OverlayPieceKind.Compare
    && !HasCompare(piece.Slots[OverlayFunctions.Left])
    && !HasCompare(piece.Slots[OverlayFunctions.Right]);

  private static bool HasCompare(OverlayVariable variable)
  {
    for (int i = 0; i < variable.Count; i++)
      if (variable[i].Kind == OverlayPieceKind.Compare)
        return true;
    return false;
  }

  private static void AppendQuoted(StringBuilder builder, string text)
  {
    builder.Append('"');
    foreach (char c in text)
    {
      if (c == '"' || c == '\\')
        builder.Append('\\');
      builder.Append(c);
    }
    builder.Append('"');
  }

  // ---- Reading ----

  // Reads pieces until the end, a ';' or a ')' of the variable around it.
  private static OverlayVariable ReadVariable(string text, ref int at, int depth)
  {
    OverlayVariable variable = new();
    while (at < text.Length && variable.Count < OverlayVariable.MaxPieces)
    {
      char c = text[at];
      if (c == ';' || c == ')')
        break;
      if (char.IsWhiteSpace(c))
      {
        at++;
        continue;
      }
      OverlayPiece last = variable.Last;
      bool operand = last == null || last.Kind == OverlayPieceKind.Operator || last.Kind == OverlayPieceKind.Compare;
      if (c == '{')
      {
        int close = text.IndexOf('}', at + 1);
        if (close < 0)
        {
          at = text.Length;
          break;
        }
        string key = text.Substring(at + 1, close - at - 1);
        at = close + 1;
        int digits = Digits(ref key);
        // A built-in value that no longer exists drops out; a mod's value stays while that mod is missing.
        if (OverlayValueCatalog.TryResolve(key, out OverlayValueDefinition value))
          variable.Add(OverlayPiece.ValuePiece(value.Id, digits));
        continue;
      }
      if (c == '"')
      {
        variable.Add(OverlayPiece.TextPiece(ReadQuoted(text, ref at)));
        continue;
      }
      if (Word(text, at, "img("))
      {
        variable.Add(OverlayPiece.ImagePiece(ReadNamed(text, ref at, 4)));
        continue;
      }
      if (Word(text, at, "font("))
      {
        variable.Add(OverlayPiece.FontPiece(ReadNamed(text, ref at, 5)));
        continue;
      }
      if (Word(text, at, "time("))
      {
        variable.Add(OverlayPiece.TimePiece(ReadNamed(text, ref at, 5)));
        continue;
      }
      if (Word(text, at, "key("))
      {
        variable.Add(OverlayPiece.KeyPiece(ReadNamed(text, ref at, 4)));
        continue;
      }
      if (c == '#')
      {
        int length = 1;
        while (at + length < text.Length && length < 7 && Uri.IsHexDigit(text[at + length]))
          length++;
        if (length == 7)
          variable.Add(OverlayPiece.ColorPiece(text.Substring(at, 7)));
        at += length;
        continue;
      }
      if (c == '(' && depth < MaxDepth)
      {
        at++;
        OverlayVariable inner = Listed(ReadVariable(text, ref at, depth + 1));
        Close(text, ref at);
        variable.Add(OverlayPiece.GroupPiece(inner));
        continue;
      }
      if (Word(text, at, "at("))
      {
        int close = text.IndexOf(')', at + 3);
        string name = (close < 0 ? text.Substring(at + 3) : text.Substring(at + 3, close - at - 3)).Trim();
        at = close < 0 ? text.Length : close + 1;
        // A point this version doesn't know drops out.
        if (Enum.TryParse(name, true, out OverlayGrowth point) && Enum.IsDefined(typeof(OverlayGrowth), point))
          variable.Add(OverlayPiece.PointPiece(point));
        continue;
      }
      if (FunctionAt(text, at, out OverlayFunction function))
      {
        at += function.Key.Length + 1;
        OverlayPiece read = depth < MaxDepth ? ReadFunction(text, ref at, depth, function) : null;
        if (read != null)
          variable.Add(read);
        continue;
      }
      if (Word(text, at, "true") || Word(text, at, "false"))
      {
        bool yes = text[at] == 't';
        at += yes ? 4 : 5;
        variable.Add(OverlayPiece.BoolPiece(yes));
        continue;
      }
      bool sign = c == '-' && operand;
      if (char.IsDigit(c) || c == '.' || sign)
      {
        int start = at;
        if (sign)
          at++;
        while (at < text.Length && (char.IsDigit(text[at]) || text[at] == '.'))
          at++;
        string number = text.Substring(start, at - start);
        OverlayPiece piece = OverlayPiece.NumberPiece(number);
        if (piece.HasNumber || number == "-")
          variable.Add(piece);
        continue;
      }
      char compare = ReadCompare(text, ref at);
      if (compare != '\0')
      {
        variable.Add(OverlayPiece.ComparePiece(compare));
        continue;
      }
      char op = OverlayVariable.NormalizeOperator(c);
      at++;
      if (op == '\0' || last == null)
        continue;
      if (last.Kind == OverlayPieceKind.Operator)
        variable.Set(variable.Count - 1, OverlayPiece.OperatorPiece(op));
      else
        variable.Add(OverlayPiece.OperatorPiece(op));
    }
    Tidy(variable);
    return Compared(variable);
  }

  // A function's key and its opening parenthesis at <paramref name="at"/>.
  private static bool FunctionAt(string text, int at, out OverlayFunction function)
  {
    function = null;
    if (!(text[at] >= 'a' && text[at] <= 'z'))
      return false;
    int end = at;
    while (end < text.Length && end - at <= LongestKey && text[end] >= 'a' && text[end] <= 'z')
      end++;
    return end < text.Length && text[end] == '(' && OverlayFunctions.TryGet(text.Substring(at, end - at), out function);
  }

  // A function's slots, up to its closing parenthesis; a condition of five slots is one saved before functions.
  private static OverlayPiece ReadFunction(string text, ref int at, int depth, OverlayFunction function)
  {
    OverlayVariable[] read = new OverlayVariable[24];
    int count = 0;
    // Nothing between the parentheses is no slot at all: list() is an empty list.
    bool none = at < text.Length && text[at] == ')';
    while (!none)
    {
      OverlayVariable slot = ReadVariable(text, ref at, depth + 1);
      if (count < read.Length)
        read[count++] = slot;
      if (at < text.Length && text[at] == ';')
      {
        at++;
        continue;
      }
      break;
    }
    Close(text, ref at);
    if (function.Key == OverlayFunctions.If && count == 3)
    {
      // A saved Boolean test becomes an explicit comparison. Unwrap a single
      // comparison while keeping multiple all/any rows together as one operand.
      OverlayVariable test = read[0];
      if (test.Count == 1 && OverlayFunctions.IsList(test[0]) && test[0].Slots.Length == 1)
        test = test[0].Slots[0];
      if (test.Count == 1 && OverlayFunctions.Is(test[0], OverlayFunctions.Comparison))
      {
        OverlayVariable[] row = test[0].Slots;
        return OverlayFunctions.Condition(row[0], row[1], row[2], read[1], read[2]);
      }
      return OverlayFunctions.Condition(
        test,
        new OverlayVariable(OverlayPiece.ComparePiece('=')),
        test.IsEmpty ? new OverlayVariable() : new OverlayVariable(OverlayPiece.BoolPiece(true)),
        read[1],
        read[2]
      );
    }
    // Slots this version doesn't expect drop out; missing ones are empty.
    int fitting = count;
    while (fitting > 0 && !function.Fits(fitting) && fitting > function.StartCount)
      fitting--;
    while (!function.Fits(fitting))
      fitting++;
    OverlayVariable[] slots = new OverlayVariable[fitting];
    for (int i = 0; i < fitting; i++)
      slots[i] = i < count ? read[i] : new OverlayVariable();
    // Saved by an earlier build with fewer slots: the new ones take their start (digits' whole digits and commas).
    if (count < fitting)
      OverlayFunctions.FillDefaults(function.Key, slots);
    // A comparison stands in a list of comparisons wherever true or false is asked for, but in a list itself.
    if (function.Key != OverlayFunctions.All && function.Key != OverlayFunctions.Any)
      for (int i = 0; i < slots.Length; i++)
        if (function.SlotAt(i)?.Type == OverlayValueType.Bool)
          slots[i] = Listed(slots[i]);
    if (function.Key is OverlayFunctions.If or OverlayFunctions.Comparison)
      UpgradeJudgment(slots[0], slots[2]);
    return OverlayPiece.FunctionPiece(function.Key, slots);
  }

  // Pieces with a sign between them are a comparison of the two sides.
  private static OverlayVariable Compared(OverlayVariable variable)
  {
    for (int i = 1; i < variable.Count - 1; i++)
    {
      if (variable[i].Kind != OverlayPieceKind.Compare)
        continue;
      OverlayVariable left = new(),
        right = new();
      for (int j = 0; j < i; j++)
        left.Add(variable[j]);
      for (int j = i + 1; j < variable.Count; j++)
        right.Add(variable[j]);
      UpgradeJudgment(left, right);
      return new OverlayVariable(
        OverlayPiece.FunctionPiece(OverlayFunctions.Comparison, left, new OverlayVariable(variable[i]), right)
      );
    }
    return variable;
  }

  // Change old judgment tests only. Ordinary text written by the player stays intact.
  private static void UpgradeJudgment(OverlayVariable left, OverlayVariable right)
  {
    if (left.IsSingleValue(out OverlayValueId id) && id == OverlayValueId.LastHit)
      Update(right);
    if (right.IsSingleValue(out id) && id == OverlayValueId.LastHit)
      Update(left);

    static void Update(OverlayVariable literal)
    {
      if (literal.Count == 1 && literal[0] is { Kind: OverlayPieceKind.Text, Text: "Pure Perfect" })
        literal[0].Text = "XPerfect";
    }
  }

  // A comparison by itself stands in a list of one: the list is what true or false is made with.
  private static OverlayVariable Listed(OverlayVariable variable) =>
    variable.Count == 1 && OverlayFunctions.Is(variable[0], OverlayFunctions.Comparison)
      ? new OverlayVariable(OverlayPiece.FunctionPiece(OverlayFunctions.All, variable))
      : variable;

  // A name in quotes after img( or font(, up to the closing parenthesis.
  private static string ReadNamed(string text, ref int at, int skip)
  {
    at += skip;
    while (at < text.Length && char.IsWhiteSpace(text[at]))
      at++;
    string name = at < text.Length && text[at] == '"' ? ReadQuoted(text, ref at) : string.Empty;
    Close(text, ref at);
    return name;
  }

  // Words in quotes from the opening quote at <paramref name="at"/>, a backslash keeping the next character.
  private static string ReadQuoted(string text, ref int at)
  {
    StringBuilder words = new();
    at++;
    while (at < text.Length && text[at] != '"')
    {
      if (text[at] == '\\' && at + 1 < text.Length)
        at++;
      words.Append(text[at]);
      at++;
    }
    at++;
    return words.ToString();
  }

  private static void Close(string text, ref int at)
  {
    while (at < text.Length && char.IsWhiteSpace(text[at]))
      at++;
    if (at < text.Length && text[at] == ')')
      at++;
  }

  private static bool Word(string text, int at, string word) =>
    string.CompareOrdinal(text, at, word, 0, word.Length) == 0
    && (
      word.EndsWith("(", StringComparison.Ordinal)
      || at + word.Length >= text.Length
      || !char.IsLetterOrDigit(text[at + word.Length])
    );

  // A comparison as saved (<, <=, =, !=, <>, >=, >, ~) or as shown (≤ ≠ ≥); '\0' for none.
  private static char ReadCompare(string text, ref int at)
  {
    char c = text[at];
    char after = at + 1 < text.Length ? text[at + 1] : '\0';
    switch (c)
    {
      case '≤':
      case '≥':
      case '≠':
      case '~':
        at++;
        return c;
      case '<':
        at += after == '=' || after == '>' ? 2 : 1;
        return after == '=' ? '≤'
          : after == '>' ? '≠'
          : '<';
      case '>':
        at += after == '=' ? 2 : 1;
        return after == '=' ? '≥' : '>';
      case '!':
        at += after == '=' ? 2 : 1;
        return '≠';
      case '=':
        at += after == '=' ? 2 : 1;
        return '=';
      default:
        return '\0';
    }
  }

  // An operator needs a number on each side: words, colors and the like
  // can't be calculated with, and drop out with the operator that tried.
  private static void Tidy(OverlayVariable variable)
  {
    for (int i = variable.Count - 1; i >= 0; i--)
    {
      if (variable[i].Kind != OverlayPieceKind.Operator)
        continue;
      bool leftOk = i > 0 && Calculable(variable[i - 1]);
      bool rightOk = i + 1 < variable.Count && Calculable(variable[i + 1]);
      if (leftOk && rightOk)
        continue;
      if (!rightOk && i + 1 < variable.Count && variable[i + 1].Kind != OverlayPieceKind.Operator)
        variable.RemoveAt(i + 1);
      variable.RemoveAt(i);
      if (!leftOk && i > 0 && variable[i - 1].Kind != OverlayPieceKind.Operator)
        variable.RemoveAt(i - 1);
      i = Math.Min(i, variable.Count);
    }
    // A leading or trailing operator has nothing to join.
    while (variable.Count > 0 && variable[0].Kind == OverlayPieceKind.Operator)
      variable.RemoveAt(0);
    while (variable.Count > 0 && variable.Last.Kind == OverlayPieceKind.Operator)
      variable.RemoveAt(variable.Count - 1);
  }

  private static bool Calculable(OverlayPiece piece) =>
    piece.Kind switch
    {
      OverlayPieceKind.Number or OverlayPieceKind.Time => true,
      // A storage's type is known once its element is read; until then it may well be a number.
      OverlayPieceKind.Value => OverlayValueCatalog.Get(piece.Value).IsNumeric
        || OverlayValueCatalog.Get(piece.Value).IsStorage,
      OverlayPieceKind.Function => OverlayFunctions.Of(piece) is { } f
        && (f.Gives == OverlayValueType.Number || f.FollowsPlace),
      OverlayPieceKind.Group => true,
      _ => false,
    };

  // ---- Reading aloud ----

  private static void DescribeInto(
    StringBuilder builder,
    OverlayVariable variable,
    Func<OverlayValueDefinition, string> name,
    OverlayVariableWords words,
    int depth
  )
  {
    for (int i = 0; i < variable.Count; i++)
    {
      if (builder.Length > 0 && builder[builder.Length - 1] != '(')
        builder.Append(' ');
      OverlayPiece piece = variable[i];
      switch (piece.Kind)
      {
        case OverlayPieceKind.Number:
          builder.Append(piece.Text.Replace('-', '−'));
          break;
        case OverlayPieceKind.Text:
        case OverlayPieceKind.Image:
        case OverlayPieceKind.Font:
          builder.Append('“').Append(piece.Text).Append('”');
          break;
        case OverlayPieceKind.Color:
          builder.Append(piece.Text);
          break;
        case OverlayPieceKind.Bool:
          builder.Append(piece.Bool ? words.Yes : words.No);
          break;
        case OverlayPieceKind.Compare:
          builder.Append(words.Sign(piece.Op));
          break;
        case OverlayPieceKind.Operator:
          builder.Append(OverlayVariable.Symbol(piece.Op));
          break;
        case OverlayPieceKind.Point:
          builder.Append(words.Point(piece.Point));
          break;
        case OverlayPieceKind.Value:
          builder.Append(name(OverlayValueCatalog.Get(piece.Value)));
          break;
        case OverlayPieceKind.Function when depth < MaxDepth:
          DescribeFunction(builder, piece, name, words, depth);
          break;
        case OverlayPieceKind.Group when depth < MaxDepth:
          builder.Append('(');
          DescribeInto(builder, piece.Slots[0], name, words, depth + 1);
          builder.Append(')');
          break;
        case OverlayPieceKind.Time:
        case OverlayPieceKind.Key:
          builder.Append(piece.Text);
          break;
      }
    }
  }

  // A comparison reads as written, a condition as "if … then … otherwise …", anything else by its name and slots.
  private static void DescribeFunction(
    StringBuilder builder,
    OverlayPiece piece,
    Func<OverlayValueDefinition, string> name,
    OverlayVariableWords words,
    int depth
  )
  {
    OverlayFunction function = OverlayFunctions.Of(piece);
    if (function == null)
      return;
    if (function.Key == OverlayFunctions.Comparison)
    {
      for (int s = 0; s < piece.Slots.Length; s++)
        DescribeInto(builder, piece.Slots[s], name, words, depth + 1);
      return;
    }
    if (OverlayFunctions.IsList(piece))
    {
      for (int s = 0; s < piece.Slots.Length; s++)
      {
        if (s > 0)
          builder.Append(" ").Append(function.Key == OverlayFunctions.All ? words.And : words.Or);
        DescribeInto(builder, piece.Slots[s], name, words, depth + 1);
      }
      return;
    }
    if (function.Key == OverlayFunctions.If && piece.Slots.Length == 5)
    {
      builder.Append(words.ConditionStart).Append(" (");
      for (int s = OverlayFunctions.Left; s <= OverlayFunctions.Right; s++)
        DescribeInto(builder, piece.Slots[s], name, words, depth + 1);
      builder.Append(' ').Append(words.Then);
      DescribeInto(builder, piece.Slots[OverlayFunctions.Then], name, words, depth + 1);
      if (!piece.Slots[OverlayFunctions.Otherwise].IsEmpty)
      {
        builder.Append(' ').Append(words.Otherwise);
        DescribeInto(builder, piece.Slots[OverlayFunctions.Otherwise], name, words, depth + 1);
      }
      builder.Append(')');
      return;
    }
    builder.Append(words.Function(function)).Append('(');
    for (int s = 0; s < piece.Slots.Length; s++)
    {
      if (s > 0)
        builder.Append(',');
      DescribeInto(builder, piece.Slots[s], name, words, depth + 1);
    }
    builder.Append(')');
  }
}
