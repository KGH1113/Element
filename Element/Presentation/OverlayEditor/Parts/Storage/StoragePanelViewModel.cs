using System;
using System.Collections.Generic;
using Element.Presentation.OverlayEditor.Parts.Property;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>The rows of the storage panel: the edited element's storages, as fields like the column's.</summary>
internal sealed class StoragePanelViewModel : ViewModel
{
  /// <summary>The rows shown now; made again when storages or conditions come and go.</summary>
  public readonly State<PropertyButtonViewModel[]> Rows = new(Array.Empty<PropertyButtonViewModel>());

  public void Show(IReadOnlyList<PropertyButtonViewModel> rows)
  {
    PropertyButtonViewModel[] shown = new PropertyButtonViewModel[rows.Count];
    for (int i = 0; i < shown.Length; i++)
      shown[i] = rows[i];
    Rows.Value = shown;
  }
}
