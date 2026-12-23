using System;
using System.Threading;
using System.Threading.Tasks;
using Element.Application.ElementNoteMod;
using Element.Application.Updates;
using Element.Infrastructure.ElementNoteMod;
using ElementKit;

namespace Element.Bootstrap.Composition;

/// <summary>
/// Runs the quiet upgrade of an ElementNoteMod that can't update itself
/// (<see cref="ElementNoteModUpgrade"/>), once a start and off the game thread.
/// It goes with Element's own automatic updates: a player who turned them off
/// and a development build keep what they have.
/// </summary>
internal sealed class ElementNoteModUpgradeRuntime : IDisposable
{
  private readonly CancellationTokenSource _stop = new();

  public ElementNoteModUpgradeRuntime(Main main)
  {
    if (!UpdatesItself(main.Updates))
      return;
    ElementNoteModUpgrade upgrade = new(
      ElementNoteModPackages.Source(),
      ModsFolderElementNoteMod.Beside(main.Path),
      Kit.ApiVersion,
      main.Log
    );
    CancellationToken stop = _stop.Token;
    Task.Run(() => upgrade.RunAsync(stop));
  }

  private static bool UpdatesItself(IModUpdates updates) =>
    updates.AutomaticUpdates
    && updates.Status.State is not (ModUpdateState.Off or ModUpdateState.Development or ModUpdateState.Unknown);

  // Its files are left as they are: a move under way ends whole, and the next start goes on from there.
  public void Dispose() => _stop.Cancel();
}
