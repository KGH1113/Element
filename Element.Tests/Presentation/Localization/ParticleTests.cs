using Element.Presentation.Localization;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.Localization;

internal static class ParticleTests
{
  [Suite("a Korean particle fits the name before it: Hangul, digits, Latin letters, names in quotes")]
  public static void Run()
  {
    Object("판정", "을");
    Object("콤보", "를");
    Object("저장공간 1", "을");
    Object("저장공간 2", "를");
    Object("BPM", "을");
    Object("FPS", "를");
    Object("Element", "를");
    Object("‘연습’", "을");
    Object("프리셋 (복사)", "를");
    Object("", "를");
    Object(null, "를");

    // 으로 is 로 after a vowel and after ㄹ.
    Toward("기본", "으로");
    Toward("콤보", "로");
    Toward("서울", "로");
    Toward("저장공간 1", "로");
    Toward("저장공간 3", "으로");
  }

  private static void Object(string name, string expected) =>
    Check(Particle.For(name, "을", "를") == expected, (name ?? "nothing") + " takes " + expected);

  private static void Toward(string name, string expected) =>
    Check(Particle.For(name, "으로", "로") == expected, name + " takes " + expected);
}
