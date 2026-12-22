using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts;
using T = Element.Presentation.Localization.Strings.Storage;

namespace Element.Presentation.Overlay.Values;

/// <summary>
/// What a storage is called: the name the player typed, or else what it does,
/// in the language shown now. Element saves no name of its own.
/// </summary>
internal static class StorageNames
{
  public static string Of(OverlayStorageSettings storage) => Typed(storage.Name) ?? Automatic(storage);

  /// <summary>The same for the storage as the catalog holds it.</summary>
  public static string Of(OverlayValueDefinition storage) =>
    Typed(storage.KoreanName) ?? Automatic(storage.KeepsChangeOf);

  /// <summary>What <paramref name="storage"/> is called while no name is typed.</summary>
  public static string Automatic(OverlayStorageSettings storage) => Automatic(OverlayChangeTime.Watched(storage));

  private static string Automatic(OverlayVariable watched)
  {
    if (watched == null)
      return T.Unnamed;
    if (watched.Count != 1 || watched[0].Kind != OverlayPieceKind.Value)
      return T.WhenValueChanged;
    OverlayValueDefinition value = OverlayValueCatalog.Get(watched[0].Value);
    // Another storage goes by its typed name only: two that watch each other would name themselves for ever.
    string name = value.IsStorage ? Typed(value.KoreanName) : ValueSectionNames.ValueName(value);
    return name == null ? T.WhenValueChanged : T.WhenChanged(name);
  }

  private static string Typed(string name) => string.IsNullOrWhiteSpace(name) ? null : name.Trim();
}
