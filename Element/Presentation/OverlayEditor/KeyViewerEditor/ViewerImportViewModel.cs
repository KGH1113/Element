using System;
using System.Collections.Generic;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using ElementUI;
using T = Element.Presentation.Localization.Strings.KeyViewerEditor;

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
      lines.Add(T.Import.Notes.Images);
    if ((issues & KeyViewerPresetWarning.Fonts) != 0)
      lines.Add(T.Import.Notes.Fonts);
    if ((issues & KeyViewerPresetWarning.Effects) != 0)
      lines.Add(T.Import.Notes.Effects);
    if ((issues & KeyViewerPresetWarning.Adjusted) != 0)
      lines.Add(T.Import.Notes.Adjusted);
    if ((issues & KeyViewerPresetWarning.Axis) != 0)
      lines.Add(T.Import.Notes.Axis);
    if ((issues & KeyViewerPresetWarning.Binding) != 0)
      lines.Add(T.Import.Notes.Binding);
    return lines.ToArray();
  }

  public static string Message(KeyViewerPresetProblem problem) =>
    problem switch
    {
      KeyViewerPresetProblem.Dialog => T.Import.Errors.Dialog,
      KeyViewerPresetProblem.Read => T.Import.Errors.Read,
      KeyViewerPresetProblem.TooLarge => T.Import.Errors.TooLarge,
      KeyViewerPresetProblem.InvalidJson => T.Import.Errors.InvalidJson,
      KeyViewerPresetProblem.InvalidLayout => T.Import.Errors.InvalidLayout,
      _ => T.Import.Errors.NotPreset,
    };
}
