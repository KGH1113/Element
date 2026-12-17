using Element.Domain.KeyViewer;

namespace Element.Presentation.Overlay.KeyViewer;

/// <summary>
/// The fixed numbers a graph box shows in the private key viewer canvas, only so its look can be styled
/// (ElementNote's GraphItem preview: fifteen samples, a top of 18 and an average of 12). The overlay and the key test
/// never use it: they always draw the keys' own numbers.
/// </summary>
internal sealed class KeyViewerGraphPreview : IKeyViewerGraphSamples
{
  public static readonly KeyViewerGraphPreview Samples = new();

  private static readonly float[] Values = { 8, 10, 11, 13, 12, 14, 15, 16, 14, 13, 12, 14, 15, 14, 14 };

  private KeyViewerGraphPreview() { }

  public int Count => Values.Length;

  public float this[int index] => Values[index];

  public float Max => 18;

  public float Average => 12;
}
