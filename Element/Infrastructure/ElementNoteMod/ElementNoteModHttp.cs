using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Element.Application.ElementNoteMod;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>
/// The web half of the ElementNoteMod install: a small text file and the
/// package, only from addresses the caller trusts, with every way that can
/// fail told apart for the player. A package download goes on from the bytes
/// already on disk, and stops as interrupted when nothing arrives for a while
/// instead of waiting forever.
/// </summary>
internal sealed class ElementNoteModHttp
{
  private const int BufferBytes = 81920;

  // Waiting for GitHub to start answering, and for the next bytes once it has.
  private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(20),
    StallTimeout = TimeSpan.FromSeconds(20);

  // A plain-HTTP page whose answer carries GitHub's clock, readable with no certificate.
  private static readonly Uri ClockPage = new("http://github.com/");

  private readonly Func<Uri, bool> _trusts;

  public ElementNoteModHttp(Func<Uri, bool> trusts) => _trusts = trusts ?? throw new ArgumentNullException(nameof(trusts));

  /// <summary>A small text file such as a release manifest, at most <paramref name="maximumBytes"/>, answered within <paramref name="timeout"/>.</summary>
  public async Task<string> TextAsync(Uri url, int maximumBytes, TimeSpan timeout, CancellationToken cancellation)
  {
    using HttpClient client = NewClient();
    using HttpRequestMessage request = new(HttpMethod.Get, url);
    using HttpResponseMessage response = await SendAsync(client, request, false, timeout, cancellation)
      .ConfigureAwait(false);
    RequireTrusted(response);
    if (!response.IsSuccessStatusCode)
      throw Refused(response);
    using Stream source = await ReadAsync(response, false, cancellation).ConfigureAwait(false);
    using MemoryStream buffer = new();
    if (await CopyAsync(source, buffer, maximumBytes, 0, null, null, cancellation).ConfigureAwait(false) < 0)
      throw new ElementNoteModException(ElementNoteModProblem.NotPublished, url + " is larger than a manifest can be.");
    return Encoding.UTF8.GetString(buffer.ToArray());
  }

  /// <summary>
  /// Writes <paramref name="url"/> to <paramref name="path"/>, which must end
  /// up <paramref name="bytes"/> long, going on from what is there already.
  /// <paramref name="progress"/> hears the bytes in the file and <paramref name="bytes"/>.
  /// </summary>
  public async Task FileAsync(
    Uri url,
    string path,
    long bytes,
    Action<long, long> progress,
    CancellationToken cancellation
  )
  {
    string folder = Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".";
    long have = File.Exists(path) ? new FileInfo(path).Length : 0;
    if (have > bytes)
      have = 0;
    progress?.Invoke(have, bytes);
    if (have == bytes)
      return;
    using HttpClient client = NewClient();
    for (int round = 0; ; round++)
    {
      using HttpRequestMessage request = new(HttpMethod.Get, url);
      if (have > 0)
        request.Headers.Range = new RangeHeaderValue(have, null);
      using HttpResponseMessage response = await SendAsync(client, request, have > 0, AnswerTimeout, cancellation)
        .ConfigureAwait(false);
      RequireTrusted(response);
      // What is here doesn't fit what GitHub has: from the beginning, once.
      if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable && round == 0)
      {
        have = 0;
        continue;
      }
      if (!response.IsSuccessStatusCode)
        throw Refused(response);
      bool resumed = have > 0 && response.StatusCode == HttpStatusCode.PartialContent;
      if (!resumed)
        have = 0;
      long? declared = response.Content.Headers.ContentLength;
      if (declared.HasValue && declared.Value != bytes - have)
        throw new ElementNoteModException(
          ElementNoteModProblem.Damaged,
          "GitHub's file is " + (declared.Value + have) + " bytes, not the " + bytes + " its manifest says."
        );
      using Stream source = await ReadAsync(response, resumed, cancellation).ConfigureAwait(false);
      using FileStream destination = Open(path, resumed, folder, bytes - have);
      long now = await CopyAsync(source, destination, bytes, have, progress, folder, cancellation).ConfigureAwait(false);
      if (now < 0)
        throw new ElementNoteModException(ElementNoteModProblem.Damaged, "The download is larger than its manifest says.");
      if (now < bytes)
        throw new ElementNoteModException(
          ElementNoteModProblem.Interrupted,
          "The download ended after " + now + " of " + bytes + " bytes."
        );
      return;
    }
  }

  private static HttpClient NewClient()
  {
    HttpClient client = new() { Timeout = Timeout.InfiniteTimeSpan };
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Element-ElementNoteMod/2");
    return client;
  }

  private async Task<HttpResponseMessage> SendAsync(
    HttpClient client,
    HttpRequestMessage request,
    bool started,
    TimeSpan timeout,
    CancellationToken cancellation
  )
  {
    using CancellationTokenSource answer = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
    answer.CancelAfter(timeout);
    try
    {
      return await client
        .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, answer.Token)
        .ConfigureAwait(false);
    }
    catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
    {
      throw;
    }
    catch (OperationCanceledException late)
    {
      throw new ElementNoteModException(
        started ? ElementNoteModProblem.Interrupted : ElementNoteModProblem.SiteBlocked,
        "GitHub didn't answer within " + timeout.TotalSeconds + " seconds.",
        late
      );
    }
    catch (Exception error) when (IsNetwork(error))
    {
      throw await NetworkAsync(error, started, cancellation).ConfigureAwait(false);
    }
  }

  private async Task<Stream> ReadAsync(HttpResponseMessage response, bool started, CancellationToken cancellation)
  {
    try
    {
      return await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
    }
    catch (Exception error) when (IsNetwork(error))
    {
      throw await NetworkAsync(error, started, cancellation).ConfigureAwait(false);
    }
  }

  // Copies at most limit bytes; the total after the copy, or -1 when more came.
  private async Task<long> CopyAsync(
    Stream source,
    Stream destination,
    long limit,
    long start,
    Action<long, long> progress,
    string folder,
    CancellationToken cancellation
  )
  {
    byte[] buffer = new byte[BufferBytes];
    long total = start;
    while (true)
    {
      int read = await ReadWithinAsync(source, buffer, cancellation).ConfigureAwait(false);
      if (read <= 0)
        return total;
      total += read;
      if (total > limit)
        return -1;
      try
      {
        await destination.WriteAsync(buffer, 0, read, cancellation).ConfigureAwait(false);
      }
      catch (Exception error) when (folder != null && ElementNoteModErrors.Writing(error, folder, limit - total + read) is { } known)
      {
        throw known;
      }
      progress?.Invoke(total, limit);
    }
  }

  // The next bytes, or interrupted when none come for a while: a stalled read is let go of.
  private async Task<int> ReadWithinAsync(Stream source, byte[] buffer, CancellationToken cancellation)
  {
    Task<int> read;
    try
    {
      read = source.ReadAsync(buffer, 0, buffer.Length, cancellation);
    }
    catch (Exception error) when (IsNetwork(error))
    {
      throw await NetworkAsync(error, true, cancellation).ConfigureAwait(false);
    }
    using (CancellationTokenSource stall = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
    {
      Task first = await Task.WhenAny(read, Task.Delay(StallTimeout, stall.Token)).ConfigureAwait(false);
      if (first != read)
      {
        cancellation.ThrowIfCancellationRequested();
        source.Dispose();
        _ = read.ContinueWith(
          stopped => stopped.Exception,
          CancellationToken.None,
          TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
          TaskScheduler.Default
        );
        throw new ElementNoteModException(
          ElementNoteModProblem.Interrupted,
          "No bytes arrived for " + StallTimeout.TotalSeconds + " seconds."
        );
      }
      stall.Cancel();
    }
    try
    {
      return await read.ConfigureAwait(false);
    }
    catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception error) when (IsNetwork(error))
    {
      throw await NetworkAsync(error, true, cancellation).ConfigureAwait(false);
    }
  }

  private static FileStream Open(string path, bool append, string folder, long neededBytes)
  {
    try
    {
      return new FileStream(
        path,
        append ? FileMode.Append : FileMode.Create,
        FileAccess.Write,
        FileShare.None,
        BufferBytes,
        true
      );
    }
    catch (Exception error) when (ElementNoteModErrors.Writing(error, folder, neededBytes) is { } known)
    {
      throw known;
    }
  }

  private void RequireTrusted(HttpResponseMessage response)
  {
    Uri final = response.RequestMessage?.RequestUri;
    if (!_trusts(final))
      throw new ElementNoteModException(
        ElementNoteModProblem.SiteBlocked,
        "The download was sent to an address that isn't GitHub's: " + final
      );
  }

  /// <summary>What GitHub's answer means: nothing there, a wait, a refusal or something else.</summary>
  internal static ElementNoteModException Refused(HttpResponseMessage response)
  {
    int status = (int)response.StatusCode;
    string answer = "GitHub answered " + status + " " + response.ReasonPhrase + " for " + response.RequestMessage?.RequestUri;
    if (status is 404 or 410)
      return new ElementNoteModException(ElementNoteModProblem.NotPublished, answer);
    DateTime? retryAt = RetryAt(response);
    if (status == 429 || status >= 500 || (status == 403 && retryAt != null))
      return new ElementNoteModException(
        new ElementNoteModFailure(ElementNoteModProblem.SiteTrouble) { RetryAt = retryAt },
        answer
      );
    if (status == 403)
      return new ElementNoteModException(ElementNoteModProblem.SiteBlocked, answer);
    return new ElementNoteModException(new ElementNoteModFailure(ElementNoteModProblem.Unknown) { Details = answer }, answer);
  }

  // When GitHub said to come back: Retry-After, or the reset of a used-up rate limit.
  private static DateTime? RetryAt(HttpResponseMessage response)
  {
    RetryConditionHeaderValue retry = response.Headers.RetryAfter;
    if (retry?.Delta is TimeSpan delta)
      return DateTime.UtcNow + delta;
    if (retry?.Date is DateTimeOffset date)
      return date.UtcDateTime;
    if (
      response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining)
      && remaining.FirstOrDefault() == "0"
      && response.Headers.TryGetValues("X-RateLimit-Reset", out var reset)
      && long.TryParse(reset.FirstOrDefault(), out long seconds)
    )
      return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
    return null;
  }

  private static bool IsNetwork(Exception error) =>
    error
      is HttpRequestException
        or WebException
        or SocketException
        or IOException
        or AuthenticationException
        or TimeoutException
        or ObjectDisposedException;

  // A failed connection: a certificate this PC's clock can't read, or a site that can't be reached.
  private static async Task<ElementNoteModException> NetworkAsync(
    Exception error,
    bool started,
    CancellationToken cancellation
  )
  {
    if (IsCertificate(error))
      return await ClockIsOffAsync(cancellation).ConfigureAwait(false)
        ? new ElementNoteModException(
          ElementNoteModProblem.ClockWrong,
          "GitHub's certificate doesn't fit this PC's clock.",
          error
        )
        : new ElementNoteModException(
          ElementNoteModProblem.SiteBlocked,
          "A secure connection to GitHub couldn't be made.",
          error
        );
    return started
      ? new ElementNoteModException(ElementNoteModProblem.Interrupted, "The download stopped.", error)
      : new ElementNoteModException(ElementNoteModProblem.SiteBlocked, "GitHub couldn't be reached.", error);
  }

  private static bool IsCertificate(Exception error)
  {
    for (Exception current = error; current != null; current = current.InnerException)
    {
      if (current is AuthenticationException)
        return true;
      if (current is WebException web && web.Status is WebExceptionStatus.TrustFailure or WebExceptionStatus.SecureChannelFailure)
        return true;
      string message = current.Message ?? "";
      if (
        message.IndexOf("certificate", StringComparison.OrdinalIgnoreCase) >= 0
        || message.IndexOf("UNITYTLS", StringComparison.OrdinalIgnoreCase) >= 0
      )
        return true;
    }
    return false;
  }

  // Whether this PC's clock is more than half a day off GitHub's. False when it can't be told.
  private static async Task<bool> ClockIsOffAsync(CancellationToken cancellation)
  {
    try
    {
      using HttpClientHandler handler = new() { AllowAutoRedirect = false };
      using HttpClient client = new(handler) { Timeout = TimeSpan.FromSeconds(6) };
      using HttpResponseMessage response = await client
        .GetAsync(ClockPage, HttpCompletionOption.ResponseHeadersRead, cancellation)
        .ConfigureAwait(false);
      DateTimeOffset? date = response.Headers.Date;
      return date.HasValue && Math.Abs((date.Value.UtcDateTime - DateTime.UtcNow).TotalHours) > 12;
    }
    catch (Exception error) when (!(error is OperationCanceledException && cancellation.IsCancellationRequested))
    {
      return false;
    }
  }
}
