using Element.Domain.Overlay.Variables;

namespace Element.Presentation.OverlayEditor.Parts.Storage;

/// <summary>What the storage panel's presses do to the storages being edited.</summary>
internal interface IStorageActions
{
  /// <summary>A new storage of <paramref name="type"/>, at the end, its first value opened in the dock.</summary>
  void Add(OverlayValueType type);

  /// <summary>The storage holds <paramref name="type"/> from now on, starting from that type's first value.</summary>
  void ChangeType(string storage, OverlayValueType type);

  void Rename(string storage, string name);

  void Remove(string storage);

  void Reveal(string control);

  /// <summary>A new condition at the end of the storage's, its 만약 opened in the dock.</summary>
  void AddRule(string storage);

  void RemoveRule(string storage, int rule);

  /// <summary>The condition <paramref name="from"/> runs where <paramref name="to"/> is; the ones between make room.</summary>
  void MoveRule(string storage, int from, int to);

  /// <summary>Opens the field <paramref name="key"/> in the dock, or closes it if open.</summary>
  void Open(string key);
}
