using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Element.Infrastructure.Platform
{

internal static class FilePickers
{
  /// <summary>
  /// A dialog for files with one of <paramref name="extensions"/> (without the
  /// dot), named <paramref name="typeName"/> where the system shows a name;
  /// null where the mod has no dialog (Linux).
  /// </summary>
  public static IFilePicker ForPlatform(string typeName, string[] extensions) =>
    UnityEngine.Application.platform switch
    {
      RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor => new MacFilePicker(extensions),
      RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor => new WindowsFilePicker(typeName, extensions),
      _ => null,
    };
}

}
