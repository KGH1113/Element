using System;
using System.Threading;
using System.Threading.Tasks;

namespace Element.Application.ElementNoteMod;

/// <summary>
/// Where the ElementNoteMod package comes from: a GitHub release of ElementNote,
/// or a copy Element's own update carries. Either hands over the package zip
/// it checked, as a file.
/// </summary>
internal interface IElementNoteModSource
{
  /// <summary>
  /// Writes the package to <paramref name="archive"/>, a file that doesn't exist
  /// yet, after checking it is the package that was published.
  /// <paramref name="progress"/> hears the bytes received and the bytes in all,
  /// from a worker thread. Throws when the package can't be had.
  /// </summary>
  Task FetchAsync(string archive, Action<long, long> progress, CancellationToken cancellation);
}
