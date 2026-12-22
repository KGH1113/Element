using Element.Application.Localization;
using UnityEngine;

namespace Element.Infrastructure.Game.Settings;

/// <summary>
/// ADOFAI's language as Element shows it: Korean when the game is in Korean,
/// English for every other language. The only place Element reads it.
/// </summary>
internal sealed class GameLanguage : ILanguageSource
{
  public Language Current => Of(RDString.language);

  internal static Language Of(SystemLanguage language) =>
    language == SystemLanguage.Korean ? Language.Korean : Language.English;
}
