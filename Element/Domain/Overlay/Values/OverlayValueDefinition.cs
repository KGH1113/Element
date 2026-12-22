using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Values;

internal sealed class OverlayValueDefinition
{
  public readonly OverlayValueId Id;
  public readonly string Key;
  public readonly OverlayValueCategory Category;
  public readonly OverlayValueKind Kind;

  /// <summary>
  /// The name a mod or the player gave it; null for a built-in value, which is
  /// named by its key in the language shown, and for one nobody named.
  /// </summary>
  public readonly OverlayGivenName GivenName;

  // Shown in the editor while the game has no live value.
  public readonly string Sample;
  public readonly double SampleNumber;

  // Another mod's heading; null for the built-in values.
  public readonly OverlayValueGroup Group;

  // False while the mod that adds the value is missing or turned off: texts
  // keep it, the overlay shows nothing there and the dock doesn't offer it.
  public readonly bool Available;

  /// <summary>How many decimals the overlay shows and compares it at, unless a place chooses others.</summary>
  public readonly int Digits;

  /// <summary>How many decimals a place may read it at; 0 for a value that is always whole.</summary>
  public readonly int MostDigits;

  /// <summary>How it is brought to fewer decimals: the way the game writes it.</summary>
  public readonly OverlayRounding Rounding;

  /// <summary>For a storage that keeps when something last changed, that something; null otherwise.</summary>
  public readonly OverlayVariable KeepsChangeOf;

  public OverlayValueDefinition(
    OverlayValueId id,
    string key,
    OverlayValueCategory category,
    OverlayValueKind kind,
    string sample,
    double sampleNumber,
    OverlayGivenName givenName = null,
    OverlayValueGroup group = null,
    bool available = true,
    int digits = 0,
    int mostDigits = 0,
    OverlayRounding rounding = OverlayRounding.Nearest,
    OverlayVariable keepsChangeOf = null
  )
  {
    Id = id;
    Key = key;
    Category = category;
    Kind = kind;
    GivenName = givenName;
    Sample = sample;
    SampleNumber = sampleNumber;
    Group = group;
    Available = available;
    Digits = digits;
    MostDigits = mostDigits;
    Rounding = rounding;
    KeepsChangeOf = keepsChangeOf;
  }

  /// <summary>A number or a time: it can be calculated and compared.</summary>
  public bool IsNumeric => Kind is OverlayValueKind.Number or OverlayValueKind.Time;

  /// <summary>A number with decimals to choose from: a place may read it at more or fewer of them.</summary>
  public bool HasDigits => Kind == OverlayValueKind.Number && MostDigits > 0;

  /// <summary>A color, such as the highlight color: it can only be what a color is.</summary>
  public bool IsColor => Kind == OverlayValueKind.Color;

  /// <summary>An image: it can only fill a shape.</summary>
  public bool IsImage => Kind == OverlayValueKind.Image;

  public bool IsExtension => Category == OverlayValueCategory.Extension;

  /// <summary>Made on the spot rather than read: a number, words, true or false, a function, a custom color, a gradient, a picture, the default font, a key.</summary>
  public bool IsMaker =>
    Category == OverlayValueCategory.Make
    || Category == OverlayValueCategory.Function
    || Category == OverlayValueCategory.Logic
    || Id == OverlayValueId.CustomColor
    || Id == OverlayValueId.MakeGradient
    || Id == OverlayValueId.MakeImage
    || Id == OverlayValueId.MakeDefaultFont
    || Id == OverlayValueId.MakeKey;

  /// <summary>A shared storage in the active profile.</summary>
  public bool IsStorage => Category == OverlayValueCategory.Storage;

  /// <summary>It makes a function: put in a variable, it becomes a function piece with slots.</summary>
  public bool IsFunction => Category == OverlayValueCategory.Function;
}
