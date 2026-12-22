using System;
using System.Globalization;
using System.Text;
using System.Threading;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Domain.Tweaks;
using Element.Presentation.Overlay.Values;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Presentation.Overlay;

internal static class PerformanceTests
{
  [Suite("allocation-free overlay text and hook-thread chatter filtering")]
  public static void Run()
  {
    FormatsNumbersLikeTheOriginalStrings();
    AppendsWithoutAllocating();
    ClockKeepsFractionsWithoutAllocating();
    FormulasWorkOutWithoutAllocating();
    ChatterFilterDropsPressesWithinTheThreshold();
    ChatterFilterFollowsSettings();
    ChatterFilterRunsOffTheMainThreadWithoutAllocating();
  }

  private static void FormatsNumbersLikeTheOriginalStrings()
  {
    foreach (long value in new[] { 0L, 7, 10, 120, 98765, -1, -42, long.MaxValue, long.MinValue })
      Equal(value.ToString(CultureInfo.InvariantCulture), new StringBuilder().AppendInt(value).ToString());

    foreach (double value in new[] { 0d, 1, 99.5, 99.57, 99.999, 100, 0.05, 0.004, 12.345, 180, 7999.995, -3.25 })
      for (int decimals = 0; decimals <= 2; decimals++)
        Equal(
          Math.Round(value, decimals).ToString(CultureInfo.InvariantCulture),
          new StringBuilder().AppendRounded(value, decimals).ToString()
        );

    Equal("05", new StringBuilder().AppendTwoDigits(5).ToString());
    Equal("59", new StringBuilder().AppendTwoDigits(59).ToString());
    Equal("FF8000", new StringBuilder().AppendHexRgb(new Color(1f, .5f, 0f)).ToString());
    Equal("D958FF", new StringBuilder().AppendHexRgb(new Color(0.8509804f, 0.345098f, 1f)).ToString());
    Check(NumberText.Scaled(99.571, 2) == NumberText.Scaled(99.569, 2), "equal displayed values must compare equal");
    Check(NumberText.Scaled(double.NaN, 2) == 0, "non-finite values must not overflow");
  }

  private static void AppendsWithoutAllocating()
  {
    var builder = new StringBuilder(256);
    Fill(builder);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int index = 0; index < 1000; index++)
      Fill(builder);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "overlay number formatting allocated " + allocated + " bytes");
  }

  private static void ClockKeepsFractionsWithoutAllocating()
  {
    var values = new OverlayValues();
    const OverlayValueId clock = OverlayValueId.Clock;
    var shown = new StringBuilder(16);
    void At(double seconds, string expected)
    {
      values.SetClock(seconds);
      Check(values.TryGetNumber(clock, out double number) && number == seconds, "clock lost precision");
      Check(values.TryAppendText(clock, shown.Clear()), "clock has display text");
      Equal(expected, shown.ToString());
    }

    At(86399.25, "23:59:59");
    long stamp = values.StampOf(clock);
    At(86399.25, "23:59:59");
    Equal(stamp, values.StampOf(clock));
    At(86399.875, "23:59:59");
    Check(values.StampOf(clock) > stamp, "a formula still advances within a second");
    At(86400, "00:00:00");
    values.Clear(clock);
    At(86400.125, "00:00:00");
    At(90061.5, "01:01:01");
    At(-0.125, "23:59:59");
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int frame = 0; frame < 24000; frame++)
      values.SetClock(86399 + frame / 240d);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "clock updates allocated " + allocated + " bytes");
  }

  // A text with a formula works it out every frame; its numbers were read when it was parsed.
  private static void FormulasWorkOutWithoutAllocating()
  {
    OverlayVariable formula = OverlayVariable.Parse("{combo}*2.5+12-3/4");
    ComboOf120 source = new();
    Check(
      formula.TryNumber(source, out double result, out _) && Math.Abs(result - 311.25) < 1e-9,
      "the formula works out to " + result
    );
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int index = 0; index < 1000; index++)
      formula.TryNumber(source, out result, out _);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(allocated == 0, "working out a formula allocated " + allocated + " bytes");
  }

  private sealed class ComboOf120 : IOverlayNumberSource
  {
    public bool TryGetNumber(OverlayValueId id, out double number)
    {
      number = id == OverlayValueId.Combo ? 120 : 0;
      return true;
    }
  }

  private static void Fill(StringBuilder builder)
  {
    builder.Clear().AppendInt(123456).Append(' ').AppendRounded(99.57, 2).Append(' ');
    builder.AppendTwoDigits(7).Append(' ').AppendHexRgb(new Color(.2f, .4f, .6f));
  }

  private static readonly bool[] NoIgnoredKeys = new bool[ChatterFilter.KeyCount];

  // KeyboardChatterBlocker's rule: a press within the threshold of the same
  // key's last accepted press is dropped; releases never reach the filter.
  private static void ChatterFilterDropsPressesWithinTheThreshold()
  {
    var filter = new ChatterFilter(sameFrame: false);
    filter.Configure(true, 100, NoIgnoredKeys);
    long t = 1_700_000_000_000;
    Check(filter.AcceptPress(30, t), "the first press passes");
    Check(!filter.AcceptPress(30, t + 40), "a press 40 ms later is chatter");
    Check(!filter.AcceptPress(30, t + 100), "a press exactly at the threshold is chatter");
    Check(filter.AcceptPress(30, t + 101), "a press past the threshold passes");
    Check(!filter.AcceptPress(30, t + 150), "a dropped press doesn't move the time");
    Check(filter.AcceptPress(31, t + 150), "other keys are independent");
    Check(!filter.AcceptPress(30, t + 90), "async input drops a press from before the last one");
    Check(filter.Blocked == 4, "four presses were dropped, got " + filter.Blocked);

    // 16th notes at 300 BPM are 50 ms apart: every other one is dropped, as
    // with KeyboardChatterBlocker at 100 ms.
    var jacks = new ChatterFilter(sameFrame: false);
    jacks.Configure(true, 100, NoIgnoredKeys);
    int passed = 0;
    for (int i = 0; i < 8; i++)
      if (jacks.AcceptPress(12, t + i * 50))
        passed++;
    Check(passed == 3, "50 ms jacks on one key keep every third press at 100 ms, got " + passed);
  }

  private static void ChatterFilterFollowsSettings()
  {
    long t = 1_700_000_000_000;
    var unity = new ChatterFilter(sameFrame: true);
    unity.Configure(true, 100, NoIgnoredKeys);
    Check(unity.AcceptPress(5, t), "a Unity press passes");
    Check(unity.AcceptPress(5, t + 3), "Unity input asking again within 5 ms gets the same answer");
    Check(!unity.AcceptPress(5, t + 9), "past 5 ms it is chatter again");
    Check(unity.AcceptPress(5, t - 50), "Unity input accepts a press from before the last one");

    var ignored = new bool[ChatterFilter.KeyCount];
    ignored[44] = true;
    var filter = new ChatterFilter(sameFrame: false);
    filter.Configure(true, 100, ignored);
    Check(filter.AcceptPress(44, t) && filter.AcceptPress(44, t + 1), "an ignored key always passes");
    filter.Configure(true, 100, NoIgnoredKeys);
    Check(filter.AcceptPress(44, t + 2), "an ignored key left no press time behind");
    Check(!filter.AcceptPress(44, t + 3), "and is filtered once off the list");
    filter.Configure(true, 200, NoIgnoredKeys);
    Check(!filter.AcceptPress(44, t + 150), "a new threshold keeps the press times");
    Check(filter.AcceptPress(-1, t) && filter.AcceptPress(5000, t), "out-of-range keys pass");
    filter.Configure(false, 100, NoIgnoredKeys);
    Check(!filter.Enabled && filter.AcceptPress(44, t + 151), "a disabled filter passes everything");
    Check(
      ChatterFilter.ClampWindow(1) == ChatterFilter.MinimumWindowMs
        && ChatterFilter.ClampWindow(5000) == ChatterFilter.MaximumWindowMs
        && ChatterFilter.DefaultWindowMs == 100,
      "the threshold is clamped and starts at KeyboardChatterBlocker's 100 ms"
    );
  }

  // SkyHook calls the filter on a native thread with no Unity runtime and
  // expects no allocation per event.
  private static void ChatterFilterRunsOffTheMainThreadWithoutAllocating()
  {
    var filter = new ChatterFilter(sameFrame: false);
    filter.Configure(true, 100, NoIgnoredKeys);
    long allocated = -1;
    Exception failure = null;
    var thread = new Thread(() =>
    {
      try
      {
        long t = 1_700_000_000_000;
        filter.AcceptPress(1, t);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10_000; i++)
        {
          t += 7;
          filter.AcceptPress(i & 255, t);
        }
        allocated = GC.GetAllocatedBytesForCurrentThread() - before;
      }
      catch (Exception exception)
      {
        failure = exception;
      }
    });
    thread.Start();
    thread.Join();
    if (failure != null)
      throw new InvalidOperationException("The chatter filter failed off the main thread.", failure);
    Check(allocated == 0, "the chatter filter allocated " + allocated + " bytes");
  }
}
