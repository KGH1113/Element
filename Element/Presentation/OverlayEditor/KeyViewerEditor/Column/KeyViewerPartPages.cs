using Element.Configuration.KeyViewer;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using F = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerFaceFields;
using N = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerNotesFields;
using Page = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerColumnPage;
using Row = Element.Presentation.OverlayEditor.Parts.Inspector.InspectorRowStyle;
using Stack = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerKeyPages;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// The pages of a key's parts: the notes rising
/// from it and the count on it. With nothing picked, the whole viewer: its
/// notes, the room around its keys, and keys and stats to add.
/// </summary>
internal static class KeyViewerPartPages
{
  public static View Notes(KeyViewerColumnParts parts, bool ghost)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    string name = ghost ? "Ghost notes" : "Notes";
    return Stack
      .Stack(
        Picker(L("채우기", "Fill"), new[] { L("단색", "Solid"), L("그라디언트", "Gradient") }, Gradient(parts, ghost)),
        If(
          () => edit.Get(F.NoteGradient, ghost),
          () =>
            Stack.Stack(
              parts.ColorRow(L("위 색", "Top color"), F.NoteTop, ghost, name + " top"),
              parts.ColorRow(L("아래 색", "Bottom color"), F.NoteBottom, ghost, name + " bottom")
            ),
          () => parts.ColorRow(L("색", "Color"), F.NoteColor, ghost, name + " color")
        ),
        Slider(L("불투명도", "Opacity"), parts.Whole(F.NoteOpacity, ghost), 0, 100, 1),
        NumberField(L("너비", "Width"), parts.Bind(F.NoteWidth, ghost), 0, 1000),
        Slider(L("둥글기", "Corners"), parts.Bind(F.NoteRadius, ghost), 0, 30, 1),
        KeyViewerColumnParts.Heading(L("자리", "Place")),
        parts.Pictures(
          L("맞춤", "Align"),
          F.NoteAlignment,
          ghost,
          name + " align",
          (KeyViewerNoteAlignment.Left, UiIconKind.AlignLeft),
          (KeyViewerNoteAlignment.Center, UiIconKind.AlignCenter),
          (KeyViewerNoteAlignment.Right, UiIconKind.AlignRight)
        ),
        Toggle(L("키에서 시작", "Start at the key"), parts.Bind(F.NoteFitsKey, ghost)),
        NumberField(L("가로 이동", "Offset X"), parts.Bind(F.NoteOffsetX, ghost), -1000, 1000),
        NumberField(L("세로 이동", "Offset Y"), parts.Bind(F.NoteOffsetY, ghost), -1000, 1000),
        KeyViewerColumnParts.Heading(L("테두리", "Border")),
        parts.ColorRow(L("테두리 색", "Border color"), F.NoteBorderColor, ghost, name + " border"),
        Picker(
          L("면", "Sides"),
          new[] { L("전체", "All"), L("세로", "Sides"), L("가로", "Ends") },
          parts.Choice(F.NoteBorderSide, ghost)
        ),
        Slider(L("두께", "Width"), parts.Bind(F.NoteBorderWidth, ghost), 0, 10, 1),
        KeyViewerColumnParts.Heading(L("빛", "Glow")),
        Toggle(L("켜기", "On"), parts.Bind(F.GlowOn, ghost)),
        Stack
          .Stack(
            parts.ColorRow(L("색", "Color"), F.GlowColor, ghost, name + " glow"),
            Slider(L("크기", "Size"), parts.Bind(F.GlowSize, ghost), 0, 60, 1)
          )
          .Disabled(() => !edit.Get(F.GlowOn, ghost))
      )
      .Disabled(() => !edit.Get(F.NoteOn, ghost));
  }

  public static View Counter(KeyViewerColumnParts parts, bool ghost)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    string name = ghost ? "Ghost count" : "Count";
    View rows = Stack.Stack(
      Picker(
        L("자리", "Place"),
        new[] { L("안", "Inside"), L("밖", "Outside") },
        parts.Choice(F.CounterPlacement, ghost)
      ),
      parts.Pictures(
        L("방향", "Side"),
        F.CounterSide,
        ghost,
        name + " side",
        (KeyViewerCounterSide.Top, UiIconKind.Up),
        (KeyViewerCounterSide.Bottom, UiIconKind.Down),
        (KeyViewerCounterSide.Left, UiIconKind.Back),
        (KeyViewerCounterSide.Right, UiIconKind.Forward)
      ),
      Picker(
        L("정렬", "Alignment"),
        new[] { L("가운데", "Center"), L("양끝", "Spread") },
        parts.Choice(F.CounterArrangement, ghost)
      ),
      Slider(L("간격", "Gap"), parts.Bind(F.CounterGap, ghost), 0, 40, 1),
      KeyViewerColumnParts.Heading(L("글자", "Text")),
      parts.ColorPair(L("채우기", "Fill"), F.CounterIdleFill, F.CounterActiveFill, ghost, name + " fill"),
      parts.ColorPair(L("외곽선", "Outline"), F.CounterIdleStroke, F.CounterActiveStroke, ghost, name + " outline"),
      parts.FontRow(L("폰트", "Font"), F.CounterFont, ghost),
      Slider(L("크기", "Size"), parts.Bind(F.CounterFontSize, ghost), 6, 72, 1),
      parts.Letters(
        L("스타일", "Style"),
        F.CounterBold,
        F.CounterItalic,
        F.CounterUnderline,
        F.CounterStrikethrough,
        ghost,
        name
      ),
      KeyViewerColumnParts.Heading(L("움직임", "Motion")),
      Toggle(L("켜기", "On"), parts.Bind(F.CounterAnimated, ghost)),
      Stack
        .Stack(
          Slider(L("커지기", "Grow"), parts.Bind(F.CounterScale, ghost), 1, 2, .05f),
          Slider(L("시간", "Time"), parts.Whole(F.CounterDuration, ghost), 0, 1000, 10)
        )
        .Disabled(() => !edit.Get(F.CounterAnimated, ghost))
    );
    // A statistic's value comes from live input, not a saved press count.
    if (!ghost && edit.StatCount == 0)
      rows = Stack.Stack(rows, NumberField(L("누른 횟수", "Presses"), Count(parts), 0, 99999999));
    return rows.Disabled(() => !edit.Get(F.CounterOn, ghost));
  }

  // ---- The whole viewer ----

  /// <summary>Nothing picked: the viewer's notes, the room around its keys, and what to add.</summary>
  public static View ViewerRows(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack.Stack(
      Row.Heading(L("키뷰어 설정", "Key viewer settings")),
      NumberField(L("여백", "Padding"), Binding.Create(() => edit.Padding, value => edit.Padding = value), 0, 300),
      Row.Heading(L("레이닝", "Notes")),
      ViewerNotes(parts)
    );
  }

  public static View ViewerNotes(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack.Stack(
      NumberField(
        L("속도", "Speed"),
        parts.Notes(N.Speed),
        KeyViewerNoteSettings.MinSpeed,
        KeyViewerNoteSettings.MaxSpeed
      ),
      NumberField(
        L("높이", "Height"),
        parts.Notes(N.TrackHeight),
        KeyViewerNoteSettings.MinTrackHeight,
        KeyViewerNoteSettings.MaxTrackHeight
      ),
      Toggle(L("아래로 흐르기", "Fall down"), parts.Notes(N.Reverse)),
      Slider(L("시작 페이드", "Fade in"), parts.Notes(N.FadeNear), 0, KeyViewerNoteSettings.MaxFade, 1),
      Slider(L("끝 페이드", "Fade out"), parts.Notes(N.FadeFar), 0, KeyViewerNoteSettings.MaxFade, 1),
      Toggle(L("짧은 노트", "Short notes"), parts.Notes(N.DelayedNotes)),
      Stack
        .Stack(
          NumberField(L("기준 ms", "Under ms"), parts.Notes(N.ShortNoteMs), 0, 1000),
          NumberField(L("최소 길이", "Min length"), parts.Notes(N.ShortNoteLength), 0, 500)
        )
        .Disabled(() => !edit.Notes(N.DelayedNotes)),
      NumberField(L("키 표시 지연 ms", "Key delay ms"), parts.Notes(N.KeyDelayMs), 0, 1000),
      If(() => edit.OwnNotes, () => SameAsAll(edit))
    );
  }

  // This viewer's notes become every viewer's again.
  private static View SameAsAll(KeyViewerColumnEdit edit) =>
    Button(
        Row.Of(
          Row.Icon(UiIconKind.Reset, () => Colors.Foreground),
          Row.Name(L("모든 키뷰어와 같게", "Same as every viewer"), () => Colors.Foreground),
          false
        ),
        () => edit.SameAsEveryViewer(),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
      .Named("Same as every viewer");

  /// <summary>Five one-click insert tools on the main inspector, also available with a selection.</summary>
  public static View Add(KeyViewerColumnParts parts)
  {
    KeyViewerColumnViewModel vm = parts.VM;
    return VStack(
      10,
      HAlignment.Leading,
      Row.Heading(L("요소 추가", "Add an element")),
      HStack(
        6,
        AddRow(L("키", "Key"), UiIconKind.KeyCap, vm.AddKey, "Add key"),
        AddRow(L("통계", "Stat"), UiIconKind.Stat, () => vm.AddStat(KeyViewerStatKind.Kps), "Add stat"),
        AddRow(L("그래프", "Graph"), UiIconKind.Graph, vm.AddGraph, "Add graph"),
        AddRow(L("노브", "Knob"), UiIconKind.Knob, () => vm.AddVisual(KeyViewerVisualKind.Knob), "Add knob"),
        AddRow(L("이미지", "Image"), UiIconKind.Image, () => vm.AddVisual(KeyViewerVisualKind.Image), "Add image")
      )
    );
  }

  private static View AddRow(string title, UiIconKind icon, System.Action add, string name) =>
    Button(
        VStack(
            7,
            HAlignment.Center,
            ZStack(
                Alignment.TopLeading,
                Image(ElementIcons.Of(icon), 18).Offset(0, 4),
                Image(ElementIcons.Of(UiIconKind.Plus), 12).Offset(15, 0)
              )
              .Frame(width: 27, height: 22),
            Text(title).Font(Font.Caption.Sized(12)).LineLimit(1).TextAlignment(TextAlign.Center)
          )
          .Foreground(UiPalette.Foreground)
          .Frame(width: 64, height: 66),
        add,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle((UnityEngine.Color)new UnityEngine.Color32(34, 34, 37, 255), 11))
      .Named(name)
      .Frame(width: 64, height: 66);

  private static Binding<int> Gradient(KeyViewerColumnParts parts, bool ghost)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Binding.Create(
      () => edit.Get(F.NoteGradient, ghost) ? 1 : 0,
      value => edit.Set(F.NoteGradient, ghost, value == 1)
    );
  }

  private static Binding<float> Count(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Binding.Create(() => (float)edit.Count, value => edit.SetCount(UnityEngine.Mathf.RoundToInt(value)));
  }

  [ElementUI.Pure]
  private static string SpeedText(int speed, int height) => speed + " · " + height;
}
