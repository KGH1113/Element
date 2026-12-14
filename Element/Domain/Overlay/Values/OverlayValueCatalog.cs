using System.Collections.Generic;

namespace Element.Domain.Overlay.Values;

// Every value a text or a shape can use. The built-in values keep fixed ids;
// values other mods add, and keys saved by mods that aren't loaded, take the
// ids after them for the rest of the session. Changed on the main thread only.
internal static class OverlayValueCatalog
{
  public const int BuiltInCount = (int)OverlayValueId.MakeCount + 1;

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
      "시작 지점",
      "Start",
      0,
      0,
      OverlayRounding.Floor
    ),
    Fraction(
      OverlayValueId.ProgressCurrent,
      "progress-current",
      OverlayValueCategory.Progress,
      "현재 진행도",
      "Current",
      48,
      0,
      OverlayRounding.Floor
    ),
    Fraction(
      OverlayValueId.Accuracy,
      "accuracy",
      OverlayValueCategory.Judgement,
      "절대 정확도",
      "X-Accuracy",
      99.5,
      2,
      OverlayRounding.Truncate
    ),
    Judgment(OverlayValueId.Overload, "overload", "Overload", 0),
    Judgment(OverlayValueId.TooEarly, "too-early", "Too Early", 0),
    Judgment(OverlayValueId.VeryEarly, "very-early", "Very Early", 0),
    Judgment(OverlayValueId.EarlyPerfect, "early-perfect", "Early Perfect", 2),
    Judgment(OverlayValueId.PerfectEarly, "perfect-early", "Perfect −", 4),
    Judgment(OverlayValueId.PurePerfect, "pure-perfect", "Pure Perfect", 120),
    Judgment(OverlayValueId.PerfectLate, "perfect-late", "Perfect +", 4),
    Judgment(OverlayValueId.LatePerfect, "late-perfect", "Late Perfect", 2),
    Judgment(OverlayValueId.VeryLate, "very-late", "Very Late", 0),
    Judgment(OverlayValueId.TooLate, "too-late", "Too Late", 0),
    Judgment(OverlayValueId.Miss, "miss", "Miss", 0),
    Number(OverlayValueId.Combo, "combo", OverlayValueCategory.Judgement, "콤보", "Combo", 120),
    // The game writes none of these during play: they keep the overlay's own nearest two decimals.
    Fraction(
      OverlayValueId.TimingScale,
      "timing-scale",
      OverlayValueCategory.Judgement,
      "타이밍 배율",
      "Timing scale",
      100,
      2,
      OverlayRounding.Nearest
    ),
    new(
      OverlayValueId.CurrentTime,
      "time-current",
      OverlayValueCategory.Time,
      OverlayValueKind.Time,
      "현재 시간",
      "Elapsed time",
      "1:27",
      87
    ),
    new(
      OverlayValueId.TotalTime,
      "time-total",
      OverlayValueCategory.Time,
      OverlayValueKind.Time,
      "전체 시간",
      "Total time",
      "3:48",
      228
    ),
    // The level's own time, from the first tile to the last, whether or not it has a song.
    new(
      OverlayValueId.MapTime,
      "map-time-current",
      OverlayValueCategory.Time,
      OverlayValueKind.Time,
      "맵 시간",
      "Map time",
      "1:25",
      85
    ),
    new(
      OverlayValueId.MapTotalTime,
      "map-time-total",
      OverlayValueCategory.Time,
      OverlayValueKind.Time,
      "맵 전체 시간",
      "Map length",
      "3:41",
      221
    ),
    Fraction(
      OverlayValueId.TileBpm,
      "tile-bpm",
      OverlayValueCategory.Speed,
      "타일 BPM",
      "Tile BPM",
      180,
      2,
      OverlayRounding.Nearest
    ),
    Fraction(
      OverlayValueId.CurrentBpm,
      "current-bpm",
      OverlayValueCategory.Speed,
      "현재 BPM",
      "Current BPM",
      180,
      2,
      OverlayRounding.Nearest
    ),
    Fraction(
      OverlayValueId.KeysPerSecond,
      "kps",
      OverlayValueCategory.Speed,
      "초당 입력 수",
      "Keys per second",
      6,
      2,
      OverlayRounding.Nearest
    ),
    Text(
      OverlayValueId.SongTitle,
      "song-title",
      OverlayValueCategory.Song,
      "곡 제목",
      "Song title",
      "A Dance of Fire and Ice"
    ),
    Number(OverlayValueId.Attempt, "attempt", OverlayValueCategory.Song, "시도 횟수", "Attempts", 3),
    Number(
      OverlayValueId.FullAttempt,
      "full-attempt",
      OverlayValueCategory.Song,
      "전체 시도 횟수",
      "Full attempts",
      27
    ),
    Number(OverlayValueId.Fps, "fps", OverlayValueCategory.System, "FPS", "FPS", 120),
    Text(
      OverlayValueId.ProgressLabel,
      "progress-label",
      OverlayValueCategory.Legacy,
      "'진행도'",
      "'Progress'",
      "진행도"
    ),
    Text(
      OverlayValueId.AccuracyLabel,
      "accuracy-label",
      OverlayValueCategory.Legacy,
      "'절대 정확도'",
      "'X-Accuracy'",
      "절대 정확도"
    ),
    Text(
      OverlayValueId.TimeLabel,
      "time-label",
      OverlayValueCategory.Legacy,
      "'음악·맵 시간'",
      "'Music / map time'",
      "음악 시간"
    ),
    Color(OverlayValueId.HighlightColor, "highlight-color", "하이라이트 색", "Highlight color"),
    // Never saved as a value: put in a formula, it becomes a color picked by hand.
    Colored(OverlayValueId.CustomColor, "custom-color", OverlayValueKind.Color, "커스텀 색", "Custom color"),
    // Never saved as a value either: picked for a color, it makes that color a gradient.
    Colored(OverlayValueId.MakeGradient, "make-gradient", OverlayValueKind.Color, "그라데이션", "Gradient"),
    // Never saved as a value: put in a fill, it becomes an image picked from the Images folder.
    Colored(OverlayValueId.MakeImage, "make-image", OverlayValueKind.Image, "이미지", "Image"),
    Maker(OverlayValueId.MakeNumber, "make-number", OverlayValueKind.Number, "숫자", "Number"),
    Maker(OverlayValueId.MakeText, "make-text", OverlayValueKind.Text, "글자", "Text"),
    new(OverlayValueId.MakeBool, "make-bool", OverlayValueCategory.Logic, OverlayValueKind.Bool, "참", "True", string.Empty, double.NaN),
    // A comparison's sign is edited inside the comparison, and ( ) on the keypad make a group: neither is offered.
    Maker(OverlayValueId.MakeCompare, "make-compare", OverlayValueKind.Compare, "비교 기호", "Comparison"),
    Maker(OverlayValueId.MakePoint, "make-point", OverlayValueKind.Point, "자리", "Point"),
    Function(OverlayValueId.MakeCondition, "make-condition", OverlayValueKind.Any, "조건", "Condition"),
    Maker(OverlayValueId.MakeGroup, "make-group", OverlayValueKind.Any, "묶음", "Group"),
    new(OverlayValueId.MakeFalse, "make-false", OverlayValueCategory.Logic, OverlayValueKind.Bool, "거짓", "False", string.Empty, double.NaN),
    // A comparison list works out true or false from its rows: a function, listed with the others.
    Function(OverlayValueId.MakeList, "make-list", OverlayValueKind.Bool, "비교 목록", "Comparisons"),
    Function(OverlayValueId.MakeMap, "make-map", OverlayValueKind.Number, "범위 바꾸기", "Map range"),
    Function(OverlayValueId.MakeRound, "make-round", OverlayValueKind.Number, "자릿수", "Digits"),
    Function(OverlayValueId.MakeMod, "make-mod", OverlayValueKind.Number, "나머지", "Remainder"),
    Function(OverlayValueId.MakeMix, "make-mix", OverlayValueKind.Color, "섞기", "Mix"),
    Function(OverlayValueId.MakeTone, "make-tone", OverlayValueKind.Color, "색 조절", "Adjust color"),
    Function(OverlayValueId.MakeCut, "make-cut", OverlayValueKind.Text, "글자 자르기", "Shorten"),
    Function(OverlayValueId.MakeSteps, "make-steps", OverlayValueKind.Any, "범위에 따라", "By range"),
    // Never saved as a value: put in, it becomes a font that follows the overlay's default font.
    new(
      OverlayValueId.MakeDefaultFont,
      "default-font",
      OverlayValueCategory.Font,
      OverlayValueKind.Font,
      "기본 글꼴",
      "Default font",
      string.Empty,
      double.NaN
    ),
    // The clock: seconds of the day, to the microsecond; while a video renders it moves a video frame at a time.
    new(
      OverlayValueId.Clock,
      "clock",
      OverlayValueCategory.Time,
      OverlayValueKind.Time,
      "현재 시각",
      "Clock",
      "14:32:05",
      52325
    ),
    new(
      OverlayValueId.PressedKeys,
      "pressed-keys",
      OverlayValueCategory.Keys,
      OverlayValueKind.List,
      "눌린 키",
      "Keys held",
      "D K",
      double.NaN
    ),
    Number(OverlayValueId.HitCount, "hit-count", OverlayValueCategory.Judgement, "판정 횟수", "Judgments", 132),
    Text(OverlayValueId.LastHit, "last-hit", OverlayValueCategory.Judgement, "방금 판정", "Last judgment", "Pure Perfect"),
    // Never saved as a value: put in, it becomes a key registered by pressing it.
    new(
      OverlayValueId.MakeKey,
      "make-key",
      OverlayValueCategory.Keys,
      OverlayValueKind.Key,
      "키",
      "Key",
      string.Empty,
      double.NaN
    ),
    Maker(OverlayValueId.MakeTime, "make-time", OverlayValueKind.Time, "시각", "Time"),
    // Not offered: a list typed out by hand is only read from formulas saved with one.
    Function(OverlayValueId.MakeItems, "make-items", OverlayValueKind.List, "리스트", "List"),
    Function(OverlayValueId.MakeTimeText, "make-time-text", OverlayValueKind.Text, "시각 쓰기", "Write time"),
    Function(OverlayValueId.MakeHas, "make-has", OverlayValueKind.Bool, "포함", "Includes"),
    Function(OverlayValueId.MakeChanged, "make-changed", OverlayValueKind.Bool, "방금 바뀜", "Just changed"),
    Function(OverlayValueId.MakeStorageRef, "make-storage-ref", OverlayValueKind.Any, "다른 저장공간", "Pick storage"),
    Function(OverlayValueId.MakeCount, "make-count", OverlayValueKind.Number, "개수", "Count"),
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
    definition = storage ? MissingStorage(NextId(), key, null, null) : Missing(NextId(), key, null, null, null);
    Add(definition);
    return true;
  }

  /// <summary>
  /// The key a storage is read by in formulas: <c>@element|storage</c>, the
  /// element's id (which may hold a slash) and the storage's own key.
  /// </summary>
  public static string StorageKey(string element, string storage) => "@" + element + "|" + storage;

  /// <summary>Whether <paramref name="key"/> names a storage (<see cref="StorageKey"/>).</summary>
  public static bool IsStorageKey(string key)
  {
    if (string.IsNullOrEmpty(key) || key.Length < 4 || key[0] != '@')
      return false;
    int bar = key.LastIndexOf('|');
    return bar > 1 && bar < key.Length - 1 && key.IndexOf('}') < 0 && key.IndexOf(':') < 0;
  }

  /// <summary>
  /// Adds an element's storage, or renames it or changes its type: a formula
  /// already reading the key keeps reading it. The element is its group, so
  /// the dock can name whose it is. Null when the catalog is full.
  /// </summary>
  public static OverlayValueDefinition RegisterStorage(
    string element,
    string elementName,
    string storage,
    string name,
    OverlayValueKind kind
  )
  {
    string key = StorageKey(element, storage);
    OverlayValueId id;
    if (ByKey.TryGetValue(key, out OverlayValueDefinition existing))
      id = existing.Id;
    else if (Definitions.Count < Capacity)
      id = NextId();
    else
      return null;
    OverlayValueGroup owner = new(element, elementName, elementName, elementName);
    OverlayValueDefinition definition = new(
      id,
      key,
      OverlayValueCategory.Storage,
      kind,
      name,
      name,
      string.Empty,
      double.NaN,
      owner
    );
    if (
      existing != null
      && existing.Available
      && existing.Kind == kind
      && existing.KoreanName == name
      && existing.Group?.SourceName == owner.SourceName
    )
      return existing;
    if (existing != null)
      Replace(definition);
    else
      Add(definition);
    return definition;
  }

  /// <summary>A storage was deleted, or its element was: formulas reading it keep its name and show nothing.</summary>
  public static void WithdrawStorage(string key)
  {
    if (!TryGet(key, out OverlayValueDefinition value) || value.Category != OverlayValueCategory.Storage || !value.Available)
      return;
    Replace(MissingStorage(value.Id, key, value.Group, value.KoreanName, value.Kind));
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
      koreanName,
      englishName,
      sample,
      kind is OverlayValueKind.Number or OverlayValueKind.Time ? sampleNumber : double.NaN,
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
    Replace(Missing(value.Id, key, value.Group, value.KoreanName, value.EnglishName, value.Kind));
  }

  /// <summary>
  /// The dock's headings in order: the built-in categories, then each added
  /// group in the order it arrived. Only values that can be added are listed.
  /// </summary>
  private static int FunctionPlace(OverlayValueId id) =>
    id == OverlayValueId.MakeCondition ? 0
    : id == OverlayValueId.MakeList ? 1
    : Functions.OverlayFunctions.OrderOf(id) is var order and >= 0 ? 2 + order
    : int.MaxValue;

  public static List<OverlayValueSection> Sections()
  {
    List<OverlayValueSection> sections = new();
    foreach (OverlayValueCategory category in Categories)
    {
      List<OverlayValueDefinition> values = new();
      foreach (OverlayValueDefinition value in BuiltInDefinitions)
        if (value.Category == category && value.Id != OverlayValueId.MakeItems)
          values.Add(value);
      // Functions stand in the order the functions have, not the order their ids were added in: a condition and a
      // comparison list first, what is used most.
      if (category == OverlayValueCategory.Function)
        values.Sort((a, b) => FunctionPlace(a.Id).CompareTo(FunctionPlace(b.Id)));
      sections.Add(new OverlayValueSection(category, null, values));
    }
    // Storages stand in one place of their own; the dock lists the ones of the element being edited.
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
        folders.Add(
          new OverlayValueFolder(
            section.Category,
            null,
            CategoryName(section.Category, true),
            CategoryName(section.Category, false),
            new[] { section }
          )
        );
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
      // The mod's name as its first group gives it; one name in both languages.
      string name = bySource[i][0].Group.SourceName;
      folders.Add(new OverlayValueFolder(OverlayValueCategory.Extension, sources[i], name, name, bySource[i]));
    }
    return folders;
  }

  /// <summary>A built-in category's name, in Korean or in English.</summary>
  public static string CategoryName(OverlayValueCategory category, bool korean) =>
    category switch
    {
      OverlayValueCategory.Progress => korean ? "진행" : "Progress",
      OverlayValueCategory.Judgement => korean ? "판정" : "Judgment",
      OverlayValueCategory.Time => korean ? "시간" : "Time",
      OverlayValueCategory.Speed => korean ? "속도" : "Speed",
      OverlayValueCategory.Make => korean ? "고정 값" : "Fixed values",
      OverlayValueCategory.Function => korean ? "함수" : "Functions",
      OverlayValueCategory.Logic => korean ? "참·거짓" : "True or false",
      OverlayValueCategory.Song => korean ? "곡·기록" : "Song",
      OverlayValueCategory.Color => korean ? "색" : "Colors",
      OverlayValueCategory.Font => korean ? "글꼴" : "Fonts",
      OverlayValueCategory.Keys => korean ? "키" : "Keys",
      OverlayValueCategory.Storage => korean ? "저장공간" : "Storage",
      _ => korean ? "시스템" : "System",
    };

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
    string koreanName,
    string englishName,
    OverlayValueKind kind = OverlayValueKind.Number
  ) =>
    new(
      id,
      key,
      OverlayValueCategory.Extension,
      kind,
      koreanName ?? key,
      englishName ?? key,
      string.Empty,
      double.NaN,
      group,
      false
    );

  private static OverlayValueDefinition MissingStorage(
    OverlayValueId id,
    string key,
    OverlayValueGroup owner,
    string name,
    OverlayValueKind kind = OverlayValueKind.Any
  ) =>
    new(
      id,
      key,
      OverlayValueCategory.Storage,
      kind,
      name ?? key,
      name ?? key,
      string.Empty,
      double.NaN,
      owner,
      false
    );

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
    string korean,
    string english,
    double sample
  ) => new(id, key, category, OverlayValueKind.Number, korean, english, SampleText(sample), sample);

  // A number with decimals: shown at <paramref name="digits"/> unless a place chooses up to four, cut the game's way.
  private static OverlayValueDefinition Fraction(
    OverlayValueId id,
    string key,
    OverlayValueCategory category,
    string korean,
    string english,
    double sample,
    int digits,
    OverlayRounding rounding
  ) =>
    new(
      id,
      key,
      category,
      OverlayValueKind.Number,
      korean,
      english,
      SampleText(sample),
      sample,
      digits: digits,
      mostDigits: OverlayValueNumbers.Most,
      rounding: rounding
    );

  // A judgment count: its name is the game's own word in both languages.
  private static OverlayValueDefinition Judgment(OverlayValueId id, string key, string name, double sample) =>
    Number(id, key, OverlayValueCategory.Judgement, name, name, sample);

  private static OverlayValueDefinition Text(
    OverlayValueId id,
    string key,
    OverlayValueCategory category,
    string korean,
    string english,
    string sample
  ) => new(id, key, category, OverlayValueKind.Text, korean, english, sample, double.NaN);

  private static OverlayValueDefinition Maker(
    OverlayValueId id,
    string key,
    OverlayValueKind kind,
    string korean,
    string english
  ) => new(id, key, OverlayValueCategory.Make, kind, korean, english, string.Empty, double.NaN);

  // A function: never saved as a value, it becomes a function piece with slots of its own.
  private static OverlayValueDefinition Function(
    OverlayValueId id,
    string key,
    OverlayValueKind kind,
    string korean,
    string english
  ) => new(id, key, OverlayValueCategory.Function, kind, korean, english, string.Empty, double.NaN);

  // A color, a gradient or a picture made on the spot, listed with the highlight color.
  private static OverlayValueDefinition Colored(
    OverlayValueId id,
    string key,
    OverlayValueKind kind,
    string korean,
    string english
  ) => new(id, key, OverlayValueCategory.Color, kind, korean, english, string.Empty, double.NaN);

  private static OverlayValueDefinition Color(OverlayValueId id, string key, string korean, string english) =>
    new(id, key, OverlayValueCategory.Color, OverlayValueKind.Color, korean, english, string.Empty, double.NaN);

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
