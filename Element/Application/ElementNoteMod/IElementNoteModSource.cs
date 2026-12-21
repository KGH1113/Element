using System;
using System.Threading;
using System.Threading.Tasks;

namespace Element.Application.ElementNoteMod;

/// <summary>
/// Where the ElementNoteMod package comes from: the latest GitHub release of
/// ElementNote, or a package on this PC. All three steps run on a worker
/// thread and throw <see cref="ElementNoteModException"/> for a cause they know.
/// </summary>
internal interface IElementNoteModSource
{
  /// <summary>Which package to get.</summary>
  Task<ElementNoteModPackage> FindAsync(CancellationToken cancellation);

  /// <summary>
  /// Writes <paramref name="package"/> to <paramref name="archive"/>, going on
  /// from the bytes already there. <paramref name="progress"/> hears the bytes
  /// in the file and the bytes in all. A download that stopped partway throws
  /// <see cref="ElementNoteModProblem.Interrupted"/> and keeps what arrived.
  /// </summary>
  Task DownloadAsync(
    ElementNoteModPackage package,
    string archive,
    Action<long, long> progress,
    CancellationToken cancellation
  );

  /// <summary>Throws <see cref="ElementNoteModProblem.Damaged"/> unless <paramref name="archive"/> is the package published.</summary>
  void Verify(ElementNoteModPackage package, string archive);
}
