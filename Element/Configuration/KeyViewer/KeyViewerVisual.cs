using System;

namespace Element.Configuration.KeyViewer;

[Serializable]
[CopiedInPlace]
public sealed class KeyViewerVisual
{
  public KeyViewerVisualKind Kind;
  public const string Wheel = "wheel";
  public string AxisId = Wheel;
  public float Sensitivity = 1;
  public bool Reverse;

  public KeyViewerVisual Clone() => (KeyViewerVisual)MemberwiseClone();

  public bool SameAs(KeyViewerVisual other) =>
    other != null
    && Kind == other.Kind
    && KeyViewerCopy.Text(AxisId) == KeyViewerCopy.Text(other.AxisId)
    && Sensitivity == other.Sensitivity
    && Reverse == other.Reverse;
}
