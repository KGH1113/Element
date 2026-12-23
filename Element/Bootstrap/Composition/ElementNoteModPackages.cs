using System;
using System.IO;
using Element.Application.ElementNoteMod;
using Element.Infrastructure.ElementNoteMod;
using ElementKit;
using UnityEngine;

namespace Element.Bootstrap.Composition;

/// <summary>Where ElementNoteMod comes from on this PC, for the move window and the quiet upgrade.</summary>
internal static class ElementNoteModPackages
{
  /// <summary>
  /// A package to install instead of the real source: a path to an
  /// ElementNoteMod-&lt;os&gt;.zip, for trying both on a development PC.
  /// </summary>
  private const string PackageOverride = "ELEMENT_ELEMENTNOTEMOD_PACKAGE";

  /// <summary>The latest GitHub release of ElementNote, or the override's package.</summary>
  public static IElementNoteModSource Source()
  {
    string package = Environment.GetEnvironmentVariable(PackageOverride);
    if (!string.IsNullOrEmpty(package) && File.Exists(package))
      return new LocalElementNoteModSource(package, null, Kit.ApiVersion);
    string platform = UnityEngine.Application.platform switch
    {
      RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor => "windows",
      RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor => "macos",
      // ElementNoteMod is built for Windows and macOS only.
      _ => null,
    };
    return new GitHubElementNoteModSource(new Uri("https://github.com/KGH1113/ElementNote/releases/"), platform);
  }
}
