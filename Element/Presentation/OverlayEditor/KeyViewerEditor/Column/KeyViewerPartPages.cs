using Element.Configuration.KeyViewer;
using Element.Presentation.Localization;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using F = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerFaceFields;
using N = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerNotesFields;
using Page = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerColumnPage;
using Row = Element.Presentation.OverlayEditor.Parts.Inspector.InspectorRowStyle;
using Stack = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerKeyPages;
using T = Element.Presentation.Localization.Strings.KeyViewerParts;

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
        Picker(
          Strings.Common.Paint.Fill,
          new[] { T.Notes.Solid, Strings.Common.Paint.Gradient },
          Gradient(parts, ghost)
        ),
        If(
          () => edit.Get(F.NoteGradient, ghost),
          () =>
            Stack.Stack(
              parts.ColorRow(T.Notes.TopColor, F.NoteTop, ghost, name + " top"),
              parts.ColorRow(T.Notes.BottomColor, F.NoteBottom, ghost, name + " bottom")
            ),
          () => parts.ColorRow(Strings.Common.Paint.Color, F.NoteColor, ghost, name + " color")
        ),
        Slider(Strings.Common.Paint.Opacity, parts.Whole(F.NoteOpacity, ghost), 0, 100, 1),
        NumberField(Strings.Common.Measure.Width, parts.Bind(F.NoteWidth, ghost), 0, 1000),
        Slider(Strings.Common.Measure.Rounding, parts.Bind(F.NoteRadius, ghost), 0, 30, 1),
        KeyViewerColumnParts.Heading(Strings.Common.Measure.Position),
        parts.Pictures(
          T.Notes.Align,
          F.NoteAlignment,
          ghost,
          name + " align",
          (KeyViewerNoteAlignment.Left, UiIconKind.AlignLeft),
          (KeyViewerNoteAlignment.Center, UiIconKind.AlignCenter),
          (KeyViewerNoteAlignment.Right, UiIconKind.AlignRight)
        ),
        Toggle(T.Notes.SharedStart, parts.Bind(F.NoteFitsKey, ghost)),
        NumberField(T.Notes.OffsetX, parts.Bind(F.NoteOffsetX, ghost), -1000, 1000),
        NumberField(T.Notes.OffsetY, parts.Bind(F.NoteOffsetY, ghost), -1000, 1000),
        KeyViewerColumnParts.Heading(Strings.Common.Paint.Border),
        parts.ColorRow(T.Notes.BorderColor, F.NoteBorderColor, ghost, name + " border"),
        Picker(
          T.Notes.BorderEdges,
          new[] { T.Notes.AllEdges, T.Notes.SideEdges, T.Notes.EndEdges },
          parts.Choice(F.NoteBorderSide, ghost)
        ),
        Slider(Strings.Common.Measure.Thickness, parts.Bind(F.NoteBorderWidth, ghost), 0, 10, 1),
        KeyViewerColumnParts.Heading(T.Notes.Glow),
        Toggle(T.SwitchOn, parts.Bind(F.GlowOn, ghost)),
        Stack
          .Stack(
            parts.ColorRow(Strings.Common.Paint.Color, F.GlowColor, ghost, name + " glow"),
            Slider(Strings.Common.Measure.Size, parts.Bind(F.GlowSize, ghost), 0, 60, 1)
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
        Strings.Common.Measure.Position,
        new[] { T.Counter.Inside, T.Counter.Outside },
        parts.Choice(F.CounterPlacement, ghost)
      ),
      parts.Pictures(
        T.Counter.Side,
        F.CounterSide,
        ghost,
        name + " side",
        (KeyViewerCounterSide.Top, UiIconKind.Up),
        (KeyViewerCounterSide.Bottom, UiIconKind.Down),
        (KeyViewerCounterSide.Left, UiIconKind.Back),
        (KeyViewerCounterSide.Right, UiIconKind.Forward)
      ),
      Picker(
        T.Counter.Layout,
        new[] { Strings.Common.Place.Center, T.Counter.Ends },
        parts.Choice(F.CounterArrangement, ghost)
      ),
      Slider(T.Counter.Gap, parts.Bind(F.CounterGap, ghost), 0, 40, 1),
      KeyViewerColumnParts.Heading(Strings.Common.Text),
      parts.ColorPair(Strings.Common.Paint.Fill, F.CounterIdleFill, F.CounterActiveFill, ghost, name + " fill"),
      parts.ColorPair(
        Strings.Common.Paint.Outline,
        F.CounterIdleStroke,
        F.CounterActiveStroke,
        ghost,
        name + " outline"
      ),
      parts.FontRow(Strings.Common.Font, F.CounterFont, ghost),
      Slider(Strings.Common.Measure.Size, parts.Bind(F.CounterFontSize, ghost), 6, 72, 1),
      parts.Letters(
        Strings.Common.Style,
        F.CounterBold,
        F.CounterItalic,
        F.CounterUnderline,
        F.CounterStrikethrough,
        ghost,
        name
      ),
      KeyViewerColumnParts.Heading(T.Counter.Motion),
      Toggle(T.SwitchOn, parts.Bind(F.CounterAnimated, ghost)),
      Stack
        .Stack(
          Slider(T.Counter.Scale, parts.Bind(F.CounterScale, ghost), 1, 2, .05f),
          Slider(T.Counter.Duration, parts.Whole(F.CounterDuration, ghost), 0, 1000, 10)
        )
        .Disabled(() => !edit.Get(F.CounterAnimated, ghost))
    );
    // A statistic's value comes from live input, not a saved press count.
    if (!ghost && edit.StatCount == 0)
      rows = Stack.Stack(rows, NumberField(T.Counter.Presses, Count(parts), 0, 99999999));
    return rows.Disabled(() => !edit.Get(F.CounterOn, ghost));
  }

  // ---- The whole viewer ----

  /// <summary>Nothing picked: the viewer's notes, the room around its keys, and what to add.</summary>
  public static View ViewerRows(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack.Stack(
      Row.Heading(T.Viewer.Title),
      NumberField(T.Viewer.Padding, Binding.Create(() => edit.Padding, value => edit.Padding = value), 0, 300),
      Row.Heading(T.Viewer.Notes),
      ViewerNotes(parts)
    );
  }

  public static View ViewerNotes(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack.Stack(
      NumberField(T.Viewer.Speed, parts.Notes(N.Speed), KeyViewerNoteSettings.MinSpeed, KeyViewerNoteSettings.MaxSpeed),
      NumberField(
        Strings.Common.Measure.Height,
        parts.Notes(N.TrackHeight),
        KeyViewerNoteSettings.MinTrackHeight,
        KeyViewerNoteSettings.MaxTrackHeight
      ),
      Toggle(T.Viewer.Falling, parts.Notes(N.Reverse)),
      Slider(T.Viewer.FadeIn, parts.Notes(N.FadeNear), 0, KeyViewerNoteSettings.MaxFade, 1),
      Slider(T.Viewer.FadeOut, parts.Notes(N.FadeFar), 0, KeyViewerNoteSettings.MaxFade, 1),
      Toggle(T.Viewer.ShortNotes, parts.Notes(N.DelayedNotes)),
      Stack
        .Stack(
          NumberField(T.Viewer.ShortNoteMs, parts.Notes(N.ShortNoteMs), 0, 1000),
          NumberField(T.Viewer.ShortNoteLength, parts.Notes(N.ShortNoteLength), 0, 500)
        )
        .Disabled(() => !edit.Notes(N.DelayedNotes)),
      NumberField(T.Viewer.KeyDelay, parts.Notes(N.KeyDelayMs), 0, 1000),
      If(() => edit.OwnNotes, () => SameAsAll(edit))
    );
  }

  // This viewer's notes become every viewer's again.
  private static View SameAsAll(KeyViewerColumnEdit edit) =>
    Button(
        Row.Of(
          Row.Icon(UiIconKind.Reset, () => Colors.Foreground),
          Row.Name(T.Viewer.SameAsAll, () => Colors.Foreground),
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
      Row.Heading(T.Add.Title),
      HStack(
        6,
        AddRow(T.Add.Key, UiIconKind.KeyCap, vm.AddKey, "Add key"),
        AddRow(T.Add.Stat, UiIconKind.Stat, () => vm.AddStat(KeyViewerStatKind.Kps), "Add stat"),
        AddRow(T.Add.Graph, UiIconKind.Graph, vm.AddGraph, "Add graph"),
        AddRow(Strings.Common.Knob, UiIconKind.Knob, () => vm.AddVisual(KeyViewerVisualKind.Knob), "Add knob"),
        AddRow(Strings.Common.Image, UiIconKind.Image, () => vm.AddVisual(KeyViewerVisualKind.Image), "Add image")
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
}
