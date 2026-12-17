using System;
using System.Collections.Generic;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using ElementUI;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>Only the check marks change until the user imports the chosen layouts.</summary>
internal sealed class ViewerImportViewModel : ViewModel
{
  public readonly KeyViewerPreset Preset;
  public readonly State<bool>[] Selected;
  public readonly State<int> Count;
  public readonly Action Cancel,
    Confirm;
  public readonly string[] Notes;
  public readonly float ListHeight,
    NotesHeight;
  public const float Header = 52,
    Footer = 57,
    NoteHeight = 20;

  public ViewerImportViewModel(KeyViewerPreset preset, float height, Action cancel, Action confirm)
  {
    Preset = preset;
    Cancel = cancel;
    Confirm = confirm;
    int tabs = preset?.Tabs.Count ?? 0;
    Selected = new State<bool>[tabs];
    for (int i = 0; i < tabs; i++)
      Selected[i] = new(true);
    Count = new(tabs);
    Notes = preset == null ? Array.Empty<string>() : NotesFor(preset.Warnings);
    NotesHeight = Notes.Length > 0 ? Notes.Length * NoteHeight + 12 : 0;
    if (tabs > 0)
      ListHeight = ViewerGalleryViewModel.ListHeightFor(tabs, height - Header - Footer - NotesHeight);
  }

  public void Toggle(int index)
  {
    Selected[index].Value = !Selected[index].Value;
    Count.Value += Selected[index].Value ? 1 : -1;
  }

  public void ToggleAll()
  {
    bool all = Count.Value != Selected.Length;
    foreach (var box in Selected)
      box.Value = all;
    Count.Value = all ? Selected.Length : 0;
  }

  public List<KeyViewerTab> Chosen()
  {
    var result = new List<KeyViewerTab>();
    for (int i = 0; i < Selected.Length; i++)
      if (Selected[i].Value)
        result.Add(Preset.Tabs[i]);
    return result;
  }

  private static string[] NotesFor(KeyViewerPresetWarning issues)
  {
    var lines = new List<string>();
    if ((issues & KeyViewerPresetWarning.Images) != 0)
      lines.Add(L("파일에 포함된 PNG와 JPG만 가져와요.", "Only embedded PNG and JPG images can load."));
    if ((issues & KeyViewerPresetWarning.Fonts) != 0)
      lines.Add(L("없는 글꼴은 기본 글꼴로 보여요.", "Missing fonts use the default font."));
    if ((issues & KeyViewerPresetWarning.Effects) != 0)
      lines.Add(L("스크립트, 소리, 일부 효과는 제외돼요.", "Scripts, sound and some effects are skipped."));
    if ((issues & KeyViewerPresetWarning.Adjusted) != 0)
      lines.Add(L("일부 스타일과 위치는 다르게 보일 수 있어요.", "Some styles or positions may look different."));
    if ((issues & KeyViewerPresetWarning.Axis) != 0)
      lines.Add(L("노브의 입력 장치를 다시 지정해 주세요.", "Reassign knob inputs after importing."));
    if ((issues & KeyViewerPresetWarning.Binding) != 0)
      lines.Add(L("인식되지 않은 키는 다시 지정해 주세요.", "Reassign unrecognized keys after importing."));
    return lines.ToArray();
  }

  public static string Message(KeyViewerPresetProblem problem) =>
    problem switch
    {
      KeyViewerPresetProblem.Dialog => L(
        "파일 선택 창을 열지 못했어요. 다시 시도해 주세요.",
        "The file picker could not open. Try again."
      ),
      KeyViewerPresetProblem.Read => L(
        "파일을 읽지 못했어요. 읽을 수 있는 파일을 선택해 주세요.",
        "Choose a file you have permission to read."
      ),
      KeyViewerPresetProblem.TooLarge => L(
        "파일이 너무 커요. 탭 하나만 저장해서 가져와 주세요.",
        "This preset is too large. Export one tab and try again."
      ),
      KeyViewerPresetProblem.InvalidJson => L(
        "JSON이 손상됐어요. 원래 앱에서 다시 저장해 주세요.",
        "This JSON is incomplete or invalid. Export it again."
      ),
      KeyViewerPresetProblem.InvalidLayout => L(
        "키뷰어 정보를 읽을 수 없어요. 원래 앱에서 다시 저장해 주세요.",
        "Some key viewer data is invalid. Export the preset again."
      ),
      _ => L(
        "DM Note나 ElementNote에서 저장한 키뷰어 JSON을 선택해 주세요.",
        "Choose a JSON preset saved in DM Note or ElementNote."
      ),
    };
}
