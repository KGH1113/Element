using System;
using System.Collections.Generic;
using System.IO;
using Element.Application.Images;
using Element.Domain.Overlay.Images;
using Element.Infrastructure.Platform;

namespace Element.Infrastructure.Storage
{

/// <summary>
/// The image files copied into the mod's Images folder, which survives updates.
/// The folder is listed on demand (names, sizes and write times only); the
/// pictures themselves are read by whoever draws them.
/// </summary>
internal sealed class OverlayImageFolder : IOverlayImageLibrary
{
  private const int HeadBytes = 256 * 1024;

  private readonly string _folder;
  private readonly IFilePicker _picker;
  private readonly Action<string, Exception> _error;
  private readonly Dictionary<string, long> _stamps = new(StringComparer.OrdinalIgnoreCase);
  private readonly List<string> _names = new();
  private bool _read;

  public OverlayImageFolder(string folder, IFilePicker picker, Action<string, Exception> error)
  {
    _folder = folder;
    _picker = picker;
    _error = error ?? ((_, _) => { });
  }

  public int Revision { get; private set; }

  public IReadOnlyList<string> Names
  {
    get
    {
      EnsureRead();
      return _names;
    }
  }

  public bool CanPickFiles => _picker != null;

  public void Refresh()
  {
    _read = false;
    EnsureRead();
  }

  public OverlayImageImport ImportFiles(string title)
  {
    OverlayImageImport result = new();
    if (_picker == null)
    {
      result.Cancelled = true;
      OpenFolder();
      return result;
    }
    IReadOnlyList<string> paths;
    try
    {
      paths = _picker.Pick(title);
    }
    catch (Exception exception)
    {
      _error("Open the image file dialog", exception);
      result.Cancelled = true;
      OpenFolder();
      return result;
    }
    if (paths == null || paths.Count == 0)
    {
      result.Cancelled = true;
      return result;
    }
    foreach (string path in paths)
      Import(path, result);
    Refresh();
    return result;
  }

  public void OpenFolder()
  {
    try
    {
      Directory.CreateDirectory(_folder);
      UnityEngine.Application.OpenURL(new Uri(_folder + Path.DirectorySeparatorChar).AbsoluteUri);
    }
    catch (Exception exception)
    {
      _error("Open the Images folder", exception);
    }
  }

  public string PathOf(string name)
  {
    if (!Safe(name))
      return null;
    EnsureRead();
    return _stamps.ContainsKey(name) ? Path.Combine(_folder, name) : null;
  }

  public long Stamp(string name)
  {
    EnsureRead();
    return name != null && _stamps.TryGetValue(name, out long stamp) ? stamp : 0;
  }

  public bool TryRead(string name, out byte[] bytes)
  {
    bytes = null;
    string path = PathOf(name);
    if (path == null)
      return false;
    try
    {
      bytes = File.ReadAllBytes(path);
      return true;
    }
    catch (Exception exception)
    {
      _error("Read the image " + name, exception);
      return false;
    }
  }

  public string Store(string preferredName, byte[] bytes)
  {
    if (bytes == null || bytes.Length == 0)
      return null;
    string name = Path.GetFileName(preferredName ?? string.Empty);
    if (!OverlayImageFiles.IsImageName(name))
      name = "Image.png";
    try
    {
      Directory.CreateDirectory(_folder);
      string same = FindSame(bytes);
      if (same != null)
        return same;
      string target = FreeTarget(name);
      File.WriteAllBytes(target, bytes);
      Refresh();
      return Path.GetFileName(target);
    }
    catch (Exception exception)
    {
      _error("Store the image " + name, exception);
      return null;
    }
  }

  private void Import(string source, OverlayImageImport result)
  {
    string name = Path.GetFileName(source);
    byte[] bytes;
    try
    {
      FileInfo info = new(source);
      if (!OverlayImageFiles.IsImageName(source) || !info.Exists)
      {
        result.Unreadable.Add(name);
        return;
      }
      if (info.Length > OverlayImageFiles.MostBytes)
      {
        result.TooLarge.Add(name);
        return;
      }
      bytes = File.ReadAllBytes(source);
    }
    catch (Exception exception)
    {
      _error("Read the image " + name, exception);
      result.Failed.Add(name);
      return;
    }
    if (!OverlayImageFiles.TryReadSize(bytes, Math.Min(bytes.Length, HeadBytes), out int width, out int height))
    {
      result.Unreadable.Add(name);
      return;
    }
    if (!OverlayImageFiles.Fits(width, height))
    {
      result.TooLarge.Add(name);
      return;
    }
    string stored = Store(name, bytes);
    if (stored == null)
      result.Failed.Add(name);
    else
      result.Added.Add(stored);
  }

  // The name of an image in the folder with exactly these bytes; null for none.
  private string FindSame(byte[] bytes)
  {
    EnsureRead();
    foreach (string name in _names)
    {
      string path = Path.Combine(_folder, name);
      try
      {
        FileInfo info = new(path);
        if (info.Length != bytes.Length)
          continue;
        if (SameBytes(File.ReadAllBytes(path), bytes))
          return name;
      }
      catch (IOException) { }
      catch (UnauthorizedAccessException) { }
    }
    return null;
  }

  // A path for a new file of this name: "Badge (2).png" when "Badge.png" is taken.
  private string FreeTarget(string name)
  {
    string stem = Path.GetFileNameWithoutExtension(name);
    string extension = Path.GetExtension(name);
    string target = Path.Combine(_folder, name);
    for (int copy = 2; File.Exists(target); copy++)
      target = Path.Combine(_folder, stem + " (" + copy + ")" + extension);
    return target;
  }

  private static bool SameBytes(byte[] a, byte[] b)
  {
    if (a.Length != b.Length)
      return false;
    for (int i = 0; i < a.Length; i++)
      if (a[i] != b[i])
        return false;
    return true;
  }

  // A plain file name: nothing that reaches outside the folder.
  private static bool Safe(string name) =>
    !string.IsNullOrEmpty(name)
    && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
    && name != "."
    && name != ".."
    && OverlayImageFiles.IsImageName(name);

  private void EnsureRead()
  {
    if (_read)
      return;
    _read = true;
    Dictionary<string, long> stamps = new(StringComparer.OrdinalIgnoreCase);
    try
    {
      if (Directory.Exists(_folder))
        foreach (string path in Directory.GetFiles(_folder))
        {
          string name = Path.GetFileName(path);
          if (!OverlayImageFiles.IsImageName(name) || name.StartsWith(".", StringComparison.Ordinal))
            continue;
          FileInfo info = new(path);
          stamps[name] = info.LastWriteTimeUtc.Ticks ^ (info.Length << 1);
        }
    }
    catch (Exception exception)
    {
      _error("Read the Images folder", exception);
    }
    if (Same(stamps))
      return;
    _stamps.Clear();
    foreach (KeyValuePair<string, long> stamp in stamps)
      _stamps[stamp.Key] = stamp.Value;
    _names.Clear();
    _names.AddRange(stamps.Keys);
    _names.Sort(StringComparer.OrdinalIgnoreCase);
    Revision++;
  }

  private bool Same(Dictionary<string, long> stamps)
  {
    if (stamps.Count != _stamps.Count)
      return false;
    foreach (KeyValuePair<string, long> stamp in stamps)
      if (!_stamps.TryGetValue(stamp.Key, out long known) || known != stamp.Value)
        return false;
    return true;
  }
}

}
