using System.Collections.Generic;
using Element.Domain.Overlay.Functions;
using Element.Presentation.OverlayEditor.Parts.Field;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using UnityEngine;
using static Element.Presentation.OverlayEditor.Parts.Dock.Functions.FunctionParts;
using static ElementUI.UI;
using Font = ElementUI.Font;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// Each function's own layout as rows drawn low, in the order its input
/// method has them: a condition's question over its fork over its two
/// answers, a range's two bars around its value, a mix's colors over its
/// amount. The slot the dock is in is outlined; its input method opens
/// under the row that holds it (<see cref="FunctionMorphView"/>).
/// </summary>
internal static class FunctionMorphBands
{
  public static MorphBand[] Of(FunctionFormViewModel vm) =>
    vm.Key.Value switch
    {
      OverlayFunctions.If => Condition(vm),
      OverlayFunctions.All or OverlayFunctions.Any => List(vm),
      OverlayFunctions.Comparison => Comparison(vm),
      OverlayFunctions.Map => Map(vm),
      OverlayFunctions.Round or OverlayFunctions.Floor or OverlayFunctions.Ceil => Digits(vm),
      OverlayFunctions.Mod => Remainder(vm),
      OverlayFunctions.Mix => Mix(vm),
      OverlayFunctions.Tone => Tone(vm),
      OverlayFunctions.Cut => Cut(vm),
      OverlayFunctions.Steps => Steps(vm),
      OverlayFunctions.TimeText => TimeText(vm),
      OverlayFunctions.Has => Has(vm),
      OverlayFunctions.Count => Count(vm),
      OverlayFunctions.Changed => Changed(vm),
      OverlayFunctions.Previous => Previous(vm),
      OverlayFunctions.Items => Items(vm),
      _ => Every(vm),
    };

  // ---- 조건: [left] [sign] [right] over its fork over 이면 · 아니면 ----

  private static MorphBand[] Condition(FunctionFormViewModel vm) =>
    new[]
    {
      Comparison(vm)[0],
      new MorphBand(ConditionView.FlatFork, ConditionView.Fork(vm, ConditionView.FlatFork)),
      new MorphBand(
        50,
        HStack(
          spacing: Gap,
          Named(vm, OverlayFunctions.Then, 50, (Width - Gap) / 2),
          Named(vm, OverlayFunctions.Otherwise, 50, (Width - Gap) / 2)
        ),
        OverlayFunctions.Then,
        OverlayFunctions.Otherwise
      ),
    };

  // ---- 모두 맞을 때 / 하나라도 맞을 때: its two keys over a row for each comparison ----

  private static MorphBand[] List(FunctionFormViewModel vm)
  {
    int count = vm.Slots.Value.Length;
    float row = count > 3 ? 28 : 34;
    List<MorphBand> bands = new() { new MorphBand(34, Family(vm)) };
    for (int i = 0; i < count; i++)
      bands.Add(new MorphBand(row, Slot(vm, i, row, Width), i));
    return bands.ToArray();
  }

  // ---- 비교: [what] [sign] [with what] ----

  private static MorphBand[] Comparison(FunctionFormViewModel vm)
  {
    FunctionSlotViewModel sign = vm.Slot(OverlayFunctions.Sign);
    const float Sign = 36;
    View key = Ringed(
      vm,
      Button(
          Switch(
              () => sign.Sign.Value,
              shown =>
                shown == '~'
                  ? Text(T.Sign.Has).Font(Font.Caption.Sized(11)).Foreground(Accent).LineLimit(1)
                  : Image(ElementIcons.Of(ConditionView.IconOf(shown)), 18).Foreground(shown == '\0' ? Muted : Accent)
            )
            .Frame(width: Sign, height: Sign),
          () => sign.Enter,
          ButtonStyle.Plain
        )
        .ButtonStyle(new ButtonSurfaceStyle(FieldLook.Chip, Sign / 2))
        .Named("Function slot 1")
        .Matched(sign)
        .Frame(width: Sign, height: Sign),
      OverlayFunctions.Sign,
      Sign / 2
    );
    float side = (Width - Sign - 2 * Gap) / 2;
    return new[]
    {
      new MorphBand(
        50,
        HStack(
          spacing: Gap,
          Named(vm, OverlayFunctions.Left, 50, side),
          key,
          Named(vm, OverlayFunctions.Right, 50, side)
        ),
        OverlayFunctions.Left,
        OverlayFunctions.Sign,
        OverlayFunctions.Right
      ),
    };
  }

  // ---- 범위 바꾸기: [from] bar [to], the value, ↓, [new from] bar [new to] ----

  private static MorphBand[] Map(FunctionFormViewModel vm)
  {
    const float BoxWidth = 52;
    float bar = Width - 2 * BoxWidth - 2 * Gap;
    UiColor lifted = UiPalette.Wash(UiPalette.EditorDim, .24f);
    return new[]
    {
      new MorphBand(
        30,
        HStack(
          spacing: Gap,
          SmallBox(vm, 1, BoxWidth),
          Bar(bar, vm.Knob, Track).MovingPart(vm, FunctionMotion.Bar(1)),
          SmallBox(vm, 2, BoxWidth)
        ),
        1,
        2
      ),
      new MorphBand(30, Pill(vm.Slot(0), 200, 30), 0),
      new MorphBand(
        12,
        Text("↓")
          .Font(Font.Caption.Sized(12))
          .Foreground(Muted)
          .Frame(height: 12)
          .MovingPart(vm, FunctionMotion.Direction)
      ),
      new MorphBand(
        30,
        HStack(
          spacing: Gap,
          SmallBox(vm, 3, BoxWidth),
          Bar(bar, vm.Knob, lifted).MovingPart(vm, FunctionMotion.Bar(3)),
          SmallBox(vm, 4, BoxWidth)
        ),
        3,
        4
      ),
    };
  }

  // ---- 자릿수: the value, the number it writes, the commas ----

  private static MorphBand[] Digits(FunctionFormViewModel vm) =>
    new[]
    {
      new MorphBand(34, Slot(vm, OverlayFunctions.DigitsValue, 34, Width), OverlayFunctions.DigitsValue),
      new MorphBand(40, RoundView.Number(vm, 40, 24), OverlayFunctions.DigitsDecimals, OverlayFunctions.DigitsWhole),
      new MorphBand(34, Slot(vm, OverlayFunctions.DigitsCommas, 34, Width), OverlayFunctions.DigitsCommas),
    };

  // ---- 나머지: [value] ÷ [by], the remainders round their ring ----

  private static MorphBand[] Remainder(FunctionFormViewModel vm) =>
    new[]
    {
      new MorphBand(
        44,
        HStack(
          spacing: Gap,
          Ringed(vm, Card(vm.Slot(0), 44, 0, false, 160, 20), 0, Radius),
          Text("÷").Font(Font.Body.Sized(18)).Foreground(Muted),
          Ringed(vm, Card(vm.Slot(1), 44, 84, false, 70, 20), 1, Radius)
        ),
        0,
        1
      ),
      new MorphBand(
        48,
        Switch(() => vm.Ring.Value, count => ModView.Ring(count).ScaleEffect(.5f).Frame(width: 48, height: 48))
      ),
    };

  // ---- 섞기: its colors over the bar, the amount between 0 and 100 ----

  private static MorphBand[] Mix(FunctionFormViewModel vm)
  {
    int count = vm.Slots.Value.Length;
    int[] colors = new int[count - 1];
    for (int i = 0; i < colors.Length; i++)
      colors[i] = i + 1;
    return new[]
    {
      new MorphBand(MixView.ColorsHeight, MixView.Colors(vm, count), colors),
      new MorphBand(
        30,
        HStack(
          spacing: Gap,
          End("0", 36, 28).MovingPart(vm, FunctionMotion.Label(0)),
          Pill(vm.Slot(0), 180, 30).Frame(maxWidth: Width - 2 * 36 - 2 * Gap),
          End("100", 36, 28).MovingPart(vm, FunctionMotion.Label(1))
        ),
        0
      ),
    };
  }

  // ---- 색 조절: the color → what it becomes, then hue, saturation and brightness ----

  private static MorphBand[] Tone(FunctionFormViewModel vm)
  {
    const float NameWidth = 56,
      BoxWidth = 56;
    float bar = Width - NameWidth - BoxWidth - 2 * Gap;
    return new[]
    {
      new MorphBand(
        40,
        HStack(
          spacing: 12,
          Ringed(vm, Card(vm.Slot(0), 40, 150, false, 140, swatch: 18), 0, Radius),
          Text("→").Font(Font.Body.Sized(14)).Foreground(Muted).MovingPart(vm, FunctionMotion.Direction),
          RoundedRectangle(9)
            .Fill(() => vm.To.Value)
            .Overlay(RoundedRectangle(9).Stroke(SwatchEdge, FieldLook.Edge))
            .Named("Function result")
            .MovingPart(vm, FunctionMotion.Result)
            .Frame(width: 40, height: 40)
        ),
        0
      ),
      new MorphBand(26, ToneRow(vm, 1, ToneView.Hue(bar), NameWidth, BoxWidth), 1),
      new MorphBand(26, ToneRow(vm, 2, Bar(bar, vm.Saturation, Track), NameWidth, BoxWidth), 2),
      new MorphBand(26, ToneRow(vm, 3, Bar(bar, vm.Brightness, Track), NameWidth, BoxWidth), 3),
    };
  }

  private static View ToneRow(FunctionFormViewModel vm, int slot, View bar, float name, float box)
  {
    FunctionSlotViewModel row = vm.Slot(slot);
    return HStack(
      spacing: Gap,
      Text(() => row.Name.Value)
        .Font(Font.Caption.Sized(11))
        .Foreground(Muted)
        .LineLimit(1)
        .Frame(width: name, alignment: Alignment.Leading)
        .MovingPart(vm, FunctionMotion.Label(slot)),
      bar.MovingPart(vm, FunctionMotion.Bar(slot)),
      SmallBox(vm, slot, box, 24)
    );
  }

  // ---- 글자 자르기: what it writes, then the words and how long they may be ----

  private static MorphBand[] Cut(FunctionFormViewModel vm) =>
    new[]
    {
      new MorphBand(
        34,
        HStack(
            spacing: 2,
            Text(() => vm.Solid.Value).Font(Font.Body.Sized(15).Bolded()).LineLimit(1),
            Text(() => vm.Faint.Value).Font(Font.Body.Sized(15).Bolded()).Foreground(Faint).LineLimit(1),
            Spacer()
          )
          .Padding(new Insets(0, 12, 0, 12))
          .Frame(width: Width, height: 34)
          .Background(UiPalette.Wash(UiPalette.EditorDim, .04f), Radius)
          .MovingPart(vm, FunctionMotion.Preview)
      ),
      new MorphBand(46, HStack(spacing: Gap, Named(vm, 0, 46, Width - 96 - Gap), Named(vm, 1, 46, 96)), 0, 1),
    };

  // ---- 범위에 따라: the value, then the answers over their track with its bounds ----

  private static MorphBand[] Steps(FunctionFormViewModel vm)
  {
    int count = vm.Slots.Value.Length;
    int[] steps = new int[count - 1];
    for (int i = 0; i < steps.Length; i++)
      steps[i] = i + 1;
    return new[]
    {
      new MorphBand(30, Pill(vm.Slot(0), 200, 30), 0),
      new MorphBand(StepsView.StepsHeight(40), StepsView.Steps(vm, count, 40), steps),
    };
  }

  // ---- 시각 쓰기: the time, then its hours, minutes and seconds ----

  private static MorphBand[] TimeText(FunctionFormViewModel vm)
  {
    float box = (Width - 2 * 14) / 3;
    return new[]
    {
      new MorphBand(42, Named(vm, 0, 42, Width), 0),
      new MorphBand(
        40,
        HStack(
          spacing: 2,
          ClockPart(vm, 0, T.Clock.Hour, box),
          Colon(),
          ClockPart(vm, 1, T.Clock.Minute, box),
          Colon(),
          ClockPart(vm, 2, T.Clock.Second, box)
        )
      ),
    };

    static View Colon() => Text(":").Font(Font.Body.Sized(18).Bolded()).Foreground(Faint).LineLimit(1).Frame(width: 12);
  }

  private static View ClockPart(FunctionFormViewModel vm, int index, string unit, float width) =>
    HStack(
        spacing: 5,
        Text(() => vm.Clock.Value[index]).Font(Font.Body.Sized(20).Bolded()).LineLimit(1),
        Text(unit).Font(Font.Caption.Sized(11)).Foreground(Muted).LineLimit(1)
      )
      .Frame(width: width, height: 40)
      .Background(Fill, Radius);

  // ---- 포함: the list, its items with the found ones lit, then the value and ✓ or ✕ ----

  private static MorphBand[] Has(FunctionFormViewModel vm)
  {
    const float Answer = 42;
    return new[]
    {
      new MorphBand(40, Named(vm, 0, 40, Width), 0),
      new MorphBand(38, ListParts.Strip(vm, false).MovingPart(vm, FunctionMotion.Preview)),
      new MorphBand(
        42,
        HStack(
          spacing: 12,
          Named(vm, 1, 42, Width - Answer - 12),
          ZStack(
              If(
                () => vm.Holds.Value == 1,
                () => Image(ElementIcons.Of(UiIconKind.Check), 18).Foreground(UiPalette.Foreground)
              ),
              If(
                () => vm.Holds.Value == 0,
                () => Image(ElementIcons.Of(UiIconKind.Close), 15).Foreground(UiPalette.Foreground)
              )
            )
            .Frame(width: Answer, height: Answer)
            .Background(Circle().Fill(() => vm.Holds.Value == 1 ? Lit : FieldLook.Chip).Named("Holds answer"))
            .Overlay(Circle().Stroke(FunctionParts.Line, FieldLook.Edge).AllowsHitTesting(false))
            .MovingPart(vm, FunctionMotion.Result)
        ),
        1
      ),
    };
  }

  // ---- 개수: the list, its items numbered, how many ----

  private static MorphBand[] Count(FunctionFormViewModel vm) =>
    new[]
    {
      new MorphBand(40, Named(vm, 0, 40, Width), 0),
      new MorphBand(38, ListParts.Strip(vm, true).MovingPart(vm, FunctionMotion.Preview)),
      new MorphBand(
        28,
        HStack(
            spacing: 4,
            Text(() => vm.Solid.Value.Length > 0 ? vm.Solid.Value : "-")
              .Font(Font.Body.Sized(22).Bolded())
              .LineLimit(1)
              .Named("Count result"),
            Text(() => vm.Solid.Value == "1" ? T.Items.One : T.Items.Many)
              .Font(Font.Caption.Sized(12))
              .Foreground(Muted)
              .LineLimit(1)
          )
          .MovingPart(vm, FunctionMotion.Result)
      ),
    };

  // ---- 방금 바뀜: what it watches, then its lamp and the moments going by ----

  // ---- 이전 값: the value it watches over what that reads ----

  private static MorphBand[] Previous(FunctionFormViewModel vm) =>
    new[]
    {
      new MorphBand(40, Named(vm, 0, 40, Width), 0),
      new MorphBand(
        28,
        Text(() => vm.Solid.Value.Length > 0 ? vm.Solid.Value : "-")
          .Font(Font.Body.Sized(18).Bolded())
          .LineLimit(1)
          .MovingPart(vm, FunctionMotion.Result)
      ),
    };

  private static MorphBand[] Changed(FunctionFormViewModel vm)
  {
    const float Lamp = 34;
    UiColor accent = UiPalette.SoftAccent,
      cell = UiPalette.Wash(UiPalette.EditorDim, .1f),
      on = Color.Lerp(UiPalette.Wash(UiPalette.EditorDim, .12f), UiPalette.SoftAccent, .3f),
      ring = FunctionParts.Line;
    View[] cells = new View[ChangedView.Cells];
    for (int i = 0; i < cells.Length; i++)
    {
      int ago = cells.Length - 1 - i;
      cells[i] = RoundedRectangle(4)
        .Fill(() => ChangedView.Seen(vm.Still.Value ? 0 : vm.Moments.Tick, ago) ? accent : cell)
        .Frame(width: 13, height: 18);
    }
    return new[]
    {
      new MorphBand(40, Named(vm, 0, 40, Width), 0),
      new MorphBand(
        Lamp,
        HStack(
          spacing: 14,
          Spacer()
            .Frame(width: Lamp, height: Lamp)
            .Background(
              Circle()
                .Fill(() => ChangedView.Seen(vm.Still.Value ? 0 : vm.Moments.Tick, 0) ? on : FieldLook.Chip)
                .Named("Changed lamp")
            )
            .Overlay(
              Circle()
                .Stroke(() => ChangedView.Seen(vm.Still.Value ? 0 : vm.Moments.Tick, 0) ? accent : ring, 2)
                .AllowsHitTesting(false)
            )
            .MovingPart(vm, FunctionMotion.Result),
          HStack(spacing: 3, cells).MovingPart(vm, FunctionMotion.Preview)
        )
      ),
    };
  }

  // ---- 리스트: its items in [ ], numbered, a key to add one ----

  private static MorphBand[] Items(FunctionFormViewModel vm)
  {
    int count = vm.Slots.Value.Length;
    const float Tall = 32;
    View[] items = new View[count + 1];
    int[] slots = new int[count];
    for (int i = 0; i < count; i++)
    {
      items[i] = Ringed(vm, Item(vm.Slot(i), Tall, 120), i, 10);
      slots[i] = i;
    }
    items[count] = Add(vm, Tall, Tall);
    // Wider than a row, the items wrap: room for two rows then.
    float height = count > 4 ? 2 * Tall + 8 : Tall;
    return new[]
    {
      new MorphBand(
        height,
        HStack(
          spacing: 6,
          ListParts.Bracket("[").Named("List open"),
          Flow(8, items).Frame(maxWidth: Width - 56),
          ListParts.Bracket("]")
        ),
        slots
      ),
    };
  }

  // ---- Any other: its slots as one row of cards ----

  private static MorphBand[] Every(FunctionFormViewModel vm)
  {
    int count = vm.Slots.Value.Length;
    View[] cards = new View[count];
    int[] slots = new int[count];
    float each = count == 0 ? Width : (Width - Gap * (count - 1)) / count;
    for (int i = 0; i < count; i++)
    {
      cards[i] = Named(vm, i, 44, each);
      slots[i] = i;
    }
    return new[] { new MorphBand(44, HStack(spacing: Gap, cards), slots) };
  }

  // ---- Parts ----

  // A slot as a card with its name in the corner, outlined while the dock is in it.
  private static View Named(FunctionFormViewModel vm, int slot, float height, float width) =>
    Ringed(vm, Card(vm.Slot(slot), height, width, true, width - 24, height < 48 ? 16 : 18, 22), slot, Radius);

  // A slot as a card without its name: what it holds, in the middle.
  private static View Slot(FunctionFormViewModel vm, int slot, float height, float width) =>
    Ringed(vm, Card(vm.Slot(slot), height, width, false, width - 24, 16, 22), slot, Radius);

  private static View SmallBox(FunctionFormViewModel vm, int slot, float width, float height = 30) =>
    Ringed(vm, Box(vm.Slot(slot), width, height), slot, 9);
}
