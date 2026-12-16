using System;

namespace ElementKit;

/// <summary>
/// A heading in Element's value list over the <see cref="ValueAttribute"/>
/// fields of this static class. Element finds it on its own: there is
/// nothing to call, and your mod keeps working without Element.
/// </summary>
/// <example>
/// <code>
/// [ValueGroup("내 모드", "My mod")]
/// public static class MyValues
/// {
///     [Value("streak", "연속", "Streak", Sample = 12)]
///     public static double Streak = double.NaN;
/// }
///
/// MyValues.Streak = streak;   // wherever your mod works it out
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ValueGroupAttribute : Attribute
{
  /// <param name="koreanName">The heading in Korean, such as "내 모드".</param>
  /// <param name="englishName">The heading in English, such as "My mod".</param>
  /// <param name="builtWith">Leave it out: the ElementKit version your mod was built with, so an older Element can say it needs updating.</param>
  public ValueGroupAttribute(string koreanName, string englishName, int builtWith = Kit.ApiVersion)
  {
    KoreanName = koreanName;
    EnglishName = englishName;
    BuiltWith = builtWith;
  }

  /// <summary>The heading in Korean.</summary>
  public string KoreanName { get; }

  /// <summary>The heading in English.</summary>
  public string EnglishName { get; }

  /// <summary>The ElementKit version the mod was built with.</summary>
  public int BuiltWith { get; }
}

/// <summary>
/// A value players put in their texts, kept in a public static field of a
/// <see cref="ValueGroupAttribute"/> class. The field's type says what it is:
/// a number (<c>double</c>, <c>float</c>, <c>int</c>, <c>long</c>), words
/// (<c>string</c>) or a length of time (<c>TimeSpan?</c>, shown as m:ss).
/// Assign it whenever it changes, from any thread; Element reads it once a
/// frame. NaN, null or a null <c>TimeSpan?</c> means there is nothing to show.
/// </summary>
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class ValueAttribute : Attribute
{
  /// <param name="key">What texts save: lowercase letters, digits and dashes, such as "left-keys". Never change it once released.</param>
  /// <param name="koreanName">A short name in Korean, such as "왼손 키".</param>
  /// <param name="englishName">A short name in English, such as "Left keys".</param>
  public ValueAttribute(string key, string koreanName, string englishName)
  {
    Key = key;
    KoreanName = koreanName;
    EnglishName = englishName;
  }

  /// <summary>What texts save, without your mod's id.</summary>
  public string Key { get; }

  /// <summary>The name players see in Korean.</summary>
  public string KoreanName { get; }

  /// <summary>The name players see in English.</summary>
  public string EnglishName { get; }

  /// <summary>
  /// What the editor shows before your mod has a value: a number (seconds
  /// for a time) or words. It can't be left out.
  /// </summary>
  public object Sample { get; set; }
}
