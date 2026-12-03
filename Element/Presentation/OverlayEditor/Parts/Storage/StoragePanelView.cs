using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementUI;
using UnityEngine.UI;
using static ElementUI.UI;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>
/// The storage panel, left of the preview: the edited element's storages, a
/// group each, drawn as the property column draws its rows. Rows past the
/// panel's height scroll, a slim bar and a fading edge saying more lies beyond.
/// </summary>
internal sealed class StoragePanelView : View<StoragePanelViewModel>
{
  private readonly float _most;

  public StoragePanelView(StoragePanelViewModel vm, float most)
    : base(vm) => _most = most;

  public override View Body =>
    ScrollView(
        VStack(
          spacing: InspectorRowStyle.Gap,
          ForEach(() => VM.Rows.Value, row => row.Name, slot => new InspectorRowView(slot))
        )
      )
      .Configure<ScrollRect>(scroll =>
      {
        scroll.scrollSensitivity = 34;
        scroll.inertia = !EnvironmentValue(EditorEnvironment.ReduceMotion);
      })
      .Configure<ScrollRect>(scroll => UiScrollCues.Add(scroll, UiPalette.EditorDim, 0))
      .Named("Storage rows")
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: _most, alignment: Alignment.TopLeading);
}
