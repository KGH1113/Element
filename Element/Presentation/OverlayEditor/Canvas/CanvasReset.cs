using System;
using System.Collections.Generic;
using Element.Domain.Overlay.Defaults;
using Element.Presentation.OverlayEditor.Canvas.Confirm;
using Element.Presentation.OverlayEditor.Kinds;
using T = Element.Presentation.Localization.Strings.Canvas;

namespace Element.Presentation.OverlayEditor.Canvas;

/// <summary>Reset all: asks first, then brings every overlay back to how it started, as one undo step.</summary>
internal sealed class CanvasReset
{
  private readonly CanvasSession _session;
  private readonly ConfirmPanel _modal;
  private readonly ICanvasContext _context;
  private readonly ICanvasActions _canvas;
  private readonly Action _rebuildFrames;
  private readonly Action _restored;

  /// <param name="rebuildFrames">Makes the frames again for the restored elements.</param>
  /// <param name="restored">After the restore, before it is placed: what follows the selection is built again.</param>
  public CanvasReset(
    CanvasSession session,
    ConfirmPanel modal,
    ICanvasContext context,
    ICanvasActions canvas,
    Action rebuildFrames,
    Action restored
  )
  {
    _session = session;
    _modal = modal;
    _context = context;
    _canvas = canvas;
    _rebuildFrames = rebuildFrames;
    _restored = restored;
  }

  public void Confirm()
  {
    if (!_canvas.Settle())
      return;
    _modal.Confirm("Reset all confirmation", T.Reset.Title, T.Reset.Body, T.Toolbar.ResetAll, Restore, Confirm);
  }

  private void Restore()
  {
    List<string> others = new();
    OverlayElementDefaults.Restore(_session.Host.LayoutSettings, others);
    // Reset may bring back built-in texts whose entries were missing.
    _session.Host.ConfigureLayouts(_session.Host.LayoutSettings);
    _rebuildFrames();
    foreach (CanvasFrame frame in _session.Frames)
      frame.Target.SetPreview(true);
    _context.Selection.Selected = -1;
    _restored();
    _canvas.RefreshLayouts();
    _session.Commit();
    _canvas.UpdateFrames();
  }
}
