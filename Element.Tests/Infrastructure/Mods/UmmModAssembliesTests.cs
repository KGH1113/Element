using System;
using System.Reflection;
using Element.Infrastructure.Mods;
using Element.Tests.Support;
using UnityModManagerNet;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.Mods;

internal static class UmmModAssembliesTests
{
  [Suite("mod discovery notices entry replacements and reloads without allocating on steady frames")]
  public static void Run()
  {
    var catalog = new UmmModAssemblies();
    var entries = UnityModManager.modEntries;
    int start = entries.Count;
    var field = typeof(UnityModManager.ModEntry).GetField("mAssembly", BindingFlags.Instance | BindingFlags.NonPublic);
    UnityModManager.ModEntry Entry(string id)
    {
      var info = new UnityModManager.ModInfo
      {
        Id = id,
        DisplayName = id,
        Version = "1.0.0",
        ManagerVersion = "0.27.0",
      };
      var mod = new UnityModManager.ModEntry(info, string.Empty);
      field.SetValue(mod, typeof(UmmModAssembliesTests).Assembly);
      return mod;
    }

    try
    {
      int original = catalog.Current.Count;
      entries.Add(Entry("one"));
      Equal(original + 1, catalog.Current.Count);
      int version = catalog.Version;
      entries[start] = Entry("replacement");
      Check(catalog.Version != version, "same DLL in a new UMM entry needs a new Active reader");
      Equal("replacement", catalog.Current[original].Id);
      field.SetValue(entries[start], typeof(string).Assembly);
      Equal(original, catalog.Current.Count);
      field.SetValue(entries[start], null);
      Equal(original, catalog.Current.Count);
      for (int i = 0; i < 24; i++)
        entries.Add(Entry("fixture" + i));
      version = catalog.Version;
      long before = GC.GetAllocatedBytesForCurrentThread();
      for (int i = 0; i < 25000; i++)
        if (catalog.Version != version)
          throw new InvalidOperationException("unchanged mod set");
      long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
      Check(bytes == 0, "steady assembly checks allocated " + bytes + " bytes");
      entries.RemoveAt(entries.Count - 1);
      Equal(original + 23, catalog.Current.Count);
    }
    finally
    {
      entries.RemoveRange(start, entries.Count - start);
    }
  }
}
