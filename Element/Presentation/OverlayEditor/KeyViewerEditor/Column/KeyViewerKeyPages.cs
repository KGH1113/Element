using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;
using static ElementUI.UI;
using F = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerFaceFields;
using Page = Element.Presentation.OverlayEditor.KeyViewerEditor.Column.KeyViewerColumnPage;
using Row = Element.Presentation.OverlayEditor.Parts.Inspector.InspectorRowStyle;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>
/// The column's rows for what is picked, and the pages for a key's place,
/// look and words. One key: its input, place, look, words, notes, count and
/// ghost key, as ElementNote's sidebar has them. Several keys: what they
/// share. A stat: what it counts, its name, place, look and words. Nothing:
/// the whole viewer (<see cref="KeyViewerPartPages"/>).
/// </summary>
internal static class KeyViewerKeyPages
{
  private const int NothingPicked = 0,
    OneKey = 1,
    SeveralKeys = 2,
    OneStat = 3,
    SeveralOthers = 4;

  public static View Rows(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Switch(
      () => Picked(edit.KeyCount, edit.StatCount),
      picked =>
        picked switch
        {
          OneKey => OneKeyRows(parts),
          SeveralKeys => SeveralRows(parts, true),
          OneStat => StatRows(parts),
          SeveralOthers => SeveralRows(parts, false),
          _ => KeyViewerPartPages.ViewerRows(parts),
        }
    );
  }

  private static View OneKeyRows(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack(
      Row.Heading(() => KeyHeading(edit.Get(F.DisplayText, false), edit.Binding(false))),
      parts.InputRow(false),
      PlaceRow(parts, true),
      LookRow(parts, false),
      WordsRow(parts, false),
      NotesRow(parts, false),
      CounterRow(parts, false),
      parts.PartRow(
        Page.Ghost,
        false,
        UiIconKind.Duplicate,
        KeyViewerPageNames.Name(Page.Ghost),
        F.GhostOn,
        false,
        KeyViewerColumnParts.Value(() => edit.Binding(true)),
        "Ghost"
      )
    );
  }

  // Several keys, or keys and stats: what they share.
  private static View SeveralRows(KeyViewerColumnParts parts, bool keys)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    View heading = Row.Heading(() => SeveralHeading(edit.KeyCount, edit.StatCount));
    return keys
      ? Stack(
        heading,
        PlaceRow(parts, false),
        LookRow(parts, false),
        WordsRow(parts, false),
        NotesRow(parts, false),
        CounterRow(parts, false)
      )
      : Stack(heading, PlaceRow(parts, false), LookRow(parts, false), WordsRow(parts, false));
  }

  private static View StatRows(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack(
      Row.Heading(() => StatName(edit.Get(F.StatKind, false))),
      Picker(L("종류", "Kind"), StatKinds(), parts.Choice(F.StatKind, false)),
      TextField(L("이름", "Name"), parts.Bind(F.DisplayText, false)),
      PlaceRow(parts, true),
      LookRow(parts, false),
      WordsRow(parts, false)
    );
  }

  // ---- Rows that open the key's pages ----

  private static View PlaceRow(KeyViewerColumnParts parts, bool one)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return parts.PageRow(
      Page.Place,
      false,
      UiIconKind.Pointer,
      one ? KeyViewerPageNames.Name(Page.Place) : L("크기", "Size"),
      one
        ? KeyViewerColumnParts.Value(() =>
          PlaceText(edit.Get(F.X, false), edit.Get(F.Y, false), edit.Get(F.Width, false), edit.Get(F.Height, false))
        )
        : KeyViewerColumnParts.Value(() => SizeText(edit.Get(F.Width, false), edit.Get(F.Height, false))),
      "Place"
    );
  }

  public static View LookRow(KeyViewerColumnParts parts, bool ghost) =>
    parts.PageRow(
      Page.Look,
      ghost,
      UiIconKind.Square,
      KeyViewerPageNames.Name(Page.Look),
      HStack(0, parts.Dot(F.IdleBackground, ghost), parts.Dot(F.ActiveBackground, ghost)),
      ghost ? "Ghost look" : "Look"
    );

  public static View WordsRow(KeyViewerColumnParts parts, bool ghost)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return parts.PageRow(
      Page.Words,
      ghost,
      UiIconKind.Text,
      KeyViewerPageNames.Name(Page.Words),
      KeyViewerColumnParts.Value(() => WordsText(edit.Get(F.Font, ghost), edit.Get(F.FontSize, ghost))),
      ghost ? "Ghost words" : "Words"
    );
  }

  public static View NotesRow(KeyViewerColumnParts parts, bool ghost) =>
    parts.PartRow(
      Page.Notes,
      ghost,
      UiIconKind.Up,
      KeyViewerPageNames.Name(Page.Notes),
      F.NoteOn,
      ghost,
      parts.Dot(F.NoteColor, ghost),
      ghost ? "Ghost notes" : "Notes"
    );

  public static View CounterRow(KeyViewerColumnParts parts, bool ghost)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return parts.PartRow(
      Page.Counter,
      ghost,
      UiIconKind.List,
      KeyViewerPageNames.Name(Page.Counter),
      F.CounterOn,
      ghost,
      KeyViewerColumnParts.Value(() =>
        CounterText(edit.Get(F.CounterPlacement, ghost), edit.Get(F.CounterSide, ghost))
      ),
      ghost ? "Ghost count" : "Count"
    );
  }

  // ---- Pages ----

  /// <summary>Where a key or stat is and how big; several picked share their size only.</summary>
  public static View Place(KeyViewerColumnParts parts)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    return Stack(
      If(
        () => edit.KeyCount + edit.StatCount == 1,
        () =>
          Stack(
            NumberField("X", parts.Bind(F.X, false), -4000, 4000),
            NumberField("Y", parts.Bind(F.Y, false), -4000, 4000)
          )
      ),
      NumberField(L("너비", "Width"), parts.Bind(F.Width, false), 1, 2000),
      NumberField(L("높이", "Height"), parts.Bind(F.Height, false), 1, 2000)
    );
  }

  public static View Look(KeyViewerColumnParts parts, bool ghost)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    string name = ghost ? "Ghost " : "";
    View rows = Stack(
      parts.ColorPair(L("배경", "Background"), F.IdleBackground, F.ActiveBackground, ghost, name + "background"),
      parts.ColorPair(L("테두리", "Border"), F.IdleBorder, F.ActiveBorder, ghost, name + "border"),
      Slider(L("테두리 두께", "Border width"), parts.Bind(F.BorderWidth, ghost), 0, 20, 1),
      Slider(L("둥글기", "Corners"), parts.Bind(F.Radius, ghost), 0, 50, 1)
    );
    if (!parts.HasImages)
      return rows;
    return Stack(
      rows,
      parts.PageRow(
        Page.Images,
        ghost,
        UiIconKind.Image,
        KeyViewerPageNames.Name(Page.Images),
        KeyViewerColumnParts.Value(() => ImagesText(edit.Get(F.IdleImage, ghost), edit.Get(F.ActiveImage, ghost))),
        name + "images"
      )
    );
  }

  /// <summary>A picture for each state, and whether the key draws nothing at all in it.</summary>
  public static View Images(KeyViewerColumnParts parts, bool ghost)
  {
    string idle = L("평소", "Idle"),
      pressed = L("누를 때", "Pressed"),
      name = ghost ? "ghost " : "";
    return Stack(
      KeyViewerColumnParts.Heading(idle),
      parts.ImageRow(
        L("이미지", "Image"),
        F.IdleImage,
        F.IdleImageFit,
        ghost,
        false,
        name + "idle",
        L("이미지", "Image") + " · " + idle
      ),
      Toggle(L("투명", "Transparent"), parts.Bind(F.IdleTransparent, ghost)),
      KeyViewerColumnParts.Heading(pressed),
      parts.ImageRow(
        L("이미지", "Image"),
        F.ActiveImage,
        F.ActiveImageFit,
        ghost,
        true,
        name + "pressed",
        L("이미지", "Image") + " · " + pressed
      ),
      Toggle(L("투명", "Transparent"), parts.Bind(F.ActiveTransparent, ghost))
    );
  }

  public static View Words(KeyViewerColumnParts parts, bool ghost)
  {
    KeyViewerColumnEdit edit = parts.VM.Edit;
    string name = ghost ? "Ghost words" : "Words";
    return Stack(
      If(
        () => edit.KeyCount == 1 && edit.StatCount == 0,
        () => TextField(L("표시 글자", "Label"), parts.Bind(F.DisplayText, ghost))
      ),
      parts.FontRow(L("폰트", "Font"), F.Font, ghost),
      Slider(L("크기", "Size"), parts.Bind(F.FontSize, ghost), 6, 72, 1),
      parts.ColorPair(L("색", "Color"), F.IdleText, F.ActiveText, ghost, name + " color"),
      parts.Letters(L("스타일", "Style"), F.Bold, F.Italic, F.Underline, F.Strikethrough, ghost, name)
    );
  }

  /// <summary>A key's ghost key: its own input, and the same pages as a key's.</summary>
  public static View Ghost(KeyViewerColumnParts parts) =>
    Stack(
      parts.InputRow(true),
      LookRow(parts, true),
      WordsRow(parts, true),
      NotesRow(parts, true),
      CounterRow(parts, true)
    );

  public static View Stack(params View[] rows) => VStack(spacing: Row.Gap, HAlignment.Leading, rows);

  // ---- Words ----

  private static string[] StatKinds() => new[] { "KPS", L("평균", "Average"), L("최대", "Max"), L("합계", "Total") };

  [ElementUI.Pure]
  private static int Picked(int keys, int stats) =>
    keys + stats == 0 ? NothingPicked
    : keys == 1 && stats == 0 ? OneKey
    : stats == 0 ? SeveralKeys
    : keys == 0 && stats == 1 ? OneStat
    : SeveralOthers;

  [ElementUI.Pure]
  private static string KeyHeading(string text, string binding)
  {
    string shown = string.IsNullOrEmpty(text) ? binding : text;
    return string.IsNullOrEmpty(shown) ? L("고른 키", "Key") : L("고른 키", "Key") + " · \"" + shown + "\"";
  }

  [ElementUI.Pure]
  private static string SeveralHeading(int keys, int stats) =>
    stats == 0 ? L("키 " + keys + "개", keys + " keys") : L((keys + stats) + "개 고름", (keys + stats) + " picked");

  [ElementUI.Pure]
  public static string StatName(KeyViewerStatKind kind) =>
    kind switch
    {
      KeyViewerStatKind.KpsAverage => L("평균 KPS", "Average KPS"),
      KeyViewerStatKind.KpsMax => L("최대 KPS", "Max KPS"),
      KeyViewerStatKind.Total => L("합계", "Total"),
      _ => "KPS",
    };

  [ElementUI.Pure]
  private static string PlaceText(float x, float y, float width, float height) =>
    Number(x) + ", " + Number(y) + " · " + SizeText(width, height);

  [ElementUI.Pure]
  private static string SizeText(float width, float height) => Number(width) + " × " + Number(height);

  [ElementUI.Pure]
  private static string WordsText(string font, float size)
  {
    string key = OverlayFontKey.Normalize(font);
    string name = key.Length == 0 ? L("기본", "Default") : OverlayFonts.DisplayName(key);
    if (name.Length > 12)
      name = name.Substring(0, 11).TrimEnd() + "…";
    return name + " · " + Number(size);
  }

  [ElementUI.Pure]
  private static string CounterText(KeyViewerCounterPlacement placement, KeyViewerCounterSide side) =>
    (placement == KeyViewerCounterPlacement.Inside ? L("안", "Inside") : L("밖", "Outside"))
    + " · "
    + side switch
    {
      KeyViewerCounterSide.Bottom => L("아래", "Bottom"),
      KeyViewerCounterSide.Left => L("왼쪽", "Left"),
      KeyViewerCounterSide.Right => L("오른쪽", "Right"),
      _ => L("위", "Top"),
    };

  [ElementUI.Pure]
  private static string ImagesText(string idle, string active)
  {
    int count = (string.IsNullOrEmpty(idle) ? 0 : 1) + (string.IsNullOrEmpty(active) ? 0 : 1);
    return count == 0 ? L("없음", "None") : L(count + "개", count + (count == 1 ? " picture" : " pictures"));
  }

  [ElementUI.Pure]
  private static string Number(float value) => Mathf.Round(value * 10) / 10 + "";
}
