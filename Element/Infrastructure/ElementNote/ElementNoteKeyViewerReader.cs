using System;
using System.IO;
using Element.Domain.KeyViewer.Import;

namespace Element.Infrastructure.ElementNote;

/// <summary>
/// Reads ElementNote key viewers from a file: the app's own store.json or a
/// preset the player saved, and puts the pictures and fonts they use into
/// Element's Images and Fonts folders.
/// </summary>
internal static class ElementNoteKeyViewerReader
{
  private const string AppFolder = "io.github.kgh1113.elementnote";
  private const string StoreFile = "store.json";

  /// <summary>Where ElementNote keeps its key viewers on this PC.</summary>
  public static string StorePath()
  {
    string data =
      Environment.OSVersion.Platform == PlatformID.Win32NT
        ? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
        : Path.Combine(
          Environment.GetFolderPath(Environment.SpecialFolder.Personal),
          UnityEngine.Application.platform == UnityEngine.RuntimePlatform.OSXPlayer
            ? Path.Combine("Library", "Application Support")
            : Path.Combine(".local", "share")
        );
    return Path.Combine(data, AppFolder, StoreFile);
  }

  /// <summary>The key viewers in ElementNote's store.json on this PC.</summary>
  public static ElementNoteImport ReadStore() => Read(StorePath());

  /// <summary>The key viewers in a store.json, a preset or a single viewer's preset.</summary>
  public static ElementNoteImport Read(string path)
  {
    if (string.IsNullOrEmpty(path) || !File.Exists(path))
      return ElementNoteImport.Failed(ElementNoteImportProblem.Missing);
    string json;
    try
    {
      json = File.ReadAllText(path);
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
    {
      return ElementNoteImport.Failed(ElementNoteImportProblem.Unreadable);
    }
    return ElementNoteConverter.FromJson(json);
  }

  /// <summary>
  /// Puts the import's pictures and fonts into <paramref name="imagesFolder"/>
  /// and <paramref name="fontsFolder"/>. A file already there under the same
  /// name stays. Files that can't be brought are named in the import's dropped list.
  /// </summary>
  public static void SaveFiles(ElementNoteImport import, string imagesFolder, string fontsFolder)
  {
    foreach (ElementNoteImportFile file in import.Files)
    {
      string folder = file.Kind == ElementNoteImportFileKind.Font ? fontsFolder : imagesFolder;
      string target = Path.Combine(folder, file.Name);
      try
      {
        if (File.Exists(target))
          continue;
        Directory.CreateDirectory(folder);
        if (file.Bytes != null)
          File.WriteAllBytes(target, file.Bytes);
        else if (File.Exists(file.SourcePath))
          File.Copy(file.SourcePath, target);
        else
          import.Dropped.Add("missing file " + file.Name);
      }
      catch (Exception error) when (error is IOException or UnauthorizedAccessException)
      {
        import.Dropped.Add("unsaved file " + file.Name);
      }
    }
  }
}
