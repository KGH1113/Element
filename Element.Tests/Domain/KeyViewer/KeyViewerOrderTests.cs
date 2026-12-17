using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>
/// One drawing order for keys and stat boxes together: read back to front, applied as a permutation,
/// stepped over its neighbors, kept by copy, paste and delete, new keys on top, saved only when changed.
/// </summary>
internal static class KeyViewerOrderTests
{
  // k0 k1 k2 s0 s1: every key below every stat, as boxes saved before this order were drawn.
  private static KeyViewerTab Tab(int keys, int stats)
  {
    KeyViewerTab tab = new() { Id = "t" };
    for (int i = 0; i < keys; i++)
      tab.Keys.Add(new KeyViewerKey { Id = "k" + i });
    for (int i = 0; i < stats; i++)
      tab.Stats.Add(new KeyViewerStat { Id = "s" + i });
    return tab;
  }

  // k0 s0 k1 s1 k2
  private static KeyViewerTab Mixed()
  {
    KeyViewerTab tab = Tab(3, 2);
    tab.Stats[0].KeysBelow = 1;
    tab.Stats[1].KeysBelow = 2;
    return tab;
  }

  private static string Order(KeyViewerTab tab)
  {
    List<KeyViewerLayer> layers = new();
    KeyViewerOrder.Read(tab, layers);
    return string.Join(",", layers.Select(l => l.Stat ? tab.Stats[l.Index].Id : tab.Keys[l.Index].Id));
  }

  // The layers of a tab's boxes named back to front, by the tab's present indexes.
  private static List<KeyViewerLayer> Layers(KeyViewerTab tab, string ids) =>
    ids.Split(',')
      .Select(id =>
        id[0] == 's'
          ? new KeyViewerLayer(true, tab.Stats.FindIndex(s => s.Id == id))
          : new KeyViewerLayer(false, tab.Keys.FindIndex(k => k.Id == id))
      )
      .ToList();

  private static string Ids(IEnumerable<KeyViewerKey> keys, List<int> at) =>
    string.Join(",", at.Select(i => keys.ElementAt(i).Id));

  private static string StatIds(KeyViewerTab tab, List<int> at) => string.Join(",", at.Select(i => tab.Stats[i].Id));

  [Suite("reading the order is back to front, keys first when nothing was set, and tolerates what no editor writes")]
  public static void Reading()
  {
    Equal("k0,k1,k2,s0,s1", Order(Tab(3, 2)));
    Equal("k0,s0,k1,s1,k2", Order(Mixed()));
    Equal(
      "s0,k0,k1",
      Order(
        new KeyViewerTab
        {
          Keys =
          {
            new() { Id = "k0" },
            new() { Id = "k1" },
          },
          Stats =
          {
            new() { Id = "s0", KeysBelow = 0 },
          },
        }
      )
    );

    KeyViewerTab broken = Tab(2, 5);
    broken.Stats[0].KeysBelow = 1;
    broken.Stats[1].KeysBelow = 0; // under the one before: lifted to it
    broken.Stats[2].KeysBelow = -1; // all keys below
    broken.Stats[3].KeysBelow = 1; // under the one before again
    broken.Stats[4].KeysBelow = 99; // past the last key
    Equal("k0,s0,s1,k1,s2,s3,s4", Order(broken));

    List<KeyViewerLayer> layers = new();
    KeyViewerOrder.Read(Mixed(), layers);
    Equal(5, layers.Count);
    KeyViewerOrder.Read(new KeyViewerTab(), layers);
    Equal(0, layers.Count);
  }

  [Suite(
    "applying a permutation reorders both lists, keeps every box's identity and moves the picked indexes with them"
  )]
  public static void Applying()
  {
    KeyViewerTab tab = Tab(3, 2);
    List<KeyViewerLayer> order = Layers(tab, "s1,k2,k0,s0,k1");
    List<int> keys = new() { 0, 2 }, // k0, k2
      stats = new() { 0 }; // s0
    Check(KeyViewerOrder.Apply(tab, order, keys, stats), "a different order changes the tab");
    Equal("s1,k2,k0,s0,k1", Order(tab));
    Equal("k2,k0,k1", string.Join(",", tab.Keys.Select(k => k.Id)));
    Equal("s1,s0", string.Join(",", tab.Stats.Select(s => s.Id)));
    Equal("k0,k2", Ids(tab.Keys, keys));
    Equal("s0", StatIds(tab, stats));

    List<KeyViewerLayer> same = new();
    KeyViewerOrder.Read(tab, same);
    Check(!KeyViewerOrder.Apply(tab, same, new List<int>(), new List<int>()), "the order it has is no change");
    Equal("s1,k2,k0,s0,k1", Order(tab));

    // The way back: the first order named by the indexes the tab has now.
    Check(KeyViewerOrder.Apply(tab, Layers(tab, "k0,k1,k2,s0,s1"), keys, stats), "and back");
    Equal("k0,k1,k2,s0,s1", Order(tab));
    Equal("k0,k1,k2", string.Join(",", tab.Keys.Select(k => k.Id)));
    Equal("k0,k2", Ids(tab.Keys, keys));
    Equal("s0", StatIds(tab, stats));
  }

  [Suite(
    "moving the picked boxes steps them over the nearest unpicked one, in the unified order, and stops at the ends"
  )]
  public static void Moving()
  {
    KeyViewerTab tab = Tab(3, 2);
    List<int> keys = new(),
      stats = new();
    Check(KeyViewerOrder.Move(tab, new[] { 1 }, Array.Empty<int>(), true, keys, stats), "k1 steps over k2");
    Equal("k0,k2,k1,s0,s1", Order(tab));
    Equal("k1", Ids(tab.Keys, keys));
    Equal(0, stats.Count);
    Check(KeyViewerOrder.Move(tab, new[] { 2 }, Array.Empty<int>(), true, keys, stats), "then over the stat s0");
    Equal("k0,k2,s0,k1,s1", Order(tab));
    Equal("k1", Ids(tab.Keys, keys));

    tab = Tab(3, 2);
    Check(
      KeyViewerOrder.Move(tab, new[] { 1, 2 }, Array.Empty<int>(), true, keys, stats),
      "two keys step together over s0"
    );
    Equal("k0,s0,k1,k2,s1", Order(tab));
    Equal("k1,k2", Ids(tab.Keys, keys));

    tab = Tab(3, 2);
    Check(KeyViewerOrder.Move(tab, Array.Empty<int>(), new[] { 0 }, false, keys, stats), "s0 steps back over k2");
    Equal("k0,k1,s0,k2,s1", Order(tab));
    Equal("s0", StatIds(tab, stats));

    tab = Tab(3, 2);
    Check(KeyViewerOrder.Move(tab, Array.Empty<int>(), new[] { 0 }, true, keys, stats), "s0 steps over s1");
    Equal("k0,k1,k2,s1,s0", Order(tab));
    Equal("s1,s0", string.Join(",", tab.Stats.Select(s => s.Id)));
    Equal("s0", StatIds(tab, stats));

    tab = Tab(3, 2);
    Check(
      !KeyViewerOrder.Move(tab, new[] { 0 }, Array.Empty<int>(), false, keys, stats),
      "the back-most box cannot step back"
    );
    Check(
      !KeyViewerOrder.Move(tab, Array.Empty<int>(), new[] { 1 }, true, keys, stats),
      "the front-most box cannot step forward"
    );
    Check(
      !KeyViewerOrder.Move(tab, new[] { 0, 1, 2 }, new[] { 0, 1 }, true, keys, stats),
      "everything picked has nothing to pass"
    );
    Equal("k0,k1,k2,s0,s1", Order(tab));
  }

  [Suite("copies and the stat's place copy, save only when set, and keep what was set")]
  public static void CloneAndSave()
  {
    KeyViewerStat plain = new() { Id = "s" },
      set = new() { Id = "s", KeysBelow = 2 };
    Equal(-1, plain.KeysBelow);
    Check(set.Clone().KeysBelow == 2 && set.Clone().SameAs(set), "a copy keeps its place");
    Check(!plain.SameAs(set) && !set.SameAs(plain), "a place is noticed");
    Check(Mixed().Clone().SameAs(Mixed()) && Order(Mixed().Clone()) == "k0,s0,k1,s1,k2", "a copied tab draws the same");

    Check(!Xml(plain).Contains("KeysBelow"), "a stat with no place saves what it always saved");
    Check(Xml(set).Contains("<KeysBelow>2</KeysBelow>"), "a placed one saves it");
    Equal(2, SettingsXml.Clone(set).KeysBelow);
    KeyViewerStat old = (KeyViewerStat)
      new XmlSerializer(typeof(KeyViewerStat)).Deserialize(
        new StringReader("<KeyViewerStat><Id>x</Id></KeyViewerStat>")
      );
    Equal(-1, old.KeysBelow);

    ElementSettings settings = new();
    settings.KeyViewers.Tabs.Add(Mixed());
    ElementSettings read = SettingsXml.Clone(settings);
    Check(
      read.KeyViewers.SameAs(settings.KeyViewers) && Order(read.KeyViewers.Tabs[0]) == "k0,s0,k1,s1,k2",
      "a tab's order comes back from the file"
    );
  }

  [Suite(
    "copying keeps the relative order across kinds and pastes it on top with new ids; deleting keeps the rest as it was"
  )]
  public static void ClipboardAndDelete()
  {
    KeyViewerTab tab = Mixed();
    KeyViewerClipboard clip = KeyViewerLayoutEdit.Copy(tab, new[] { 1, 2 }, new[] { 1 }); // k1 s1 k2
    List<int> keys = new(),
      stats = new();
    KeyViewerLayoutEdit.Paste(tab, clip, keys, stats);
    List<KeyViewerLayer> layers = new();
    KeyViewerOrder.Read(tab, layers);
    Equal(8, layers.Count);
    Equal("k0,s0,k1,s1,k2", Order(tab).Substring(0, 14));
    KeyViewerLayer[] top = layers.Skip(5).ToArray();
    Check(!top[0].Stat && top[1].Stat && !top[2].Stat, "the paste is a key, a stat and a key, on top");
    Check(
      keys.Count == 2 && stats.Count == 1 && keys.All(i => i >= 3) && stats.All(i => i >= 2),
      "the pasted boxes are the picked ones"
    );
    string[] originals = { "k0", "s0", "k1", "s1", "k2" };
    Check(
      top.Select(l => l.Stat ? tab.Stats[l.Index].Id : tab.Keys[l.Index].Id).All(id => !originals.Contains(id)),
      "with new ids"
    );

    tab = Mixed();
    KeyViewerLayoutEdit.Delete(tab, new[] { 1 }, Array.Empty<int>());
    Equal("k0,s0,s1,k2", Order(tab));
    tab = Mixed();
    KeyViewerLayoutEdit.Delete(tab, new[] { 0 }, new[] { 1 });
    Equal("s0,k1,k2", Order(tab));
  }

  [Suite("a new key goes on top of every box, and the stats stay where they were")]
  public static void NewKeysOnTop()
  {
    KeyViewerTab tab = Tab(2, 1);
    KeyViewerOrder.BeforeAddingKeys(tab);
    tab.Keys.Add(new KeyViewerKey { Id = "k2" });
    Equal("k0,k1,s0,k2", Order(tab));
    KeyViewerOrder.BeforeAddingKeys(tab);
    KeyViewerOrder.BeforeAddingKeys(tab);
    tab.Keys.Add(new KeyViewerKey { Id = "k3" });
    Equal("k0,k1,s0,k2,k3", Order(tab));

    tab = Mixed();
    KeyViewerOrder.BeforeAddingKeys(tab);
    tab.Keys.Add(new KeyViewerKey { Id = "k3" });
    Equal("k0,s0,k1,s1,k2,k3", Order(tab));
  }

  [Suite("reading the order again and again allocates nothing once warm")]
  public static void NoAllocation()
  {
    KeyViewerTab tab = Mixed();
    List<KeyViewerLayer> layers = new();
    KeyViewerOrder.Read(tab, layers);
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1000; i++)
      KeyViewerOrder.Read(tab, layers);
    Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
  }

  private static string Xml(KeyViewerStat stat)
  {
    using StringWriter writer = new();
    new XmlSerializer(typeof(KeyViewerStat)).Serialize(writer, stat);
    return writer.ToString();
  }
}
