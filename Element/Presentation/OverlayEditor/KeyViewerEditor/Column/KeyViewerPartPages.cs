using Element.Configuration.KeyViewer;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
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
/// The pages of a key's parts, ElementNote's sidebar tabs: the notes rising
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
        Picker(L("색", "Color"), new[] { L("단색", "Solid"), L("그라디언트", "Gradient") }, Gradient(parts, ghost)),
        If(
          () => edit.Get(F.NoteGradient, ghost),
          () =>
            Stack.Stack(
              parts.ColorRow(L("위", "Top"), F.NoteTop, ghost, name + " top"),
              parts.ColorRow(L("아래", "Bottom"), F.NoteBottom, ghost, name + " bottom")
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
        Toggle(L("빛", "Glow"), parts.Bind(F.GlowOn, ghost)),
        Stack
          .Stack(
            parts.ColorRow(L("빛 색", "Glow color"), F.GlowColor, ghost, name + " glow"),
            Slider(L("빛 크기", "Glow size"), parts.Bind(F.GlowSize, ghost), 0, 60, 1)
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
        L("배치", "Layout"),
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
      Toggle(L("움직임", "Motion"), parts.Bind(F.CounterAnimated, ghost)),
      Stack
        .Stack(
          Slider(L("커지기", "Grow"), parts.Bind(F.CounterScale, ghost), 1, 2, .05f),
          Slider(L("시간", "Time"), parts.Whole(F.CounterDuration, ghost), 0, 1000, 10)
        )
        .Disabled(() => !edit.Get(F.CounterAnimated, ghost))
    );
    // A ghost's presses are its key's: the count is typed on the key's page.
    if (!ghost)
      rows = Stack.Stack(
        rows,
        KeyViewerColumnParts.Heading(L("누른 횟수", "Presses")),
        NumberField(L("누른 횟수", "Presses"), Count(parts), 0, 99999999)
      );
    return rows.Disabled(() => !edit.Get(F.CounterOn, ghost));
  }

  // ---- The whole viewer ----

  /// <summary>Nothing picked: the viewer's notes, the room around its keys, and what to add.</summary>
  public static View ViewerRows(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack.Stack(
      Row.Heading(L("키뷰어 전체", "Whole viewer")),
      parts.PageRow(
        Page.ViewerNotes,
        false,
        UiIconKind.Up,
        KeyViewerPageNames.Name(Page.ViewerNotes),
        KeyViewerColumnParts.Value(() => SpeedText(edit.Notes(N.Speed), edit.Notes(N.TrackHeight))),
        "Viewer notes"
      ),
      NumberField(L("여백", "Padding"), Binding.Create(() => edit.Padding, value => edit.Padding = value), 0, 300),
      parts.PageRow(Page.Add, false, UiIconKind.Plus, KeyViewerPageNames.Name(Page.Add), null, "Add")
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
      KeyViewerColumnParts.Heading(L("짧은 노트", "Short notes")),
      Toggle(L("짧은 노트", "Short notes"), parts.Notes(N.DelayedNotes)),
      Stack
        .Stack(
          NumberField(L("기준 ms", "Under ms"), parts.Notes(N.ShortNoteMs), 0, 1000),
          NumberField(L("최소 길이", "Min length"), parts.Notes(N.ShortNoteLength), 0, 500)
        )
        .Disabled(() => !edit.Notes(N.DelayedNotes)),
      KeyViewerColumnParts.Heading(L("키", "Keys")),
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

  /// <summary>A key, or a stat of each kind, to add; the canvas picks what was added.</summary>
  public static View Add(KeyViewerColumnParts parts)
  {
    KeyViewerColumnViewModel vm = parts.VM;
    return Stack.Stack(
      AddRow(L("키", "Key"), UiIconKind.KeyViewer, () => vm.AddKey(), "Add key"),
      AddRow("KPS", UiIconKind.Plus, () => vm.AddStat(KeyViewerStatKind.Kps), "Add KPS"),
      AddRow(
        Stack.StatName(KeyViewerStatKind.KpsAverage),
        UiIconKind.Plus,
        () => vm.AddStat(KeyViewerStatKind.KpsAverage),
        "Add average"
      ),
      AddRow(
        Stack.StatName(KeyViewerStatKind.KpsMax),
        UiIconKind.Plus,
        () => vm.AddStat(KeyViewerStatKind.KpsMax),
        "Add max"
      ),
      AddRow(
        Stack.StatName(KeyViewerStatKind.Total),
        UiIconKind.Plus,
        () => vm.AddStat(KeyViewerStatKind.Total),
        "Add total"
      )
    );
  }

  private static View AddRow(string title, UiIconKind icon, System.Action add, string name) =>
    Button(
        Row.Of(Row.Icon(icon, () => Colors.Foreground), Row.Name(title, () => Colors.Foreground), false),
        add,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(Row.Fill, Row.Radius))
      .Named(name);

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
