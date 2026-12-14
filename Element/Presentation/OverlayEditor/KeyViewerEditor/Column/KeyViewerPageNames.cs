using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor.Column;

/// <summary>What the rows and back rows call each page.</summary>
internal static class KeyViewerPageNames
{
  public static string Of(KeyViewerColumnPage page, bool ghost)
  {
    string name = Name(page);
    return ghost && page != KeyViewerColumnPage.Ghost ? L("고스트 키", "Ghost key") + " · " + name : name;
  }

  public static string Name(KeyViewerColumnPage page) =>
    page switch
    {
      KeyViewerColumnPage.Place => L("위치 · 크기", "Position · Size"),
      KeyViewerColumnPage.Look => L("모양과 색", "Look"),
      KeyViewerColumnPage.Images => L("이미지", "Images"),
      KeyViewerColumnPage.Words => L("글자", "Text"),
      KeyViewerColumnPage.Notes => L("레이닝", "Notes"),
      KeyViewerColumnPage.Counter => L("횟수", "Count"),
      KeyViewerColumnPage.Ghost => L("고스트 키", "Ghost key"),
      KeyViewerColumnPage.ViewerNotes => L("레이닝", "Notes"),
      KeyViewerColumnPage.Add => L("요소 추가", "Add"),
      _ => "",
    };
}
