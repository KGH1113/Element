using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Element.Application.Images;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Images;
using Element.Presentation.Ui.Widgets;
using UnityEngine;
using UnityEngine.Networking;

namespace Element.Presentation.Overlay.Images;

/// <summary>
/// The images shapes are filled with, read from the Images folder the first
/// time something draws with them. The game's thread never decodes or
/// prepares a picture: Unity decodes it in the background, a worker thread
/// readies it (<see cref="OverlayImageProcessing"/>), and the game's thread
/// only hands the finished levels to the GPU, one image a frame. Images the
/// layouts name are read as soon as the layouts are known, so a condition
/// that switches to another image during play finds it ready; images nothing
/// uses any more give their textures back once editing ends.
/// </summary>
internal sealed class OverlayImages : IDisposable
{
  private const int HeadBytes = 256 * 1024;

  private readonly Dictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);
  private readonly List<Entry> _working = new();
  private readonly HashSet<string> _keep = new(StringComparer.OrdinalIgnoreCase);
  private int _libraryRevision = -1;

  /// <summary>The Images folder; null until the overlay has one.</summary>
  public IOverlayImageLibrary Library { get; private set; }

  /// <summary>Changes whenever an image becomes ready, goes, or turns out missing: what draws it looks again.</summary>
  public int Version { get; private set; }

  /// <summary>
  /// Reads, decodes and readies each image at once on the calling thread: for
  /// the UI checks, which render without frames passing.
  /// </summary>
  public bool Immediate { get; set; }

  public void Use(IOverlayImageLibrary library)
  {
    Library = library;
    _libraryRevision = -1;
    foreach (Entry entry in _entries.Values)
      Restart(entry);
    Version++;
  }

  /// <summary>The image of <paramref name="name"/>, read in the background the first time; null for no name.</summary>
  public OverlayImage Get(string name)
  {
    if (string.IsNullOrEmpty(name))
      return null;
    if (!_entries.TryGetValue(name, out Entry entry))
    {
      entry = new Entry(name);
      _entries[name] = entry;
      Restart(entry);
    }
    else if (entry.Stage == Stage.Released)
      Restart(entry);
    return entry.Image;
  }

  /// <summary>
  /// Reads every image <paramref name="layouts"/> name now, and gives back the
  /// textures of the others. Call when nothing else draws them: after editing.
  /// </summary>
  public void Retain(IEnumerable<OverlayLayoutSettings> layouts, IEnumerable<string> alsoUsed = null)
  {
    _keep.Clear();
    OverlayImageUse.Collect(layouts, _keep);
    if (alsoUsed != null)
      foreach (var image in alsoUsed)
        if (!string.IsNullOrEmpty(image))
          _keep.Add(image);
    foreach (string name in _keep)
      Get(name);
    bool released = false;
    foreach (Entry entry in _entries.Values)
    {
      if (_keep.Contains(entry.Image.Name) || entry.Stage != Stage.Done || entry.Image.Texture == null)
        continue;
      UiFactory.Destroy(entry.Image.Texture);
      entry.Image.Texture = null;
      entry.Image.Mask = null;
      entry.Image.Status = OverlayImageStatus.Loading;
      entry.Stage = Stage.Released;
      released = true;
    }
    if (released)
      Version++;
  }

  /// <summary>Once a frame: moves each image's reading along; hands at most one finished image to the GPU.</summary>
  public void Tick()
  {
    if (Library != null && Library.Revision != _libraryRevision)
    {
      _libraryRevision = Library.Revision;
      // A file written again is read again; the old picture shows until the new one is ready.
      foreach (Entry entry in _entries.Values)
        if (entry.Stage is Stage.Done or Stage.Released && entry.Stamp != Library.Stamp(entry.Image.Name))
          Restart(entry);
    }
    if (_working.Count == 0)
      return;
    bool uploaded = false;
    for (int i = _working.Count - 1; i >= 0; i--)
    {
      Entry entry = _working[i];
      switch (entry.Stage)
      {
        case Stage.Head when entry.HeadResult != HeadPending:
          StartDecode(entry);
          break;
        case Stage.Decoding when entry.Request != null && entry.Request.isDone:
          FinishDecode(entry);
          break;
        case Stage.Preparing when entry.Prepared != null && !uploaded:
          Upload(entry, entry.Prepared);
          uploaded = true;
          break;
        case Stage.Preparing when entry.PrepareFailed:
          Fail(entry, OverlayImageStatus.Unreadable);
          break;
      }
      if (entry.Stage is Stage.Done or Stage.Released)
        _working.RemoveAt(i);
    }
  }

  public void Dispose()
  {
    foreach (Entry entry in _entries.Values)
    {
      entry.Request?.Abort();
      entry.Request?.Dispose();
      entry.Request = null;
      if (entry.Image.Texture != null)
        UiFactory.Destroy(entry.Image.Texture);
      if (entry.Image.Thumbnail != null)
        UiFactory.Destroy(entry.Image.Thumbnail);
    }
    _entries.Clear();
    _working.Clear();
  }

  // ---- Reading one image ----

  private const int HeadPending = 0,
    HeadOk = 1;

  private void Restart(Entry entry)
  {
    entry.Request?.Abort();
    entry.Request?.Dispose();
    entry.Request = null;
    entry.Prepared = null;
    entry.PrepareFailed = false;
    entry.Generation++;
    string path = Library?.PathOf(entry.Image.Name);
    entry.Stamp = Library?.Stamp(entry.Image.Name) ?? 0;
    if (path == null)
    {
      Fail(entry, OverlayImageStatus.Missing);
      return;
    }
    entry.Path = path;
    if (Immediate)
    {
      ReadNow(entry);
      return;
    }
    entry.Stage = Stage.Head;
    entry.HeadResult = HeadPending;
    if (!_working.Contains(entry))
      _working.Add(entry);
    int generation = entry.Generation;
    ThreadPool.QueueUserWorkItem(_ =>
    {
      int result = ReadHead(path);
      if (entry.Generation == generation)
        entry.HeadResult = result;
    });
  }

  // On a worker: whether the file is a picture small enough to read; an OverlayImageStatus otherwise.
  private static int ReadHead(string path)
  {
    try
    {
      FileInfo info = new(path);
      if (!info.Exists)
        return (int)OverlayImageStatus.Missing + 2;
      if (info.Length > OverlayImageFiles.MostBytes)
        return (int)OverlayImageStatus.TooLarge + 2;
      byte[] head = new byte[(int)Math.Min(HeadBytes, info.Length)];
      int read = 0;
      using (FileStream stream = info.OpenRead())
        while (read < head.Length)
        {
          int count = stream.Read(head, read, head.Length - read);
          if (count == 0)
            break;
          read += count;
        }
      if (!OverlayImageFiles.TryReadSize(head, read, out int width, out int height))
        return (int)OverlayImageStatus.Unreadable + 2;
      return OverlayImageFiles.Fits(width, height) ? HeadOk : (int)OverlayImageStatus.TooLarge + 2;
    }
    catch (Exception)
    {
      return (int)OverlayImageStatus.Unreadable + 2;
    }
  }

  private void StartDecode(Entry entry)
  {
    if (entry.HeadResult != HeadOk)
    {
      Fail(entry, (OverlayImageStatus)(entry.HeadResult - 2));
      return;
    }
    try
    {
      entry.Request = UnityWebRequestTexture.GetTexture(new Uri(entry.Path).AbsoluteUri, false);
      entry.Request.SendWebRequest();
      entry.Stage = Stage.Decoding;
    }
    catch (Exception)
    {
      Fail(entry, OverlayImageStatus.Unreadable);
    }
  }

  private void FinishDecode(Entry entry)
  {
    UnityWebRequest request = entry.Request;
    entry.Request = null;
    Texture2D decoded = null;
    try
    {
      if (request.result == UnityWebRequest.Result.Success)
        decoded = DownloadHandlerTexture.GetContent(request);
    }
    catch (Exception)
    {
      decoded = null;
    }
    finally
    {
      request.Dispose();
    }
    if (decoded == null)
    {
      Fail(entry, OverlayImageStatus.Unreadable);
      return;
    }
    Color32[] pixels = decoded.GetPixels32();
    int width = decoded.width,
      height = decoded.height;
    UiFactory.Destroy(decoded);
    entry.Stage = Stage.Preparing;
    int generation = entry.Generation;
    ThreadPool.QueueUserWorkItem(_ =>
    {
      try
      {
        OverlayImagePrepared prepared = OverlayImageProcessing.Prepare(ToPixels(pixels, width, height));
        if (entry.Generation == generation)
          entry.Prepared = prepared;
      }
      catch (Exception)
      {
        if (entry.Generation == generation)
          entry.PrepareFailed = true;
      }
    });
  }

  // Everything at once, for the UI checks.
  private void ReadNow(Entry entry)
  {
    int head = ReadHead(entry.Path);
    if (head != HeadOk)
    {
      Fail(entry, (OverlayImageStatus)(head - 2));
      return;
    }
    Texture2D decoded = new(2, 2, TextureFormat.RGBA32, false);
    try
    {
      if (!decoded.LoadImage(File.ReadAllBytes(entry.Path), false))
      {
        Fail(entry, OverlayImageStatus.Unreadable);
        return;
      }
      Upload(entry, OverlayImageProcessing.Prepare(ToPixels(decoded.GetPixels32(), decoded.width, decoded.height)));
    }
    catch (Exception)
    {
      Fail(entry, OverlayImageStatus.Unreadable);
    }
    finally
    {
      UiFactory.Destroy(decoded);
    }
  }

  private static OverlayImagePixels ToPixels(Color32[] pixels, int width, int height)
  {
    OverlayImagePixels image = new(width, height);
    byte[] rgba = image.Rgba;
    for (int i = 0; i < pixels.Length && i * 4 + 3 < rgba.Length; i++)
    {
      Color32 pixel = pixels[i];
      rgba[i * 4] = pixel.r;
      rgba[i * 4 + 1] = pixel.g;
      rgba[i * 4 + 2] = pixel.b;
      rgba[i * 4 + 3] = pixel.a;
    }
    return image;
  }

  // The finished levels go to the GPU; the CPU keeps only the small mask.
  private void Upload(Entry entry, OverlayImagePrepared prepared)
  {
    OverlayImagePixels top = prepared.Levels[0];
    Texture2D texture = new(top.Width, top.Height, TextureFormat.RGBA32, prepared.Levels.Count, false)
    {
      name = "Element image " + entry.Image.Name,
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Trilinear,
      anisoLevel = 2,
      hideFlags = HideFlags.DontSave,
    };
    for (int level = 0; level < prepared.Levels.Count; level++)
      texture.SetPixelData(prepared.Levels[level].Rgba, level);
    texture.Apply(false, true);
    Texture2D thumbnail = new(prepared.Thumbnail.Width, prepared.Thumbnail.Height, TextureFormat.RGBA32, false, false)
    {
      name = "Element image thumbnail " + entry.Image.Name,
      wrapMode = TextureWrapMode.Clamp,
      filterMode = FilterMode.Bilinear,
      hideFlags = HideFlags.DontSave,
    };
    thumbnail.SetPixelData(prepared.Thumbnail.Rgba, 0);
    thumbnail.Apply(false, true);
    OverlayImage image = entry.Image;
    if (image.Texture != null)
      UiFactory.Destroy(image.Texture);
    if (image.Thumbnail != null)
      UiFactory.Destroy(image.Thumbnail);
    image.Texture = texture;
    image.Thumbnail = thumbnail;
    image.Width = prepared.Width;
    image.Height = prepared.Height;
    image.Mask = prepared.Mask;
    image.Status = OverlayImageStatus.Ready;
    entry.Prepared = null;
    entry.Stage = Stage.Done;
    Version++;
  }

  private void Fail(Entry entry, OverlayImageStatus status)
  {
    OverlayImage image = entry.Image;
    if (image.Texture != null)
      UiFactory.Destroy(image.Texture);
    image.Texture = null;
    image.Mask = null;
    image.Status = status;
    entry.Stage = Stage.Done;
    Version++;
  }

  private enum Stage
  {
    Head,
    Decoding,
    Preparing,
    Done,
    Released,
  }

  private sealed class Entry
  {
    public Entry(string name) => Image = new OverlayImage(name);

    public readonly OverlayImage Image;
    public Stage Stage;
    public string Path;
    public long Stamp;
    public volatile int Generation;
    public volatile int HeadResult;
    public UnityWebRequest Request;
    public volatile OverlayImagePrepared Prepared;
    public volatile bool PrepareFailed;
  }
}
