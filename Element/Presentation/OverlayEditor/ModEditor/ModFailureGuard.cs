using System;
using System.Collections.Generic;
using Element.Application.Mods;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using T = Element.Presentation.Localization.Strings.ModEditor;

namespace Element.Presentation.OverlayEditor.ModEditor;

/// <summary>
/// Where a mod's code runs on its editing screen: a failure shows as a
/// notice once per kind of work and is logged once, and the screen goes on.
/// </summary>
internal sealed class ModFailureGuard
{
  private readonly HashSet<string> _failed = new();
  private readonly Action<ElementClass, string, Exception> _report;

  /// <param name="report">Logs a mod's failure once per kind; see <see cref="Overlay.Mods.ModElements.Failed"/>.</param>
  public ModFailureGuard(Action<ElementClass, string, Exception> report) => _report = report;

  /// <summary>The type being edited.</summary>
  public ElementClass Type { get; set; }

  /// <summary>The screen its notices show on.</summary>
  public EditorFramePanel Screen { get; set; }

  public void Clear() => _failed.Clear();

  /// <summary>Whether <paramref name="doing"/> failed before; the preview stops updating then.</summary>
  public bool HasFailed(string doing) => _failed.Contains(doing);

  public bool Run(string doing, Action action)
  {
    try
    {
      action();
      return true;
    }
    catch (Exception exception)
    {
      Failed(doing, exception);
      return false;
    }
  }

  public void Failed(string doing, Exception exception)
  {
    if (!_failed.Add(doing))
      return;
    _report?.Invoke(Type, doing + " in its editing screen", exception);
    Screen?.ViewModel.Notice(Sentence(doing, Type.ModId));
  }

  // A whole sentence for each thing the mod was doing.
  private static string Sentence(string doing, string mod) =>
    doing switch
    {
      "being made" or "starting" => T.Failed.Opening(mod),
      "laying out its editing screen" => T.Failed.Layout(mod),
      "showing a setting" or "loading its settings" => T.Failed.Applying(mod),
      "saving its settings" => T.Failed.Saving(mod),
      _ => T.Failed.Drawing(mod),
    };
}
