using System;
using System.Text;
using Element.Application.Localization;
using Element.Domain.Overlay.Values;
using Element.Domain.Status;
using Element.Infrastructure.Game.Settings;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;
using T = Element.Presentation.Localization.Strings.Values.Label;

namespace Element.Tests.Application.Localization;

/// <summary>Element shows Korean for a Korean game and English for every other, also after a change.</summary>
internal static class LanguageTests
{
  [Suite("every game language reads as English except Korean")]
  public static void OnlyKoreanIsKorean()
  {
    foreach (SystemLanguage language in (SystemLanguage[])Enum.GetValues(typeof(SystemLanguage)))
      Check(
        GameLanguage.Of(language) == (language == SystemLanguage.Korean ? Language.Korean : Language.English),
        language + " reads as " + GameLanguage.Of(language)
      );
  }

  [Suite("a language change is announced once, and never for the same language")]
  public static void ChangeIsAnnouncedOnce()
  {
    Locale.Use(Language.English);
    int changes = 0;
    Action count = () => changes++;
    Locale.Changed += count;
    int version = Locale.Version;

    Locale.Use(Language.English);
    Check(changes == 0 && Locale.Version == version, "the same language is no change");
    Locale.Use(Language.Korean);
    Locale.Use(Language.Korean);
    Check(changes == 1 && Locale.Version == version + 1 && Locale.Korean, "one change, told once");

    Locale.Changed -= count;
    Locale.Use(Language.English);
  }

  [Suite("the overlay's labels follow the language, also while no value changes")]
  public static void StatusLabelsFollowTheLanguage()
  {
    Locale.Use(Language.English);
    string english = T.Progress;
    OverlayValues values = new();
    StatusValues status = new(values);
    status.Render(default(StatusSnapshot).WithTime(true, 1, 10));
    Check(Text(values, OverlayValueId.ProgressLabel) == T.Progress, "English labels");
    Check(Text(values, OverlayValueId.TimeLabel) == T.LevelTime, "the time says which it is");

    Locale.Use(Language.Korean);
    Check(Text(values, OverlayValueId.ProgressLabel) == T.Progress, "Korean at once, without a new reading");
    Check(Text(values, OverlayValueId.AccuracyLabel) == T.Accuracy, "accuracy too");
    status.Hide();
    Check(Text(values, OverlayValueId.TimeLabel) == T.LevelTime, "the time's label too");

    Locale.Use(Language.English);
    Check(Text(values, OverlayValueId.TimeLabel) == T.LevelTime, "labels left after a play follow too");

    status.Dispose();
    Locale.Use(Language.Korean);
    Check(Text(values, OverlayValueId.ProgressLabel) == english, "a view that went writes nothing");
    Locale.Use(Language.English);
  }

  private static string Text(OverlayValues values, OverlayValueId id) =>
    values.TryGet(id, out StringBuilder text) ? text.ToString() : null;
}
