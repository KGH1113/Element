using System;
using System.Collections.Generic;
using UnityEngine;

namespace Element.Configuration.KeyViewer;

/// <summary>Copies and compares the key viewer's lists and colors the same way in every class.</summary>
internal static class KeyViewerCopy
{
  public static List<T> Clone<T>(List<T> items, Func<T, T> clone)
    where T : class
  {
    List<T> copy = new();
    if (items != null)
      foreach (T item in items)
        if (item != null)
          copy.Add(clone(item));
    return copy;
  }

  public static bool Same<T>(List<T> a, List<T> b, Func<T, T, bool> same)
    where T : class
  {
    int count = a?.Count ?? 0;
    if (count != (b?.Count ?? 0))
      return false;
    for (int i = 0; i < count; i++)
    {
      if (a[i] == null || b[i] == null)
      {
        if (a[i] != b[i])
          return false;
      }
      else if (!same(a[i], b[i]))
        return false;
    }
    return true;
  }

  /// <summary>Exact equality: a saved color either changed or it didn't.</summary>
  public static bool Same(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

  public static bool Same(KeyViewerColor a, KeyViewerColor b) => a.Equals(b);

  public static string Text(string value) => value ?? string.Empty;
}
