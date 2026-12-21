using System;

namespace ElementKit;

/// <summary>
/// Puts an <see cref="OverlayElement"/> in Element's Add Element → More, under
/// your mod. Element finds it on its own when it is installed: there is nothing
/// to call, and your mod doesn't need Element as a requirement.
/// </summary>
/// <example>
/// <code>
/// [Element("bars", "진행 막대", "Progress bars")]
/// public sealed class BarsElement : OverlayElement&lt;BarsSettings&gt; { ... }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ElementAttribute : Attribute
{
  /// <param name="key">What layouts save: lowercase letters, digits and dashes, such as "bars". Never change it once released.</param>
  /// <param name="koreanName">The name players see in Korean, such as "진행 막대".</param>
  /// <param name="englishName">The name players see in English, such as "Progress bars".</param>
  /// <param name="builtWith">Leave it out: the ElementKit version your mod was built with, so an older Element can say it needs updating.</param>
  public ElementAttribute(string key, string koreanName, string englishName, int builtWith = Kit.ApiVersion)
  {
    Key = key;
    KoreanName = koreanName;
    EnglishName = englishName;
    BuiltWith = builtWith;
  }

  /// <summary>The ElementKit version the mod was built with.</summary>
  public int BuiltWith { get; }

  /// <summary>What layouts save, without your mod's id.</summary>
  public string Key { get; }

  /// <summary>The name players see in Korean.</summary>
  public string KoreanName { get; }

  /// <summary>The name players see in English.</summary>
  public string EnglishName { get; }

  /// <summary>Let players scale the whole element with corner handles and +/−.
  /// By default players change its size on its editing screen.</summary>
  public bool Scales { get; set; }

  /// <summary>
  /// For an element drawn in a separate window or native layer. Element
  /// reports its screen rectangle, visibility and covers to its body.
  /// Leave this off for elements drawn entirely by ElementUI.
  /// </summary>
  public bool ScreenSurface { get; set; }
}
