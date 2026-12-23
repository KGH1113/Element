using System;
using System.IO;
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
/// { "schemaVersion": 1, "version": "1.7.0", "elementKit": 1,
///   "packages": { "macos": { "asset": "ElementNoteMod-macos.zip", "bytes": 1, "sha256": "…",
///                            "runtimePath": "ElementNoteMod/Runtime/versions/1.7.0", "unpackedBytes": 1 },
///                 "windows": { … } } }
/// </code>
/// <c>elementKit</c> is the ElementKit version ElementNoteMod was built with;
/// a release without it was built before ElementKit 1 and isn't installed.
/// <c>runtimePath</c> is what ElementNoteMod's own updater takes; 1.0.0 had neither.
/// </summary>
internal sealed class GitHubElementNoteModSource : IElementNoteModSource
{
  public const string ManifestAsset = "ElementNoteMod.update.json";
  private const int MaximumManifestBytes = 64 * 1024;
  private const long MaximumPackageBytes = 256L * 1024 * 1024;
  private static readonly TimeSpan ManifestTimeout = TimeSpan.FromSeconds(15);

  private readonly Uri _releases;
  private readonly string _platform;
  private readonly ElementNoteModHttp _http = new(Trusts);

  /// <param name="releases">The repository's releases, such as https://github.com/KGH1113/ElementNote/releases/.</param>
  /// <param name="platform">macos or windows; null on a system ElementNoteMod has no package for.</param>
  public GitHubElementNoteModSource(Uri releases, string platform)
  {
    _releases = releases ?? throw new ArgumentNullException(nameof(releases));
    _platform = platform;
  }

  public async Task<ElementNoteModPackage> FindAsync(CancellationToken cancellation)
  {
    if (_platform == null)
      throw new ElementNoteModException(ElementNoteModProblem.NotPublished, "ElementNoteMod has no package for this system.");
    string json = await _http
      .TextAsync(new Uri(_releases, "latest/download/" + ManifestAsset), MaximumManifestBytes, ManifestTimeout, cancellation)
      .ConfigureAwait(false);
    return Package(json, _platform);
  }

  public Task DownloadAsync(
    ElementNoteModPackage package,
    string archive,
    Action<long, long> progress,
    CancellationToken cancellation
  ) =>
    _http.FileAsync(
      new Uri(_releases, "download/v" + Tag(package.Version) + "/" + package.Location),
      archive,
      package.Bytes,
      progress,
      cancellation
    );

  public void Verify(ElementNoteModPackage package, string archive) => PackageCheck.Verify(package, archive);

  /// <summary>
  /// The release's package for <paramref name="platform"/>, as the manifest
  /// names it. A manifest of a newer kind throws <see cref="ElementNoteModProblem.ElementTooOld"/>;
  /// one that is broken or names no fitting package, <see cref="ElementNoteModProblem.NotPublished"/>.
  /// </summary>
  internal static ElementNoteModPackage Package(string json, string platform)
  {
    JObject root;
    try
    {
      root = JObject.Parse(json);
    }
    catch (JsonException exception)
    {
      throw Unpublished("The ElementNoteMod manifest is not valid JSON.", exception);
    }
    int? schema = Read<int>(root, "schemaVersion");
    if (schema > 1)
      throw new ElementNoteModException(
        ElementNoteModProblem.ElementTooOld,
        "The ElementNoteMod manifest is schema " + schema + "; this Element reads schema 1."
      );
    string version = Text(root, "version");
    if (schema != 1 || !SemanticVersion.TryParse(version, out _))
      throw Unpublished("The ElementNoteMod manifest is not supported.");
    if (root["packages"]?[platform] is not JObject entry)
      throw Unpublished("The ElementNoteMod release has no " + platform + " package.");
    string asset = Text(entry, "asset");
    long bytes = Read<long>(entry, "bytes") ?? 0;
    string sha256 = Text(entry, "sha256");
    if (asset != "ElementNoteMod-" + platform + ".zip")
      throw Unpublished("The ElementNoteMod manifest names an unexpected package: " + asset);
    if (bytes <= 0 || bytes > MaximumPackageBytes || !PackageChecksum.IsSha256(sha256))
      throw Unpublished("The ElementNoteMod manifest's size or checksum is invalid.");
    long unpacked = Math.Max(0, Read<long>(entry, "unpackedBytes") ?? 0);
    return new ElementNoteModPackage(
      version,
      asset,
      bytes,
      sha256,
      unpacked,
      Read<int>(root, "elementKit"),
      updatesItself: !string.IsNullOrEmpty(Text(entry, "runtimePath"))
    );
  }

  // The release's tag is v and the version; a version written with its v gets it once.
  private static string Tag(string version) => version.TrimStart('v', 'V');

  private static ElementNoteModException Unpublished(string message, Exception inner = null) =>
    new(ElementNoteModProblem.NotPublished, message, inner);

  private static string Text(JObject json, string name) => json[name]?.Type == JTokenType.String ? (string)json[name] : null;

  private static T? Read<T>(JObject json, string name)
    where T : struct
  {
    JToken token = json[name];
    if (token == null || token.Type != JTokenType.Integer)
      return null;
    try
    {
      return token.ToObject<T>();
    }
    catch (Exception exception) when (exception is OverflowException or FormatException or InvalidCastException or ArgumentException)
    {
      return null;
    }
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
