using System;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Images;

/// <summary>One picture of the image list: its small picture, its name, and whether it is the one picked.</summary>
internal sealed class ImageTileViewModel : ViewModel
{
  public ImageTileViewModel(string name, Action<string> pick)
  {
    Name = name;
    Label = System.IO.Path.GetFileNameWithoutExtension(name);
    Pick = Command(() => pick(name));
  }

  /// <summary>Its file name, which the layouts save.</summary>
  public readonly string Name;

  /// <summary>Its name as the list says it: without the file's ending.</summary>
  public readonly string Label;

  /// <summary>Its small picture; null until it was read.</summary>
  public readonly State<Texture> Thumbnail = new(null);

  /// <summary>The one the picked image is.</summary>
  public readonly State<bool> Picked = new(false);

  public Command Pick { get; }
}
