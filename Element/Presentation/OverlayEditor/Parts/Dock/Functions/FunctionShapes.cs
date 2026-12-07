using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// How a function's input method turns from one of its shapes into another
/// (whole, opened up around a slot, folded into a strip): where its slots are
/// matched across the shapes, so each moves from where it stood into its
/// place, and how softly. One for the dock; fixed for as long as it lives.
/// </summary>
internal sealed class FunctionShapes
{
  /// <summary>How long a function takes to turn into another shape: as long as the dock's arrival.</summary>
  public const float Seconds = .34f;

  // The two shapes cross over sooner than the slots arrive.
  private const float FadeSeconds = .2f;

  /// <param name="reduceMotion">The new shape is there at once, and nothing moves.</param>
  public FunctionShapes(bool reduceMotion)
  {
    Motion = reduceMotion ? null : ElementUI.Motion.CriticallyDamped(Seconds, 7 / Seconds);
    Fade = reduceMotion ? null : ElementUI.Motion.EaseOut(FadeSeconds);
  }

  /// <summary>Where the slots are matched.</summary>
  public readonly GeometryNamespace Space = new();

  /// <summary>How a slot moves into its place; null with reduced motion.</summary>
  public readonly ElementUI.Motion? Motion;

  /// <summary>How one shape fades out as the other fades in; null with reduced motion.</summary>
  public readonly ElementUI.Motion? Fade;
}
