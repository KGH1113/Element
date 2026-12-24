using System;
using System.Collections.Generic;
using System.Text;
using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Text;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Dock.Line;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// A function's slots as the dock shows them. Picked, the function is its
/// own input method, drawn the way that function reads best (a condition as
/// a fork, a range as two bars, a mix as a color bar). A slot clicked is
/// gone into, where the dock's line and input method are that slot's; the
/// function then stays over them, folded into a strip with the slot gone
/// into lit (<see cref="In"/>). When finishing is refused, the slot in the
/// way is outlined and the whole shakes. What the values read now moves
/// bars and knobs, never which way a condition looks.
/// </summary>
internal sealed class FunctionFormViewModel : ViewModel
{
  /// <summary>The most slots a function has: steps with all their bounds.</summary>
  public const int MostSlots = 32;

  private static readonly FieldChip[] Nothing = Array.Empty<FieldChip>();
  private readonly FunctionSlotViewModel[] _all = new FunctionSlotViewModel[MostSlots];
  private readonly Action<string> _setFunction;
  private readonly Action<int, double> _setSlot;

  /// <summary>The most whole digits digits' number offers, padding zeros among them.</summary>
  public const int MostWholeShown = 8;
  private readonly StringBuilder _words = new(64);

  /// <param name="enter">Goes into one of the function's slots.</param>
  /// <param name="leave">Back out of the slot the dock is in, to this function; folded only.</param>
  /// <param name="setFunction">The function becomes another of its family.</param>
  /// <param name="grow">One more of what repeats in it.</param>
  /// <param name="shrink">The group of repeating slots a slot is in goes.</param>
  /// <param name="enterInner">Goes into a slot, then into a slot of the comparison it holds.</param>
  /// <param name="setSlot">A slot holds a number now: digits' decimals or whole digits, pressed on its number.</param>
  public FunctionFormViewModel(
    Action<int> enter,
    Action leave = null,
    Action<string> setFunction = null,
    Action grow = null,
    Action<int> shrink = null,
    Action<int, int> enterInner = null,
    Action<int, double> setSlot = null
  )
  {
    _setFunction = setFunction;
    _setSlot = setSlot;
    Whole = new DigitGlyphViewModel[MostWholeShown];
    for (int place = 0; place < Whole.Length; place++)
      Whole[place] = Own(new DigitGlyphViewModel("Digit whole " + (place + 1), Press));
    Point = Own(new DigitGlyphViewModel("Digit point", Press));
    Decimals = new DigitGlyphViewModel[OverlayFunctions.MostDecimals];
    for (int place = 0; place < Decimals.Length; place++)
      Decimals[place] = Own(new DigitGlyphViewModel("Digit decimal " + (place + 1), Press));
    Leave = Command(() => leave?.Invoke());
    Grow = Command(() => grow?.Invoke());
    for (int slot = 0; slot < MostSlots; slot++)
      _all[slot] = Own(new FunctionSlotViewModel(slot, enter, shrink, enterInner) { Form = this });
  }

  /// <summary>
  /// Where its slots are matched with the same slots in the function's other
  /// shapes (whole, opened up around a slot, folded into a strip), so each
  /// moves from one into the other; null where nothing moves, as on a card in the list.
  /// </summary>
  public FunctionMotion Shapes { get; set; }

  private readonly Dictionary<string, Command> _become = new();

  // The command that turns the function into <paramref name="key"/>: made once for each.
  private Command BecomeCommand(string key)
  {
    if (!_become.TryGetValue(key, out Command command))
      _become[key] = command = Command(() => _setFunction?.Invoke(key));
    return command;
  }

  /// <summary>The function shown, by its key.</summary>
  public readonly State<string> Key = new("");

  /// <summary>Its slots, in order.</summary>
  public readonly State<FunctionSlotViewModel[]> Slots = new(Array.Empty<FunctionSlotViewModel>());

  /// <summary>Slot <paramref name="slot"/>; one that isn't there yet reads empty.</summary>
  public FunctionSlotViewModel Slot(int slot) => _all[Index(slot)];

  [Pure]
  internal static int Index(int slot) => Math.Max(0, Math.Min(MostSlots - 1, slot));

  /// <summary>What it gives where it sits.</summary>
  public readonly State<OverlayValueType> Gives = new(OverlayValueType.Any);

  /// <summary>Outlines slot <paramref name="slot"/> as the one the dock is in while the function stays whole; -1 for none.</summary>
  public void Pick(int slot)
  {
    for (int i = 0; i < MostSlots; i++)
      _all[i].Picked.Value = i == slot;
  }

  /// <summary>Which slot the dock is in, while this function is folded over it; -1 while it isn't.</summary>
  public readonly State<int> In = new(-1);

  /// <summary>Back out of that slot: the function unfolds.</summary>
  public Command Leave { get; }

  /// <summary>One more of what repeats in it: a number, a color, a row, a step, an answer.</summary>
  public Command Grow { get; }

  /// <summary>Another of what repeats can still be added.</summary>
  public readonly State<bool> CanGrow = new(false);

  /// <summary>The functions of its family, for the keys that turn it into another: smallest or largest.</summary>
  public readonly State<FamilyKey[]> Family = new(Array.Empty<FamilyKey>());

  /// <summary>Shakes it when finishing is refused.</summary>
  public readonly RefusalShake Shake = new();

  // ---- What the values read now, for bars and knobs ----

  /// <summary>Where the value stands between the ends of a range or a clamp, 0–1; NaN while unknown.</summary>
  public readonly State<float> Knob = new(float.NaN);

  /// <summary>A mix's colors, in order, and where its amount stands, 0–1.</summary>
  public readonly State<UiColor[]> Colors = new(Array.Empty<UiColor>());

  /// <summary>A mix's bar, drawn as so many even pieces mixed the way the function mixes.</summary>
  public readonly State<MixPiece[]> Strip = new(Array.Empty<MixPiece>());

  /// <summary>An adjusted color's saturation and brightness, as far along their bars as they stand (0–1); NaN while unknown.</summary>
  public readonly State<float> Saturation = new(float.NaN);

  public readonly State<float> Brightness = new(float.NaN);

  /// <summary>How many pieces a mix's bar is drawn in.</summary>
  public const int StripPieces = 48;

  public readonly State<float> Marker = new(float.NaN);

  /// <summary>An adjusted color before and after; what a mix or a condition of colors gives now.</summary>
  public readonly State<UiColor> From = new(Color.white);

  public readonly State<UiColor> To = new(Color.white);

  /// <summary>What a function of words writes now, solid, and after it what is faint (a cut's rest, a number's padding before it).</summary>
  public readonly State<string> Solid = new("");

  /// <summary>시각 쓰기: the hours, minutes and seconds it writes now; "--" each while unknown.</summary>
  public readonly State<string[]> Clock = new(new[] { "--", "--", "--" });

  /// <summary>포함 and 개수: the items of the list in their first slot now, the one 포함 finds lit.</summary>
  public readonly State<ListedItem[]> Listed = new(Array.Empty<ListedItem>());

  /// <summary>포함: 1 when the list holds the value, 0 when it doesn't, -1 while unknown.</summary>
  public readonly State<int> Holds = new(-1);

  /// <summary>방금 바뀜: moments going by, for the lamp and the strip of moments it shows.</summary>
  public readonly Timeline Moments = Timeline.Periodic(.15f);

  /// <summary>
  /// Opened up around a slot's input method: which input method that is, as a
  /// number, so the function is laid out again for one of another height.
  /// </summary>
  public readonly State<int> Opening = new(-1);

  /// <summary>The player asked for less motion: 방금 바뀜's moments stand still.</summary>
  public readonly State<bool> Still = new(false);

  public readonly State<string> Faint = new("");

  /// <summary>The faint part leads (a number's zeros) rather than follows (what a cut drops).</summary>
  public readonly State<bool> FaintFirst = new(false);

  /// <summary>It gives a number that can be calculated with where it sits: the keypad's operators stand under it.</summary>
  public readonly State<bool> Calculates = new(false);

  /// <summary>How many places a remainder goes round, for its ring; 0 for none drawn.</summary>
  public readonly State<int> Ring = new(0);

  /// <summary>Digits' whole places, the ones first: a padding zero is pressed to pad that far, a digit to pad none.</summary>
  public readonly DigitGlyphViewModel[] Whole;

  /// <summary>How much smaller digits' places are drawn so all of them offered fit their card: 1 when they fit.</summary>
  public readonly State<float> PlacesScale = new(1);

  // About how wide one of digits' places is drawn, at the size its card writes them.
  private const float PlacePitch = 27,
    PlacesRoom = KeypadView.Width - 28;

  /// <summary>Digits' point: pressed, the number is written whole.</summary>
  public readonly DigitGlyphViewModel Point;

  /// <summary>Digits' decimal places: pressed, the number is written to that one.</summary>
  public readonly DigitGlyphViewModel[] Decimals;

  /// <summary>Which of its family the function is: round, down or up for digits. Set, it becomes that one.</summary>
  public int FamilyIndex
  {
    [Pure]
    get
    {
      FamilyKey[] family = Family.Value;
      for (int i = 0; i < family.Length; i++)
        if (family[i].Key == Key.Value)
          return i;
      return 0;
    }
    set
    {
      FamilyKey[] family = Family.Value;
      if (value >= 0 && value < family.Length && family[value].Key != Key.Value)
        _setFunction?.Invoke(family[value].Key);
    }
  }

  // A place of digits' number pressed: the slot it stands for takes its count.
  private void Press(DigitGlyphViewModel glyph)
  {
    if (glyph.Slot >= 0 && glyph.Shown.Value)
      _setSlot?.Invoke(glyph.Slot, glyph.Number);
  }

  /// <summary>
  /// Shows <paramref name="function"/>, which gives <paramref name="gives"/>
  /// where it sits. <paramref name="problem"/> is what keeps the field from
  /// being finished, shown on its slot while <paramref name="alarmed"/>.
  /// What the values read (<paramref name="samples"/>) moves the bars.
  /// </summary>
  public void Show(
    OverlayPiece function,
    OverlayValueType gives,
    OverlayTypeProblem problem,
    bool alarmed,
    IOverlayNumberSource samples,
    Color highlight,
    bool canGrow,
    bool canShrink,
    bool calculates = false
  )
  {
    OverlayFunction definition = OverlayFunctions.Of(function);
    if (definition == null)
      return;
    Calculates.Value = calculates;
    Key.Value = definition.Key;
    Gives.Value = definition.FollowsPlace ? gives : definition.Gives;
    CanGrow.Value = canGrow;
    ShowFamily(definition);
    int count = Math.Min(MostSlots, function.Slots.Length);
    FunctionSlotViewModel[] shown = Slots.Value;
    if (shown.Length != count)
    {
      shown = new FunctionSlotViewModel[count];
      for (int i = 0; i < count; i++)
        shown[i] = _all[i];
      Slots.Value = shown;
    }
    for (int slot = 0; slot < count; slot++)
    {
      FunctionSlotViewModel row = _all[slot];
      row.Identity.Value = new SlotIdentity(function, slot);
      OverlayVariable held = function.Slots[slot];
      OverlayFunctionSlot spec = definition.SlotAt(slot);
      OverlayValueType type = OverlayVariableTypes.SlotType(function, slot, Gives.Value);
      row.Name.Value = spec == null ? "" : T.SlotById(spec.Id);
      row.Type.Value = type;
      OverlayPiece only = held.Count == 1 ? held[0] : null;
      row.Nested.Value = OverlayFunctions.Of(only)?.FollowsPlace == true;
      row.LeadFunction.Value = held.Count > 0 && held[0].Kind == OverlayPieceKind.Function;
      row.Lead.Value = held.IsEmpty || row.Nested.Value ? type : OverlayVariableTypes.TypeOf(held[0]);
      row.Sign.Value = only?.Kind == OverlayPieceKind.Compare ? only.Op : '\0';
      row.Removable.Value = canShrink && definition.GroupStart(slot) >= 0;
      row.Number.Value = samples != null && held.TryNumber(samples, out double number, out _) ? number : double.NaN;
      // Digits' commas are a place a value goes, drawn as its pill like the value above.
      if (definition.Family == OverlayFunctions.Round && slot == OverlayFunctions.DigitsCommas)
        ShowPills(row, held, type, 2);
      else
        ShowHeld(row, held, type);
      ShowComparison(row, only);
      row.Bad.Value =
        alarmed
        && problem != null
        && (problem.Owner == function && problem.Slot == slot || only != null && problem.Owner == only);
    }
    ShowLive(definition, function, samples, highlight);
  }

  private void ShowFamily(OverlayFunction definition)
  {
    FamilyKey[] shown = Family.Value;
    foreach (FamilyKey key in shown)
      if (key.Key == definition.Key)
        return;
    List<OverlayFunction> family = OverlayFunctions.Family(definition.Family);
    FamilyKey[] keys = new FamilyKey[family.Count < 2 ? 0 : family.Count];
    for (int i = 0; i < keys.Length; i++)
      keys[i] = new FamilyKey(family[i].Key, FunctionNames.Name(family[i]), BecomeCommand(family[i].Key));
    Family.Value = keys;
  }

  // What the values read now: where knobs stand, what colors come out, what words are written.
  private void ShowLive(
    OverlayFunction definition,
    OverlayPiece function,
    IOverlayNumberSource samples,
    Color highlight
  )
  {
    OverlayRgba light = new(highlight.r, highlight.g, highlight.b, 1);
    double Number(int slot) => slot < function.Slots.Length ? _all[slot].Number.Value : double.NaN;
    switch (definition.Key)
    {
      case OverlayFunctions.Map:
        Knob.Value = Fraction(Number(0), Number(1), Number(2));
        break;
      case OverlayFunctions.Mix:
      {
        UiColor[] colors = new UiColor[Math.Max(0, function.Slots.Length - 1)];
        for (int i = 0; i < colors.Length; i++)
          colors[i] = Rgba(function.Slots[i + 1], samples, light);
        Colors.Value = colors;
        Strip.Value = Pieces(colors);
        double amount = Number(0);
        Marker.Value = double.IsNaN(amount) ? float.NaN : Mathf.Clamp01((float)amount / 100);
        To.Value = Rgba(new OverlayVariable(function), samples, light);
        break;
      }
      case OverlayFunctions.Tone:
        From.Value = Rgba(function.Slots[0], samples, light);
        To.Value = Rgba(new OverlayVariable(function), samples, light);
        Saturation.Value = Along(Number(2), 200);
        Brightness.Value = Along(Number(3), 200);
        break;
      case OverlayFunctions.Mod:
      {
        double divisor = Number(1);
        Ring.Value =
          !double.IsNaN(divisor) && divisor >= 2 && divisor <= 12 && Math.Abs(divisor - Math.Round(divisor)) < 1e-9
            ? (int)Math.Round(divisor)
            : 0;
        break;
      }
      case OverlayFunctions.Round:
      case OverlayFunctions.Floor:
      case OverlayFunctions.Ceil:
        ShowDigits(function, samples);
        break;
      case OverlayFunctions.Cut:
        ShowWords(function, samples, function.Slots[0]);
        break;
      case OverlayFunctions.TimeText:
      {
        System.Text.StringBuilder written = new();
        Solid.Value = OverlayVariableEvaluator.TryAppendText(written, new OverlayVariable(function), samples)
          ? written.ToString()
          : "";
        string[] parts = Solid.Value.Split(':');
        Clock.Value = parts.Length == 3 ? parts : new[] { "--", "--", "--" };
        break;
      }
      case OverlayFunctions.Has:
        Holds.Value = OverlayVariableEvaluator.TryBool(new OverlayVariable(function), samples, out bool holds)
          ? (holds ? 1 : 0)
          : -1;
        ShowListed(function, samples, true);
        break;
      case OverlayFunctions.Count:
        Solid.Value = OverlayVariableEvaluator.TryNumber(
          new OverlayVariable(function),
          samples,
          out double count,
          out _
        )
          ? OverlayVariable.NumberText(count)
          : "";
        ShowListed(function, samples, false);
        break;
      case OverlayFunctions.Changed:
      case OverlayFunctions.Previous:
      {
        // What the watched value reads now; the editor's examples don't change, so it was that too.
        System.Text.StringBuilder reading = new();
        Solid.Value =
          function.Slots.Length > 0 && OverlayVariableEvaluator.TryAppendText(reading, function.Slots[0], samples)
            ? reading.ToString()
            : "";
        break;
      }
    }
  }

  // The items of the list in the first slot as a text writes each; with 포함, the ones that are the value it looks for.
  private void ShowListed(OverlayPiece function, IOverlayNumberSource samples, bool find)
  {
    OverlayDatum list = new(),
      sought = new();
    if (
      function.Slots.Length == 0
      || !OverlayVariableEvaluator.TryDatum(function.Slots[0], samples, list)
      || list.Type != OverlayValueType.List
    )
    {
      Listed.Value = Array.Empty<ListedItem>();
      return;
    }
    bool looks =
      find && function.Slots.Length > 1 && OverlayVariableEvaluator.TryDatum(function.Slots[1], samples, sought);
    ListedItem[] items = new ListedItem[list.Count];
    for (int i = 0; i < items.Length; i++)
    {
      _words.Clear();
      Overlay.Values.OverlayStorages.Show(_words, list.Item(i));
      items[i] = new ListedItem(i, _words.ToString(), looks && list.ItemIs(i, sought));
    }
    Listed.Value = items;
  }

  // How far along a bar to <paramref name="most"/> a number stands, 0–1; NaN while unknown.
  private static float Along(double value, double most) =>
    double.IsNaN(value) ? float.NaN : Mathf.Clamp01((float)(value / most));

  // A mix's colors as even pieces of its bar, mixed in Oklab between the two around each.
  private static MixPiece[] Pieces(UiColor[] colors)
  {
    // While a color isn't known (an empty slot), the bar stays an empty track rather than look picked white.
    bool known = colors.Length >= 2;
    foreach (UiColor color in colors)
      known &= color.Literal.a >= 1;
    MixPiece[] pieces = new MixPiece[colors.Length < 2 ? 0 : StripPieces];
    for (int i = 0; i < pieces.Length; i++)
    {
      if (!known)
      {
        pieces[i] = new MixPiece(i, new Color(1, 1, 1, 0));
        continue;
      }
      float at = (i + .5f) / pieces.Length * (colors.Length - 1);
      int from = Math.Min(colors.Length - 2, (int)Math.Floor(at));
      Color a = colors[from].Literal,
        b = colors[from + 1].Literal;
      OverlayRgba mixed = OverlayOklab.Mix(
        new OverlayRgba(a.r, a.g, a.b, 1),
        new OverlayRgba(b.r, b.g, b.b, 1),
        at - from
      );
      pieces[i] = new MixPiece(i, new Color(mixed.R, mixed.G, mixed.B, 1));
    }
    return pieces;
  }

  // Where <paramref name="value"/> stands from <paramref name="from"/> to <paramref name="to"/>, 0–1.
  private static float Fraction(double value, double from, double to)
  {
    if (double.IsNaN(value) || double.IsNaN(from) || double.IsNaN(to) || Math.Abs(to - from) < 1e-9)
      return float.NaN;
    return Mathf.Clamp01((float)((value - from) / (to - from)));
  }

  private static UiColor Rgba(OverlayVariable variable, IOverlayNumberSource samples, OverlayRgba highlight)
  {
    if (!OverlayVariableEvaluator.TryRgba(variable, samples, highlight, out OverlayRgba color))
      return new Color(1, 1, 1, .25f);
    return new Color(color.R, color.G, color.B, 1);
  }

  // Digits' number as it writes it, place by place: whole digits (padding zeros solid as far as it pads, two more
  // offered faint), the point, and the decimals (solid as far as it keeps, the rest of the value's own faint).
  private void ShowDigits(OverlayPiece function, IOverlayNumberSource samples)
  {
    double raw = 0;
    int decimals = 0,
      whole = 0;
    bool commas = false;
    double rounded = 0;
    bool known =
      samples != null
      && OverlayVariableEvaluator.TryFinest(function.Slots[OverlayFunctions.DigitsValue], samples, out raw)
      && OverlayVariableEvaluator.TryNumber(new OverlayVariable(function), samples, out rounded, out _)
      && OverlayVariableEvaluator.TryDigitsWriting(function, samples, out decimals, out whole, out commas);
    if (!known)
    {
      foreach (DigitGlyphViewModel glyph in Whole)
        Place(glyph, glyph == Whole[0] ? "—" : "", true, glyph == Whole[0], -1, 0);
      Place(Point, "", false, false, -1, 0);
      foreach (DigitGlyphViewModel glyph in Decimals)
        Place(glyph, "", false, false, -1, 0);
      PlacesScale.Value = 1;
      return;
    }
    _words.Clear();
    OverlayNumberWriting.Append(_words, rounded, decimals, true, 1, false);
    string written = _words.ToString();
    _words.Clear();
    OverlayNumberWriting.Append(_words, raw, OverlayFunctions.MostDecimals, true, 1, false);
    string fine = _words.ToString();
    bool negative = written.StartsWith("-", StringComparison.Ordinal);
    int point = written.IndexOf('.'),
      finePoint = fine.IndexOf('.');
    string digits = written.Substring(negative ? 1 : 0, (point < 0 ? written.Length : point) - (negative ? 1 : 0));
    int natural = digits.Length,
      length = Math.Min(MostWholeShown, Math.Max(natural, whole)),
      offered = Math.Min(MostWholeShown, length + 2);
    for (int place = 1; place <= MostWholeShown; place++)
    {
      bool solid = place <= length;
      string text = (place <= natural ? digits[natural - place] : '0').ToString();
      if (commas && solid && place > 1 && (place - 1) % 3 == 0)
        text += ",";
      if (negative && place == length)
        text = "−" + text;
      // A digit of its own pads nothing; a zero in front pads to its place.
      Place(
        Whole[place - 1],
        text,
        solid,
        place <= offered,
        OverlayFunctions.DigitsWhole,
        place <= natural ? 0 : place
      );
    }
    Place(Point, ".", decimals > 0, true, OverlayFunctions.DigitsDecimals, 0);
    // The places offered: as many whole as offered, the point and every decimal; drawn smaller if they don't fit.
    int places = offered + 1 + Decimals.Length;
    PlacesScale.Value = Mathf.Min(1, PlacesRoom / (places * PlacePitch));
    for (int place = 1; place <= Decimals.Length; place++)
    {
      bool solid = place <= decimals;
      char shown =
        solid && point >= 0 && point + place < written.Length ? written[point + place]
        : finePoint >= 0 && finePoint + place < fine.Length ? fine[finePoint + place]
        : '0';
      Place(Decimals[place - 1], shown.ToString(), solid, true, OverlayFunctions.DigitsDecimals, place);
    }
  }

  private static void Place(DigitGlyphViewModel glyph, string text, bool solid, bool shown, int slot, double number)
  {
    glyph.Text.Value = text;
    glyph.Solid.Value = solid;
    glyph.Shown.Value = shown;
    glyph.Slot = slot;
    glyph.Number = number;
    if (!shown)
      glyph.Hot.Value = false;
  }

  // What a function of words writes now. A cut shows what it drops, faint.
  private void ShowWords(OverlayPiece function, IOverlayNumberSource samples, OverlayVariable whole)
  {
    _words.Clear();
    OverlayVariable self = new(function);
    if (!OverlayVariableEvaluator.TryAppendText(_words, self, samples))
    {
      Solid.Value = "";
      Faint.Value = "";
      return;
    }
    string written = _words.ToString();
    FaintFirst.Value = false;
    Faint.Value = "";
    if (whole != null)
    {
      _words.Clear();
      if (OverlayVariableEvaluator.TryAppendText(_words, whole, samples))
      {
        string all = _words.ToString();
        string kept = written.EndsWith("…", StringComparison.Ordinal)
          ? written.Substring(0, written.Length - 1)
          : written;
        Solid.Value = kept;
        Faint.Value = all.Length > kept.Length ? all.Substring(kept.Length) : "";
        return;
      }
    }
    Solid.Value = written;
  }

  // An answer or a slot that is one thing typed or picked by hand shows as that thing, large; anything else as pills.
  private static void ShowHeld(FunctionSlotViewModel row, OverlayVariable held, OverlayValueType type)
  {
    OverlayPiece only = held.Count == 1 ? held[0] : null;
    OverlayVariableWords words = FormulaWords.Current;
    switch (only?.Kind)
    {
      case OverlayPieceKind.Color:
        ShowColor(row, OverlayTextComposer.ParseHex(only.Text), only.Text);
        return;
      case OverlayPieceKind.Value when only.IsHighlightColor:
        ShowColor(row, UiPalette.Accent, LineViewModel.Label(only));
        return;
      case OverlayPieceKind.Number:
        ShowBig(row, only.Text.Replace('-', '−'), 30);
        return;
      case OverlayPieceKind.Text when only.Text.Length > 0 && only.Text.Length <= 3:
        ShowBig(row, only.Text, 30);
        return;
      case OverlayPieceKind.Compare:
        ShowBig(row, FunctionNames.Sign(only.Op), 30);
        return;
      case OverlayPieceKind.Bool:
        ShowBig(row, only.Bool ? words.Yes : words.No, 24);
        return;
      case OverlayPieceKind.Point:
        ShowBig(row, words.Point(only.Point), 19);
        return;
      default:
        ShowPills(row, held, type, 2);
        return;
    }
  }

  // A row that holds one comparison shows what it compares, its sign and what it compares with.
  private static void ShowComparison(FunctionSlotViewModel row, OverlayPiece only)
  {
    bool comparison = OverlayFunctions.Is(only, OverlayFunctions.Comparison) && only.Slots.Length == 3;
    row.IsComparison.Value = comparison;
    if (!comparison)
      return;
    OverlayVariable left = only.Slots[OverlayFunctions.Left],
      sign = only.Slots[OverlayFunctions.Sign],
      right = only.Slots[OverlayFunctions.Right];
    row.LeftBrief.Value = Brief(left);
    row.LeftType.Value = left.IsEmpty ? OverlayValueType.Comparable : OverlayVariableTypes.TypeOf(left);
    row.LeftFunction.Value = left.Count > 0 && left[0].Kind == OverlayPieceKind.Function;
    row.RightBrief.Value = Brief(right);
    OverlayValueType rightType = OverlayVariableTypes.SlotType(only, OverlayFunctions.Right, OverlayValueType.Bool);
    row.RightType.Value = right.IsEmpty ? rightType : OverlayVariableTypes.TypeOf(right);
    row.RightFunction.Value = right.Count > 0 && right[0].Kind == OverlayPieceKind.Function;
    row.Sign.Value = sign.Count == 1 && sign[0].Kind == OverlayPieceKind.Compare ? sign[0].Op : '\0';
  }

  // A variable in a word or two, as a row of a list has room for.
  private static string Brief(OverlayVariable variable)
  {
    if (variable.IsEmpty)
      return "";
    FieldChip[] chips = FieldChips.Of(variable, OverlayValueType.Any, 1);
    return chips.Length == 0 ? "" : chips[0].Label + (variable.Count > 1 ? "…" : "");
  }

  private static void ShowColor(FunctionSlotViewModel row, Color color, string caption)
  {
    color.a = 1;
    row.Swatch.Value = color;
    row.Caption.Value = caption;
    row.Brief.Value = caption;
    row.Look.Value = SlotLook.Color;
  }

  private static void ShowBig(FunctionSlotViewModel row, string text, float size)
  {
    row.Big.Value = text;
    row.BigSize.Value = size;
    row.Brief.Value = text;
    row.LeadBlank.Value = false;
    row.Look.Value = SlotLook.Big;
  }

  private static void ShowPills(FunctionSlotViewModel row, OverlayVariable held, OverlayValueType type, int most)
  {
    FieldChip[] chips = held.IsEmpty ? Nothing : FieldChips.Of(held, type, most);
    row.Chips.Value = chips;
    row.Brief.Value = chips.Length == 0 ? "" : chips[0].Label + (held.Count > 1 ? "…" : "");
    row.LeadBlank.Value = chips.Length > 0 && chips[0].Blank;
    row.Look.Value = held.IsEmpty ? SlotLook.Empty : SlotLook.Chips;
  }

  protected override void OnDisposed()
  {
    Shake.Dispose();
    Moments.Dispose();
  }
}
