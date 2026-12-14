using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using ElementUI;
using ElementUI.Ugui;
using UnityEngine;
using UnityEngine.UI;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The rounded square at the top of the move window: a mark on the highlight
/// color running lighter toward the bottom right, or on a color of its own.
/// </summary>
internal static class MoveBadge
{
  public const float Side = 44;
  private const float Radius = 12;

  /// <summary><paramref name="mark"/> in white on the highlight color's gradient.</summary>
  public static View Letter(string mark) =>
    ZStack(new GradientTile(), Mark(mark, Color.white)).Frame(width: Side, height: Side);

  /// <summary>A white check on the highlight color's gradient: installed.</summary>
  public static View Done() =>
    ZStack(new GradientTile(), Image(ElementIcons.Of(UiIconKind.Check), 22).Foreground(Color.white))
      .Frame(width: Side, height: Side);

  /// <summary><paramref name="mark"/> on one <paramref name="fill"/>.</summary>
  public static View Plain(string mark, Color fill, Color ink) =>
    ZStack(RoundedRectangle(Radius).Fill(fill), Mark(mark, ink)).Frame(width: Side, height: Side);

  private static View Mark(string mark, Color ink) => Text(mark).Font(Font.Title.Sized(22).Bolded()).Foreground(ink);

  /// <summary>The highlight color from its own shade to a lighter one, corner to corner, drawn once per color.</summary>
  private sealed class GradientTile : NativeView
  {
    private const int Pixels = 88;

    // How much lighter the far corner is: the mock-up's #BA712B → #E0A060.
    private static readonly Color Lift = new(.149f, .184f, .208f, 0);
    private static Texture2D _texture;
    private static Color _drawn;

    protected override void Build(RectTransform rect)
    {
      RawImage image = RectPeer.Child(rect, "Gradient").gameObject.AddComponent<RawImage>();
      RectPeer.Stretch(image.rectTransform, 0, 0, 0, 0);
      image.raycastTarget = false;
      image.texture = TextureFor(UiPalette.Accent);
    }

    protected override Size PreferredSize(Proposal proposal) => new(Side, Side);

    private static Texture2D TextureFor(Color accent)
    {
      if (_texture != null && _drawn == accent)
        return _texture;
      if (_texture == null)
        _texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false)
        {
          name = "ElementNoteMod badge",
          wrapMode = TextureWrapMode.Clamp,
          hideFlags = HideFlags.HideAndDontSave,
        };
      Color light = accent + Lift;
      light.a = 1;
      Color[] pixels = new Color[Pixels * Pixels];
      float radius = Radius * Pixels / Side;
      for (int y = 0; y < Pixels; y++)
      for (int x = 0; x < Pixels; x++)
      {
        // Texture rows run bottom up; the light corner is the bottom right.
        float along = (x + (Pixels - 1 - y)) / (2f * (Pixels - 1));
        Color color = Color.Lerp(accent, light, along);
        color.a = Coverage(x + .5f, y + .5f, radius);
        pixels[y * Pixels + x] = color;
      }
      _texture.SetPixels(pixels);
      _texture.Apply(false);
      _drawn = accent;
      return _texture;
    }

    // How much of a pixel the rounded square covers, smooth at the corners.
    private static float Coverage(float x, float y, float radius)
    {
      float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (Pixels - radius)));
      float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (Pixels - radius)));
      return Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
    }
  }
}
