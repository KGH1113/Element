using Element.Domain.Overlay.Values;
using Element.Presentation.Localization;
using T = Element.Presentation.Localization.Strings.Values;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// What a value, its place and its group are called, and the words values
/// read, in the language shown.
/// </summary>
internal static class ValueNames
{
  /// <summary>A value's name; one nobody named is called by its key, which says which mod it needs.</summary>
  public static string Of(OverlayValueDefinition value) =>
    value.IsStorage ? StorageNames.Of(value)
    : value.GivenName != null ? Of(value.GivenName)
    : BuiltIn(value) ?? value.Key;

  /// <summary>The heading a mod gave a group of its values.</summary>
  public static string Of(OverlayValueGroup group) => Of(group.Heading);

  /// <summary>A place in the dock's list: a built-in category, or a mod by the name players know it by.</summary>
  public static string Of(OverlayValueFolder folder) => folder.IsMod ? folder.ModName : Of(folder.Category);

  /// <summary>A built-in category's name.</summary>
  public static string Of(OverlayValueCategory category) =>
    category == OverlayValueCategory.Storage ? Strings.Common.Storage : T.CategoryById(category.ToString());

  /// <summary>The example the editor shows for a value while the game has none.</summary>
  public static string Sample(OverlayValueDefinition value) =>
    value.Id switch
    {
      OverlayValueId.ProgressLabel => T.Sample.ProgressLabel,
      OverlayValueId.AccuracyLabel => T.Sample.AccuracyLabel,
      OverlayValueId.TimeLabel => T.Sample.TimeLabel,
      _ => value.Sample,
    };

  /// <summary>True or false as a text shows it.</summary>
  public static string Truth(bool holds) => holds ? T.TrueWord : T.FalseWord;

  private static string Of(OverlayGivenName given) => Locale.Korean ? given.Korean : given.English;

  private static string BuiltIn(OverlayValueDefinition value) =>
    value.Id switch
    {
      OverlayValueId.HighlightColor => Strings.Common.Paint.Highlight,
      OverlayValueId.MakeGradient => Strings.Common.Paint.Gradient,
      OverlayValueId.MakeImage => Strings.Common.Image,
      OverlayValueId.MakeText => Strings.Common.Text,
      OverlayValueId.MakeBool => Strings.Common.TrueValue,
      OverlayValueId.MakeFalse => Strings.Common.FalseValue,
      OverlayValueId.MakeDefaultFont => Strings.Common.DefaultFont,
      _ => Strings.Judgments.NameById(value.Key) ?? T.NameById(value.Key),
    };
}
