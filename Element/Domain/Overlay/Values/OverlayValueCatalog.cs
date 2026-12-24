using System.Collections.Generic;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Values;

// Every value a text or a shape can use. The built-in values keep fixed ids;
// values other mods add, and keys saved by mods that aren't loaded, take the
// ids after them for the rest of the session. Changed on the main thread only.
internal static class OverlayValueCatalog
{
  public const int BuiltInCount = (int)OverlayValueId.MakePrevious + 1;

  /// <summary>Built-in and added values together; one value mask holds them all.</summary>
  public const int Capacity = OverlayValueMask.Capacity;

  public static readonly OverlayValueCategory[] Categories =
  {
    OverlayValueCategory.Make,
    OverlayValueCategory.Function,
    OverlayValueCategory.Logic,
    OverlayValueCategory.Progress,
    OverlayValueCategory.Judgement,
    OverlayValueCategory.Time,
    OverlayValueCategory.Speed,
    OverlayValueCategory.Keys,
    OverlayValueCategory.Song,
    OverlayValueCategory.System,
    OverlayValueCategory.Color,
    OverlayValueCategory.Font,
  };

  private static readonly OverlayValueDefinition[] BuiltInDefinitions =
  {
    // The game floors progress to a whole percent and writes X-Accuracy cut at its last digit.
    Fraction(
      OverlayValueId.ProgressStart,
      "progress-start",
      OverlayValueCategory.Progress,
      0,
      0,
      OverlayRounding.Floor
    ),
    Fraction(
      OverlayValueId.ProgressCurrent,
      "progress-current",
      OverlayValueCategory.Progress,
      48.27,
      0,
      OverlayRounding.Floor
    ),
    // The farthest progress from this start at this speed, cut as the progress it is compared with.
    Fraction(
      OverlayValueId.BestProgress,
      "progress-best",
      OverlayValueCategory.Progress,
      72.64,
      0,
      OverlayRounding.Floor
    ),
    Fraction(OverlayValueId.Accuracy, "accuracy", OverlayValueCategory.Judgement, 99.5, 2, OverlayRounding.Truncate),
    // What X-Accuracy can still end at; at the end it reads the same.
    Fraction(
      OverlayValueId.MaxAccuracy,
      "accuracy-max",
      OverlayValueCategory.Judgement,
      99.7,
      2,
      OverlayRounding.Truncate
    ),
    Judgment(OverlayValueId.Overload, "overload", 0),
    Judgment(OverlayValueId.TooEarly, "too-early", 0),
    Judgment(OverlayValueId.VeryEarly, "very-early", 0),
    Judgment(OverlayValueId.EarlyPerfect, "early-perfect", 2),
    Judgment(OverlayValueId.PerfectEarly, "perfect-early", 4),
    Judgment(OverlayValueId.XPerfect, "pure-perfect", 120),
    Judgment(OverlayValueId.PerfectLate, "perfect-late", 4),
    Judgment(OverlayValueId.LatePerfect, "late-perfect", 2),
    Judgment(OverlayValueId.VeryLate, "very-late", 0),
    Judgment(OverlayValueId.TooLate, "too-late", 0),
    Judgment(OverlayValueId.Miss, "miss", 0),
    Number(OverlayValueId.Combo, "combo", OverlayValueCategory.Judgement, 120),
    // The game writes none of these during play: they keep the overlay's own nearest two decimals.
    Fraction(
      OverlayValueId.TimingScale,
      "timing-scale",
      OverlayValueCategory.Judgement,
      100,
      2,
      OverlayRounding.Nearest
    ),
    new(OverlayValueId.CurrentTime, "time-current", OverlayValueCategory.Time, OverlayValueKind.Time, "1:27", 87),
    new(OverlayValueId.TotalTime, "time-total", OverlayValueCategory.Time, OverlayValueKind.Time, "3:48", 228),
    // The level's own time, from the first tile to the last, whether or not it has a song.
    new(OverlayValueId.MapTime, "map-time-current", OverlayValueCategory.Time, OverlayValueKind.Time, "1:25", 85),
    new(OverlayValueId.MapTotalTime, "map-time-total", OverlayValueCategory.Time, OverlayValueKind.Time, "3:41", 221),
    Fraction(OverlayValueId.TileBpm, "tile-bpm", OverlayValueCategory.Speed, 180, 2, OverlayRounding.Nearest),
    Fraction(OverlayValueId.CurrentBpm, "current-bpm", OverlayValueCategory.Speed, 180, 2, OverlayRounding.Nearest),
    Fraction(OverlayValueId.KeysPerSecond, "kps", OverlayValueCategory.Speed, 6, 2, OverlayRounding.Nearest),
    Text(OverlayValueId.SongTitle, "song-title", OverlayValueCategory.Song, "A Dance of Fire and Ice"),
    Number(OverlayValueId.Attempt, "attempt", OverlayValueCategory.Song, 3),
    Number(OverlayValueId.FullAttempt, "full-attempt", OverlayValueCategory.Song, 27),
    Number(OverlayValueId.Fps, "fps", OverlayValueCategory.System, 120),
    // The words of an older overlay's labels; their examples follow the language, as their names do.
    Text(OverlayValueId.ProgressLabel, "progress-label", OverlayValueCategory.Legacy, string.Empty),
    Text(OverlayValueId.AccuracyLabel, "accuracy-label", OverlayValueCategory.Legacy, string.Empty),
    Text(OverlayValueId.TimeLabel, "time-label", OverlayValueCategory.Legacy, string.Empty),
    Color(OverlayValueId.HighlightColor, "highlight-color"),
    // Never saved as a value: put in a formula, it becomes a color picked by hand.
    Colored(OverlayValueId.CustomColor, "custom-color", OverlayValueKind.Color),
    // Never saved as a value either: picked for a color, it makes that color a gradient.
    Colored(OverlayValueId.MakeGradient, "make-gradient", OverlayValueKind.Color),
    // Never saved as a value: put in a fill, it becomes an image picked from the Images folder.
    Colored(OverlayValueId.MakeImage, "make-image", OverlayValueKind.Image),
    Maker(OverlayValueId.MakeNumber, "make-number", OverlayValueKind.Number),
    Maker(OverlayValueId.MakeText, "make-text", OverlayValueKind.Text),
    new(
      OverlayValueId.MakeBool,
      "make-bool",
      OverlayValueCategory.Logic,
      OverlayValueKind.Bool,
      string.Empty,
      double.NaN
    ),
    Maker(OverlayValueId.MakePoint, "make-point", OverlayValueKind.Point),
    Function(OverlayValueId.MakeCondition, "make-condition", OverlayValueKind.Any),
    Maker(OverlayValueId.MakeGroup, "make-group", OverlayValueKind.Any),
    new(
      OverlayValueId.MakeFalse,
      "make-false",
      OverlayValueCategory.Logic,
      OverlayValueKind.Bool,
      string.Empty,
      double.NaN
    ),
    Function(OverlayValueId.MakeRound, "make-round", OverlayValueKind.Number),
    Function(OverlayValueId.MakeMix, "make-mix", OverlayValueKind.Color),
    Function(OverlayValueId.MakeTone, "make-tone", OverlayValueKind.Color),
    Function(OverlayValueId.MakeCut, "make-cut", OverlayValueKind.Text),
    // Never saved as a value: put in, it becomes a font that follows the overlay's default font.
    new(
      OverlayValueId.MakeDefaultFont,
      "default-font",
      OverlayValueCategory.Font,
      OverlayValueKind.Font,
      string.Empty,
      double.NaN
    ),
    // The clock: seconds of the day, to the microsecond; while a video renders it moves a video frame at a time.
    new(OverlayValueId.Clock, "clock", OverlayValueCategory.Time, OverlayValueKind.Time, "14:32:05", 52325),
    new(
      OverlayValueId.PressedKeys,
      "pressed-keys",
      OverlayValueCategory.Keys,
      OverlayValueKind.List,
      "D K",
      double.NaN
    ),
    Number(OverlayValueId.HitCount, "hit-count", OverlayValueCategory.Judgement, 132),
    Text(OverlayValueId.LastHit, "last-hit", OverlayValueCategory.Judgement, OverlayHitWords.XPerfect),
    // Never saved as a value: put in, it becomes a key registered by pressing it.
    new(OverlayValueId.MakeKey, "make-key", OverlayValueCategory.Keys, OverlayValueKind.Key, string.Empty, double.NaN),
    Maker(OverlayValueId.MakeTime, "make-time", OverlayValueKind.Time),
    // Not offered: a list typed out by hand is only read from formulas saved with one.
    Function(OverlayValueId.MakeItems, "make-items", OverlayValueKind.List),
    Function(OverlayValueId.MakeHas, "make-has", OverlayValueKind.Bool),
    Function(OverlayValueId.MakeChanged, "make-changed", OverlayValueKind.Bool),
    Function(OverlayValueId.MakeCount, "make-count", OverlayValueKind.Number),
    Function(OverlayValueId.MakePrevious, "make-previous", OverlayValueKind.Any),
  };

  private static readonly List<OverlayValueDefinition> Definitions = new(BuiltInDefinitions);
  private static readonly Dictionary<string, OverlayValueDefinition> ByKey = CreateIndex();

  public static int Count => Definitions.Count;

  /// <summary>Advances whenever a value is added, withdrawn or comes back, so the dock can rebuild.</summary>
  public static int Version { get; private set; }

  public static OverlayValueDefinition Get(OverlayValueId id) => Definitions[(int)id];

  public static IReadOnlyList<OverlayValueDefinition> All => Definitions;

  public static IReadOnlyList<OverlayValueDefinition> BuiltIn => BuiltInDefinitions;

  public static bool TryGet(string key, out OverlayValueDefinition definition)
  {
    definition = null;
    return key != null && ByKey.TryGetValue(key, out definition);
  }

  /// <summary>
  /// Like <see cref="TryGet"/>, but a mod's key (<c>Mod/key</c>) nobody has
  /// added yet gets a place, so a text keeps it while that mod is missing.
  /// False for other unknown keys, such as a built-in value that was removed.
  /// </summary>
  public static bool TryResolve(string key, out OverlayValueDefinition definition)
  {
    if (TryGet(key, out definition))
      return true;
    bool storage = IsStorageKey(key);
    if ((!storage && !IsExtensionKey(key)) || Definitions.Count >= Capacity)
      return false;
    definition = storage ? MissingStorage(NextId(), key, null, null) : Missing(NextId(), key, null, null);
    Add(definition);
    return true;
  }

  /// <summary>
  /// New keys use the global namespace. Legacy keys keep their original element id.
  /// </summary>
  public static string StorageKey(string element, string storage) => "@" + element + "|" + storage;

  /// <summary>Whether <paramref name="key"/> names a storage (<see cref="StorageKey"/>).</summary>
  public static bool IsStorageKey(string key)
  {
    if (string.IsNullOrEmpty(key) || key.Length < 4 || key[0] != '@')
      return false;
    int bar = key.LastIndexOf('|');
    return bar > 1 && bar < key.Length - 1 && key.IndexOf('}') < 0 && key.IndexOf(':', bar) < 0;
  }

  /// <summary>Publish or update a profile storage by its stable key; <paramref name="name"/> is empty unless typed.</summary>
  public static OverlayValueDefinition RegisterStorage(
    string key,
    string name,
    OverlayValueKind kind,
    OverlayVariable keepsChangeOf = null
  )
  {
    OverlayValueId id;
    if (ByKey.TryGetValue(key, out OverlayValueDefinition existing))
      id = existing.Id;
    else if (Definitions.Count < Capacity)
      id = NextId();
    else
      return null;
    OverlayValueDefinition definition = new(
      id,
      key,
      OverlayValueCategory.Storage,
      kind,
      string.Empty,
      double.NaN,
      Given(name),
      keepsChangeOf: keepsChangeOf
    );
    if (
      existing != null
      && existing.Available
      && existing.Kind == kind
      && existing.GivenName?.Korean == definition.GivenName?.Korean
      && existing.KeepsChangeOf?.Serialize() == keepsChangeOf?.Serialize()
    )
      return existing;
    if (existing != null)
      Replace(definition);
    else
      Add(definition);
    return definition;
  }

  /// <summary>Retire an inactive key while keeping its id stable for undo and profile switches.</summary>
  public static void WithdrawStorage(string key)
  {
    if (
      !TryGet(key, out OverlayValueDefinition value)
      || value.Category != OverlayValueCategory.Storage
      || !value.Available
    )
      return;
    Replace(MissingStorage(value.Id, key, value.Group, value.GivenName?.Korean, value.Kind, value.KeepsChangeOf));
  }

  /// <summary>
  /// Adds another mod's value, or brings back one with the same key: a text
  /// already using the key starts showing it. Null when the key isn't a
  /// mod's key or the catalog is full.
  /// </summary>
  public static OverlayValueDefinition Register(
    string key,
    OverlayValueGroup group,
    OverlayValueKind kind,
    string koreanName,
    string englishName,
    double sampleNumber,
    string sampleText
  )
  {
    if (!IsExtensionKey(key))
      return null;
    OverlayValueId id;
    if (ByKey.TryGetValue(key, out OverlayValueDefinition existing))
      id = existing.Id;
    else if (Definitions.Count < Capacity)
      id = NextId();
    else
      return null;
    string sample = kind switch
    {
      OverlayValueKind.Text => sampleText ?? string.Empty,
      OverlayValueKind.Time => ClockText(sampleNumber),
      _ => SampleText(sampleNumber),
    };
    OverlayValueDefinition definition = new(
      id,
      key,
      OverlayValueCategory.Extension,
      kind,
      sample,
      kind is OverlayValueKind.Number or OverlayValueKind.Time ? sampleNumber : double.NaN,
      new OverlayGivenName(koreanName, englishName),
      group
    );
    if (existing != null)
      Replace(definition);
    else
      Add(definition);
    return definition;
  }

  /// <summary>
  /// The mod that added <paramref name="key"/> went away or was turned off.
  /// Its id and name stay so texts keep it; it comes back on the next
  /// <see cref="Register"/>.
  /// </summary>
  public static void Withdraw(string key)
  {
    if (!TryGet(key, out OverlayValueDefinition value) || !value.IsExtension || !value.Available)
      return;
    Replace(Missing(value.Id, key, value.Group, value.GivenName, value.Kind));
  }

  /// <summary>
  /// The dock's headings in order: the built-in categories, then each added
  /// group in the order it arrived. Only values that can be added are listed.
  /// </summary>
  public static List<OverlayValueSection> Sections()
  {
    List<OverlayValueSection> sections = new();
    foreach (OverlayValueCategory category in Categories)
    {
      List<OverlayValueDefinition> values = new();
      foreach (OverlayValueDefinition value in BuiltInDefinitions)
        if (
          value.Category == category
          && value.Id != OverlayValueId.MakeItems
          && (category != OverlayValueCategory.Make || value.Id == OverlayValueId.MakeText)
        )
          values.Add(value);
      if (category == OverlayValueCategory.Function)
        values.Sort(
          (a, b) => Functions.OverlayFunctions.OrderOf(a.Id).CompareTo(Functions.OverlayFunctions.OrderOf(b.Id))
        );
      sections.Add(new OverlayValueSection(category, null, values));
    }
    // Every storage in this profile is available to all elements.
    List<OverlayValueDefinition> storages = new();
    for (int i = BuiltInCount; i < Definitions.Count; i++)
      if (Definitions[i].Category == OverlayValueCategory.Storage && Definitions[i].Available)
        storages.Add(Definitions[i]);
    sections.Add(new OverlayValueSection(OverlayValueCategory.Storage, null, storages));
    List<OverlayValueGroup> groups = new();
    List<List<OverlayValueDefinition>> grouped = new();
    for (int i = BuiltInCount; i < Definitions.Count; i++)
    {
      OverlayValueDefinition value = Definitions[i];
      if (!value.Available || value.Group == null || value.Category == OverlayValueCategory.Storage)
        continue;
      int index = groups.IndexOf(value.Group);
      if (index < 0)
      {
        groups.Add(value.Group);
        grouped.Add(new List<OverlayValueDefinition>());
        index = groups.Count - 1;
      }
      grouped[index].Add(value);
    }
    for (int i = 0; i < groups.Count; i++)
      sections.Add(new OverlayValueSection(OverlayValueCategory.Extension, groups[i], grouped[i]));
    return sections;
  }

  /// <summary>
  /// The dock's list of places: each built-in category that has values,
  /// then one folder per mod in the order its values arrived, holding every
  /// group that mod made. A mod's groups never become places of their own.
  /// </summary>
  public static List<OverlayValueFolder> Folders()
  {
    List<OverlayValueFolder> folders = new();
    List<string> sources = new();
    List<List<OverlayValueSection>> bySource = new();
    foreach (OverlayValueSection section in Sections())
    {
      if (section.Values.Count == 0)
        continue;
      if (section.Group == null)
      {
        folders.Add(new OverlayValueFolder(section.Category, null, null, new[] { section }));
        continue;
      }
      int index = sources.IndexOf(section.Group.Source);
      if (index < 0)
      {
        sources.Add(section.Group.Source);
        bySource.Add(new List<OverlayValueSection>());
        index = sources.Count - 1;
      }
      bySource[index].Add(section);
    }
    for (int i = 0; i < sources.Count; i++)
    {
      // The mod's name as its first group gives it.
      string name = bySource[i][0].Group.SourceName;
      folders.Add(new OverlayValueFolder(OverlayValueCategory.Extension, sources[i], name, bySource[i]));
    }
    return folders;
  }

  /// <summary>
  /// A mod's key: the mod's id, a slash, then lowercase letters, digits and
  /// dashes, such as <c>Fingering/left-keys</c>. Both parts start with a
  /// letter, so a calculation such as <c>10-4/2</c> is never taken for one.
  /// </summary>
  public static bool IsExtensionKey(string key)
  {
    if (string.IsNullOrEmpty(key) || key.Length > 96)
      return false;
    int slash = key.IndexOf('/');
    if (slash <= 0 || slash == key.Length - 1 || key.IndexOf('/', slash + 1) >= 0)
      return false;
    if (!IsAsciiLetter(key[0]) || !(key[slash + 1] >= 'a' && key[slash + 1] <= 'z'))
      return false;
    for (int i = 0; i < slash; i++)
    {
      char c = key[i];
      if (!(char.IsLetterOrDigit(c) && c < 128) && c != '_' && c != '-' && c != '.')
        return false;
    }
    for (int i = slash + 1; i < key.Length; i++)
    {
      char c = key[i];
      if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-'))
        return false;
    }
    return true;
  }

  private static bool IsAsciiLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

  public static bool IsLegacy(OverlayValueDefinition value) => value.Category == OverlayValueCategory.Legacy;

  public static OverlayValueMask Bit(OverlayValueId id) => OverlayValueMask.Of(id);

  /// <summary>Forgets every added value; for tests that need the built-in catalog alone.</summary>
  internal static void ForgetExtensions()
  {
    for (int i = Definitions.Count - 1; i >= BuiltInCount; i--)
    {
      ByKey.Remove(Definitions[i].Key);
      Definitions.RemoveAt(i);
    }
    Version++;
  }

  private static OverlayValueId NextId() => (OverlayValueId)Definitions.Count;

  private static void Add(OverlayValueDefinition definition)
  {
    Definitions.Add(definition);
    ByKey[definition.Key] = definition;
    Version++;
  }

  private static void Replace(OverlayValueDefinition definition)
  {
    Definitions[(int)definition.Id] = definition;
    ByKey[definition.Key] = definition;
    Version++;
  }

  // Calculations keep a missing value as a number, so a formula using it
  // stays whole until its mod is back. One nobody added this session is
  // named by its key, which says which mod it needs.
  private static OverlayValueDefinition Missing(
    OverlayValueId id,
    string key,
    OverlayValueGroup group,
    OverlayGivenName name,
    OverlayValueKind kind = OverlayValueKind.Number
  ) => new(id, key, OverlayValueCategory.Extension, kind, string.Empty, double.NaN, name, group, false);

  private static OverlayValueDefinition MissingStorage(
    OverlayValueId id,
    string key,
    OverlayValueGroup owner,
    string name,
    OverlayValueKind kind = OverlayValueKind.Any,
    OverlayVariable keepsChangeOf = null
  ) =>
    new(
      id,
      key,
      OverlayValueCategory.Storage,
      kind,
      string.Empty,
      double.NaN,
      Given(name),
      owner,
      false,
      keepsChangeOf: keepsChangeOf
    );

  // What the player typed is the same in every language; nothing typed is no name.
  private static OverlayGivenName Given(string name) =>
    string.IsNullOrEmpty(name) ? null : new OverlayGivenName(name, name);

  private static string ClockText(double seconds)
  {
    if (double.IsNaN(seconds) || double.IsInfinity(seconds))
      return "0:00";
    long whole = (long)System.Math.Round(System.Math.Abs(seconds));
    return (seconds < 0 ? "-" : "") + (whole / 60) + ":" + (whole % 60).ToString("00");
  }

  private static OverlayValueDefinition Number(
    OverlayValueId id,
    string key,
    OverlayValueCategory category,
    double sample
  ) => new(id, key, category, OverlayValueKind.Number, SampleText(sample), sample);

  // A number with decimals: shown at <paramref name="digits"/> unless a place chooses up to four, cut the game's way.
  // Its example is too, so digits have decimals to show in the editor while no level plays.
  private static OverlayValueDefinition Fraction(
    OverlayValueId id,
    string key,
    OverlayValueCategory category,
    double sample,
    int digits,
    OverlayRounding rounding
  ) =>
    new(
      id,
      key,
      category,
      OverlayValueKind.Number,
      SampleText(OverlayValueNumbers.Cut(sample, digits, rounding)),
      sample,
      digits: digits,
      mostDigits: OverlayValueNumbers.Most,
      rounding: rounding
    );

  private static OverlayValueDefinition Judgment(OverlayValueId id, string key, double sample) =>
    Number(id, key, OverlayValueCategory.Judgement, sample);

  private static OverlayValueDefinition Text(
    OverlayValueId id,
    string key,
    OverlayValueCategory category,
    string sample
  ) => new(id, key, category, OverlayValueKind.Text, sample, double.NaN);

  private static OverlayValueDefinition Maker(OverlayValueId id, string key, OverlayValueKind kind) =>
    new(id, key, OverlayValueCategory.Make, kind, string.Empty, double.NaN);

  // A function: never saved as a value, it becomes a function piece with slots of its own.
  private static OverlayValueDefinition Function(OverlayValueId id, string key, OverlayValueKind kind) =>
    new(id, key, OverlayValueCategory.Function, kind, string.Empty, double.NaN);

  // A color, a gradient or a picture made on the spot, listed with the highlight color.
  private static OverlayValueDefinition Colored(OverlayValueId id, string key, OverlayValueKind kind) =>
    new(id, key, OverlayValueCategory.Color, kind, string.Empty, double.NaN);

  private static OverlayValueDefinition Color(OverlayValueId id, string key) =>
    new(id, key, OverlayValueCategory.Color, OverlayValueKind.Color, string.Empty, double.NaN);

  private static string SampleText(double sample) => sample.ToString(System.Globalization.CultureInfo.InvariantCulture);

  private static Dictionary<string, OverlayValueDefinition> CreateIndex()
  {
    Dictionary<string, OverlayValueDefinition> index = new();
    for (int i = 0; i < BuiltInDefinitions.Length; i++)
    {
      if ((int)BuiltInDefinitions[i].Id != i)
        throw new System.InvalidOperationException("Overlay value " + BuiltInDefinitions[i].Key + " is out of order.");
      index.Add(BuiltInDefinitions[i].Key, BuiltInDefinitions[i]);
    }
    return index;
  }
}
