using System.Threading;

namespace ElementKit.Hosting;

/// <summary>
/// The thread Element draws on. Views follow what they read only there; a mod
/// reading a value from a thread of its own just reads it.
/// </summary>
internal static class KitThread
{
  private static int _main = -1;

  public static bool IsMain => Thread.CurrentThread.ManagedThreadId == Volatile.Read(ref _main);

  /// <summary>Element calls this from its frame, on the main thread.</summary>
  public static void MarkMain() => Volatile.Write(ref _main, Thread.CurrentThread.ManagedThreadId);
}
