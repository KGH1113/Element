using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Element.Application.ElementNoteMod;
using Element.Updates;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>
/// The ElementNoteMod package from the latest GitHub release of ElementNote,
/// checked against the manifest published with it, the way Element's own
/// updates are:
/// <code>
/// ElementNoteMod.update.json
/// { "schemaVersion": 1, "version": "1.6.0",
///   "packages": { "macos": { "asset": "ElementNoteMod-macos.zip", "bytes": 1, "sha256": "…" }, "windows": { … } } }
/// </code>
/// </summary>
internal sealed class GitHubElementNoteModSource : IElementNoteModSource
{
  public const string ManifestAsset = "ElementNoteMod.update.json";
  private const int MaximumManifestBytes = 64 * 1024;
  private const long MaximumPackageBytes = 256L * 1024 * 1024;
  private static readonly TimeSpan ManifestTimeout = TimeSpan.FromSeconds(15);

  private readonly Uri _releases;
  private readonly string _platform;

  /// <param name="releases">The repository's releases, such as https://github.com/KGH1113/ElementNote/releases/.</param>
  /// <param name="platform">macos or windows.</param>
  public GitHubElementNoteModSource(Uri releases, string platform)
  {
    _releases = releases ?? throw new ArgumentNullException(nameof(releases));
    _platform = platform ?? throw new ArgumentNullException(nameof(platform));
  }

  public async Task FetchAsync(string archive, Action<long, long> progress, CancellationToken cancellation)
  {
    using HttpClient client = new() { Timeout = Timeout.InfiniteTimeSpan };
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Element-ElementNoteMod/1");
    string json;
    using (CancellationTokenSource manifest = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
    {
      manifest.CancelAfter(ManifestTimeout);
      json = await PackageDownload
        .TextAsync(
          client,
          new Uri(_releases, "latest/download/" + ManifestAsset),
          Trusts,
          MaximumManifestBytes,
          manifest.Token
        )
        .ConfigureAwait(false);
    }
    if (json == null)
      throw new FileNotFoundException("ElementNote has no release with ElementNoteMod yet.");
    (string version, string asset, long bytes, string sha256) = Package(json, _platform);
    progress?.Invoke(0, bytes);
    await PackageDownload
      .FileAsync(
        client,
        new Uri(_releases, "download/v" + version + "/" + asset),
        archive,
        bytes,
        Trusts,
        received => progress?.Invoke(received, bytes),
        cancellation
      )
      .ConfigureAwait(false);
    PackageChecksum.Verify(archive, sha256);
  }

  /// <summary>The release's version and <paramref name="platform"/>'s package, as the manifest names them.</summary>
  /// <exception cref="InvalidDataException">The manifest is unreadable, unsupported or names no fitting package.</exception>
  internal static (string Version, string Asset, long Bytes, string Sha256) Package(string json, string platform)
  {
    JObject root;
    try
    {
      root = JObject.Parse(json);
    }
    catch (JsonException exception)
    {
      throw new InvalidDataException("The ElementNoteMod manifest is not valid JSON.", exception);
    }
    string version = root.Value<string>("version");
    if (root.Value<int?>("schemaVersion") != 1 || !SemanticVersion.TryParse(version, out _))
      throw new InvalidDataException("The ElementNoteMod manifest is not supported.");
    if (root["packages"]?[platform] is not JObject entry)
      throw new InvalidDataException("The ElementNoteMod release has no " + platform + " package.");
    string asset = entry.Value<string>("asset");
    long bytes = entry.Value<long?>("bytes") ?? 0;
    string sha256 = entry.Value<string>("sha256");
    if (asset != "ElementNoteMod-" + platform + ".zip")
      throw new InvalidDataException("The ElementNoteMod manifest names an unexpected package: " + asset);
    if (bytes <= 0 || bytes > MaximumPackageBytes || !PackageChecksum.IsSha256(sha256))
      throw new InvalidDataException("The ElementNoteMod manifest's size or checksum is invalid.");
    return (version, asset, bytes, sha256);
  }

  // GitHub serves assets from github.com through a redirect to its content hosts.
  private static bool Trusts(Uri response) =>
    response != null
    && response.Scheme == Uri.UriSchemeHttps
    && (
      string.Equals(response.Host, "github.com", StringComparison.OrdinalIgnoreCase)
      || response.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase)
    );
}
