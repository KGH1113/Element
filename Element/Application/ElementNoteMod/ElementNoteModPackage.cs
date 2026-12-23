namespace Element.Application.ElementNoteMod;

/// <summary>The ElementNoteMod package a release offers this PC, as its manifest names it.</summary>
internal sealed class ElementNoteModPackage
{
  public ElementNoteModPackage(
    string version,
    string location,
    long bytes,
    string sha256,
    long unpackedBytes,
    int? elementKit,
    bool updatesItself = false
  )
  {
    Version = version;
    Location = location;
    Bytes = bytes;
    Sha256 = sha256;
    UnpackedBytes = unpackedBytes;
    ElementKit = elementKit;
    UpdatesItself = updatesItself;
  }

  /// <summary>ElementNoteMod's version, such as "1.7.0".</summary>
  public string Version { get; }

  /// <summary>Where its source finds it: the release asset's name, or a file on this PC.</summary>
  public string Location { get; }

  /// <summary>The package's size.</summary>
  public long Bytes { get; }

  /// <summary>Its SHA-256 in hex; null for a local package taken as it is.</summary>
  public string Sha256 { get; }

  /// <summary>What it unpacks to; 0 when the release doesn't say.</summary>
  public long UnpackedBytes { get; }

  /// <summary>The ElementKit version ElementNoteMod was built with; null when the release doesn't say (built before ApiVersion 1).</summary>
  public int? ElementKit { get; }

  /// <summary>Whether it brings its own updater: every release after 1.0.0.</summary>
  public bool UpdatesItself { get; }
}
