using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Element.Editor
{
  public static class FontBundleBuilder
  {
    internal const string BundleName = "elementfont";

    [MenuItem("Element/Build Font Bundles")]
    public static void BuildAll()
    {
      FontAssetGenerator.GenerateAll();
      BuildPlatforms("Font", BundleName, FontAssetGenerator.PrimaryAssetPath, FontAssetGenerator.KoreanAssetPath);
    }

    [MenuItem("Element/Build Key Viewer Rain Bundles")]
    public static void BuildRain()
    {
      BuildPlatforms("Rain", "elementrain", "Assets/KeyViewerRain.shader");
    }

    private static void BuildPlatforms(string folder, string bundleName, params string[] assets)
    {
      string projectRoot =
        Directory.GetParent(UnityEngine.Application.dataPath)?.FullName
        ?? throw new InvalidOperationException("Unity project root could not be resolved.");
      string repositoryRoot =
        Directory.GetParent(projectRoot)?.FullName
        ?? throw new InvalidOperationException("Repository root could not be resolved.");
      string runtimeRoot = Path.Combine(repositoryRoot, "Element", "Assets", folder);
      string scratchRoot = Path.Combine(projectRoot, "Library", "Element" + folder + "Bundles");

      AssetBundleBuild definition = new() { assetBundleName = bundleName, assetNames = assets };

      BuildOne(definition, scratchRoot, runtimeRoot, "Windows", BuildTarget.StandaloneWindows64);
      BuildOne(definition, scratchRoot, runtimeRoot, "Linux", BuildTarget.StandaloneLinux64);
      BuildOne(definition, scratchRoot, runtimeRoot, "Mac", BuildTarget.StandaloneOSX);

      AssetDatabase.Refresh();
      Debug.Log("Element " + folder + " bundles were built at " + runtimeRoot);
    }

    private static void BuildOne(
      AssetBundleBuild definition,
      string scratchRoot,
      string runtimeRoot,
      string platformDirectory,
      BuildTarget target
    )
    {
      string scratchDirectory = Path.Combine(scratchRoot, platformDirectory);
      Directory.CreateDirectory(scratchDirectory);

      AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
        scratchDirectory,
        new[] { definition },
        BuildAssetBundleOptions.ChunkBasedCompression,
        target
      );
      if (manifest == null)
        throw new InvalidOperationException("AssetBundle build failed for " + target);

      string source = Path.Combine(scratchDirectory, definition.assetBundleName);
      if (!File.Exists(source))
        throw new FileNotFoundException("Built AssetBundle was not found.", source);

      string destinationDirectory = Path.Combine(runtimeRoot, platformDirectory);
      Directory.CreateDirectory(destinationDirectory);
      File.Copy(source, Path.Combine(destinationDirectory, definition.assetBundleName), true);
    }
  }
}
