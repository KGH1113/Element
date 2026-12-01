using System;
using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Images
{

/// <summary>
/// The images the layouts name: a shape's fill of its own, and every image a
/// condition of the fill can give, so an image that only shows past combo 100
/// is ready (and exported) as well.
/// </summary>
internal static class OverlayImageUse
{
  /// <summary>Whether <paramref name="fill"/> is an image: its own, one its conditions give, or one yet to be picked.</summary>
  public static bool Holds(OverlayColorSettings fill)
  {
    if (fill == null)
      return false;
    if (fill.IsImage)
      return true;
    if (string.IsNullOrEmpty(fill.Formula) || fill.Formula.IndexOf("img(", StringComparison.Ordinal) < 0)
      return false;
    return HasImagePiece(OverlayVariable.Parse(fill.Formula), 0);
  }

  private static bool HasImagePiece(OverlayVariable variable, int depth)
  {
    if (variable == null || depth > 16)
      return false;
    for (int i = 0; i < variable.Count; i++)
    {
      if (variable[i].Kind == OverlayPieceKind.Image)
        return true;
      foreach (OverlayVariable slot in variable[i].Slots)
        if (HasImagePiece(slot, depth + 1))
          return true;
    }
    return false;
  }

  /// <summary>Adds every image <paramref name="layouts"/> name to <paramref name="names"/>.</summary>
  public static void Collect(IEnumerable<OverlayLayoutSettings> layouts, ISet<string> names)
  {
    if (layouts == null || names == null)
      return;
    foreach (OverlayLayoutSettings layout in layouts)
      Collect(layout?.Shape?.Fill, names);
  }

  /// <summary>Adds the images of one fill.</summary>
  public static void Collect(OverlayColorSettings fill, ISet<string> names)
  {
    if (fill == null)
      return;
    if (fill.IsImage)
      names.Add(fill.Image);
    if (!string.IsNullOrEmpty(fill.Formula))
      Collect(OverlayVariable.Parse(fill.Formula), names, 0);
  }

  /// <summary>Names <paramref name="to"/> wherever <paramref name="layouts"/> name <paramref name="from"/>.</summary>
  public static void Rename(IEnumerable<OverlayLayoutSettings> layouts, string from, string to)
  {
    if (layouts == null || string.IsNullOrEmpty(from) || from == to)
      return;
    foreach (OverlayLayoutSettings layout in layouts)
    {
      OverlayColorSettings fill = layout?.Shape?.Fill;
      if (fill == null)
        continue;
      if (string.Equals(fill.Image, from, StringComparison.Ordinal))
        fill.Image = to;
      if (string.IsNullOrEmpty(fill.Formula))
        continue;
      OverlayVariable cases = OverlayVariable.Parse(fill.Formula);
      if (Rename(cases, from, to, 0))
        fill.Formula = cases.Serialize();
    }
  }

  private static void Collect(OverlayVariable variable, ISet<string> names, int depth)
  {
    if (variable == null || depth > 16)
      return;
    for (int i = 0; i < variable.Count; i++)
    {
      OverlayPiece piece = variable[i];
      if (piece.Kind == OverlayPieceKind.Image && piece.Text.Length > 0)
        names.Add(piece.Text);
      foreach (OverlayVariable slot in piece.Slots)
        Collect(slot, names, depth + 1);
    }
  }

  private static bool Rename(OverlayVariable variable, string from, string to, int depth)
  {
    if (variable == null || depth > 16)
      return false;
    bool renamed = false;
    for (int i = 0; i < variable.Count; i++)
    {
      OverlayPiece piece = variable[i];
      if (piece.Kind == OverlayPieceKind.Image && string.Equals(piece.Text, from, StringComparison.Ordinal))
      {
        piece.Text = to;
        renamed = true;
      }
      foreach (OverlayVariable slot in piece.Slots)
        renamed |= Rename(slot, from, to, depth + 1);
    }
    return renamed;
  }
}

}
