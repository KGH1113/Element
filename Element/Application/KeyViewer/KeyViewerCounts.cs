using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;

namespace Element.Application.KeyViewer;

/// <summary>Press totals follow a tab across layout edits. Replays have their own copy.</summary>
internal sealed class KeyViewerCounts
{
  private readonly object _gate = new();
  private readonly Dictionary<string, Dictionary<string, int>> _live;
  private readonly Dictionary<KeyViewerPlay, string> _playing = new();
  private Dictionary<string, Dictionary<string, int>> _replay;
  private long _version;

  public KeyViewerCounts(Dictionary<string, Dictionary<string, int>> saved = null) => _live = saved ?? new();

  public event Action Reset;

  public KeyViewerPlay Create(KeyViewerTab tab, KeyViewerNoteSettings notes)
  {
    var play = new KeyViewerPlay(tab, notes);
    var bank = _replay ?? _live;
    string[] ids = new string[tab.Keys.Count * 2];
    Dictionary<string, (int, int)> initial = new();
    lock (_gate)
    {
      if (!bank.TryGetValue(tab.Id, out var counts) || counts == null)
        bank[tab.Id] = counts = new();
      for (int i = 0; i < tab.Keys.Count; i++)
      {
        string id = tab.Keys[i].Id;
        ids[i * 2] = "key/" + id;
        ids[i * 2 + 1] = "ghost/" + id;
        counts.TryGetValue(ids[i * 2], out int owner);
        counts.TryGetValue(ids[i * 2 + 1], out int ghost);
        counts[ids[i * 2]] = owner;
        counts[ids[i * 2 + 1]] = ghost;
        initial[id] = (owner, ghost);
      }
      play.CountChanged += (index, ghost, count) =>
      {
        lock (_gate)
        {
          counts[ids[index * 2 + (ghost ? 1 : 0)]] = count;
          if (bank == _live)
            _version++;
        }
      };
    }
    play.RestoreCounts(initial);
    if (bank == _live)
      _playing.Add(play, tab.Id);
    return play;
  }

  public void Release(KeyViewerPlay play) => _playing.Remove(play);

  /// <summary>Clear every key and ghost in this viewer, including copies on other overlays. Replays keep their own totals.</summary>
  public void ClearTab(string tabId)
  {
    lock (_gate)
    {
      if (!_live.TryGetValue(tabId, out var counts) || counts == null)
        return;
      // Live plays keep writing to this same dictionary after the reset.
      counts.Clear();
      _version++;
    }
    foreach (var pair in _playing)
      if (pair.Value == tabId)
        pair.Key.RestoreCounts(null);
  }

  /// <summary>How many times a key of the viewer <paramref name="tabId"/> was pressed.</summary>
  public int Count(string tabId, string keyId)
  {
    lock (_gate)
      return
        _live.TryGetValue(tabId ?? "", out var counts)
        && counts != null
        && counts.TryGetValue("key/" + keyId, out int count)
        ? count
        : 0;
  }

  /// <summary>Sets a key's count, as the player typed it in the viewer editor; plays showing that viewer follow.</summary>
  public void SetCount(string tabId, string keyId, int count)
  {
    Dictionary<string, (int, int)> shown = new();
    lock (_gate)
    {
      if (!_live.TryGetValue(tabId, out var counts) || counts == null)
        _live[tabId] = counts = new();
      counts["key/" + keyId] = Math.Max(0, count);
      _version++;
      foreach (var pair in counts)
        if (pair.Key.StartsWith("key/", StringComparison.Ordinal))
        {
          string id = pair.Key.Substring(4);
          counts.TryGetValue("ghost/" + id, out int ghost);
          shown[id] = (pair.Value, ghost);
        }
    }
    foreach (var pair in _playing)
      if (pair.Value == tabId)
        pair.Key.RestoreCounts(shown);
  }

  public void BeginReplay(Dictionary<string, Dictionary<string, int>> saved)
  {
    _replay = saved == null ? new() : Copy(saved);
    Reset?.Invoke();
  }

  public void EndReplay()
  {
    if (_replay == null)
      return;
    _replay = null;
    Reset?.Invoke();
  }

  public Dictionary<string, Dictionary<string, int>> Capture()
  {
    lock (_gate)
      return Copy(_live);
  }

  public Dictionary<string, Dictionary<string, int>> ChangesSince(long saved, out long version)
  {
    lock (_gate)
    {
      version = _version;
      return saved == version ? null : Copy(_live);
    }
  }

  private static Dictionary<string, Dictionary<string, int>> Copy(Dictionary<string, Dictionary<string, int>> source)
  {
    Dictionary<string, Dictionary<string, int>> copy = new();
    foreach (var tab in source)
      if (tab.Value != null)
        copy[tab.Key] = new(tab.Value);
    return copy;
  }
}
