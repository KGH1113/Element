using System;

namespace Element.Configuration.KeyViewer;

/// <summary>
/// A box that shows a number about the keys, such as keys per second: a
/// label and the number, styled like a key (its counter style draws the number).
/// </summary>
[Serializable]
[CopiedInPlace]
public sealed class KeyViewerStat
{
  public string Id = string.Empty;
  public KeyViewerStatKind Kind = KeyViewerStatKind.Kps;

  /// <summary>The label; empty shows the stat's name (KPS, AVG, MAX, TOTAL).</summary>
  public string Label = string.Empty;
  public string LayerName = string.Empty;

  public float X;
  public float Y;
  public float Width = 60;
  public float Height = 60;
  public float Rotation;
  public bool Hidden;

  public KeyViewerKeyStyle Style = new();
  public KeyViewerCounterStyle Counter = new();

  public KeyViewerStat Clone() =>
    new()
    {
      Id = KeyViewerCopy.Text(Id),
      Kind = Kind,
      Label = KeyViewerCopy.Text(Label),
      LayerName = KeyViewerCopy.Text(LayerName),
      X = X,
      Y = Y,
      Width = Width,
      Height = Height,
      Rotation = Rotation,
      Hidden = Hidden,
      Style = (Style ?? new()).Clone(),
      Counter = (Counter ?? new()).Clone(),
    };

  public bool SameAs(KeyViewerStat other) =>
    other != null
    && KeyViewerCopy.Text(Id) == KeyViewerCopy.Text(other.Id)
    && Kind == other.Kind
    && KeyViewerCopy.Text(Label) == KeyViewerCopy.Text(other.Label)
    && KeyViewerCopy.Text(LayerName) == KeyViewerCopy.Text(other.LayerName)
    && X == other.X
    && Y == other.Y
    && Width == other.Width
    && Height == other.Height
    && Rotation == other.Rotation
    && Hidden == other.Hidden
    && (Style?.SameAs(other.Style) ?? other.Style == null)
    && (Counter?.SameAs(other.Counter) ?? other.Counter == null);
}
