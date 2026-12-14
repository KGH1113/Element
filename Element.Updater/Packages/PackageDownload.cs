using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Element.Updates;

/// <summary>
/// Downloads a published file: only from addresses the caller trusts after
/// redirects, never more than it was told to expect, and reporting how much
/// arrived so far. Element's updates and the ElementNoteMod it installs both use it.
/// </summary>
internal static class PackageDownload
{
  private const int BufferBytes = 81920;

  /// <summary>A small text file such as a release manifest; null when it isn't published (404).</summary>
  public static async Task<string> TextAsync(
    HttpClient client,
    Uri url,
    Func<Uri, bool> trusts,
    int maximumBytes,
    CancellationToken cancellation
  )
  {
    using HttpResponseMessage response = await client
      .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellation)
      .ConfigureAwait(false);
    RequireTrusted(response, trusts);
    if (response.StatusCode == HttpStatusCode.NotFound)
      return null;
    response.EnsureSuccessStatusCode();
    using Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
    using MemoryStream buffer = new();
    await CopyAsync(stream, buffer, maximumBytes, null, cancellation).ConfigureAwait(false);
    return Encoding.UTF8.GetString(buffer.ToArray());
  }

  /// <summary>
  /// Writes <paramref name="url"/> to a new file at <paramref name="path"/>; it
  /// must be exactly <paramref name="bytes"/> long. <paramref name="progress"/>
  /// hears the bytes received so far, from the download's thread.
  /// </summary>
  public static async Task FileAsync(
    HttpClient client,
    Uri url,
    string path,
    long bytes,
    Func<Uri, bool> trusts,
    Action<long> progress,
    CancellationToken cancellation
  )
  {
    using HttpResponseMessage response = await client
      .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellation)
      .ConfigureAwait(false);
    RequireTrusted(response, trusts);
    response.EnsureSuccessStatusCode();
    long? declared = response.Content.Headers.ContentLength;
    if (declared.HasValue && declared.Value != bytes)
      throw new InvalidDataException("The package size does not match its manifest.");
    using Stream source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
    using FileStream destination = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferBytes, true);
    if (await CopyAsync(source, destination, bytes, progress, cancellation).ConfigureAwait(false) != bytes)
      throw new InvalidDataException("The package download is incomplete.");
  }

  /// <summary>Copies at most <paramref name="limit"/> bytes, telling <paramref name="progress"/> the total after each block.</summary>
  public static async Task<long> CopyAsync(
    Stream source,
    Stream destination,
    long limit,
    Action<long> progress,
    CancellationToken cancellation
  )
  {
    byte[] buffer = new byte[BufferBytes];
    long total = 0;
    int read;
    while ((read = await source.ReadAsync(buffer, 0, buffer.Length, cancellation).ConfigureAwait(false)) > 0)
    {
      total += read;
      if (total > limit)
        throw new InvalidDataException("The download is larger than its manifest allows.");
      await destination.WriteAsync(buffer, 0, read, cancellation).ConfigureAwait(false);
      progress?.Invoke(total);
    }
    return total;
  }

  private static void RequireTrusted(HttpResponseMessage response, Func<Uri, bool> trusts)
  {
    Uri final = response.RequestMessage?.RequestUri;
    if (!trusts(final))
      throw new InvalidDataException("The download was redirected to an untrusted address: " + final);
  }
}
