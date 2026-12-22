using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Property;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// What Element's parts on a mod's editing screen reach (<see cref="ModEditorParts"/>):
/// the header's commands and notices, undo, Grow from, the pickers' context,
/// the screen's size, and where the preview and the property columns were
/// laid out. The editing screen implements it.
/// </summary>
internal interface IModEditorSurface
{
  /// <summary>What is edited, Cancel and Done, and the notice showing.</summary>
  EditorFrameViewModel Header { get; }

  /// <summary>Undo and Redo, unavailable while there is nothing to take back or put back.</summary>
  ModHistoryViewModel Commands { get; }

  /// <summary>The Grow from button: the point it names, lit while its points are open.</summary>
  PropertyButtonViewModel Grow { get; }

  ModPickerContext Pickers { get; }

  /// <summary>The screen's size, in frame units.</summary>
  float Width { get; }

  float Height { get; }

  /// <summary>Where Element's header and content start and how wide they are, in frame units.</summary>
  float ContentLeft { get; }

  float ContentWidth { get; }

  /// <summary>A header part showed or went: with none, notices show at the top of the screen.</summary>
  void HeaderShown(bool shown);

  /// <summary>The preview part was laid out in <paramref name="place"/>; the body is drawn there once layout is done.</summary>
  void PreviewShown(RectTransform place);

  void PreviewResized(RectTransform place, float width, float height);

  void PreviewGone(RectTransform place);

  /// <summary>A preview of other settings (<c>vm.Preview</c>) was laid out in <paramref name="place"/>; <paramref name="settings"/> makes their JSON.</summary>
  void VariantShown(RectTransform place, System.Func<string> settings);

  void VariantResized(RectTransform place, float width, float height);

  void VariantGone(RectTransform place);

  /// <summary>A property column part was laid out in <paramref name="place"/>, holding <paramref name="rows"/>.</summary>
  void InspectorShown(RectTransform place, View rows, System.Action<float> requestWidth);

  void InspectorResized(RectTransform place, float width, float height);

  void InspectorGone(RectTransform place);
}
