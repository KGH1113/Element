using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Defaults;

// Settings saved before 1.1 list fixed presets. Turn each into the equivalent
// text element in place, keeping whether it is shown and where it sits.
// Texts saved by 1.1.0 use values that were later split up or lost their unit;
// MigrateFormulas rewrites them so they still read the same. Colors that
// followed a value become colors with cases in ConvertValueColors.
internal static class OverlayElementMigration
{
  // Values that used to end in "%".
  private static readonly HashSet<string> PercentValues = new()
  {
    "progress-start",
    "progress-current",
    "accuracy",
    "timing-scale",
  };

  /// <summary>Rewrites 1.1.0 texts: split values become their parts, and lost units come back as text.</summary>
  public static void MigrateFormulas(List<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return;
    foreach (OverlayLayoutSettings layout in layouts)
    {
      List<OverlayTextRun> runs = layout?.Text?.Runs;
      if (runs == null)
        continue;
      List<OverlayTextRun> rewritten = new(runs.Count);
      foreach (OverlayTextRun run in runs)
      {
        if (run == null)
          continue;
        OverlayColorSettings color = run.Color ?? OverlayColorSettings.Custom("#FFFFFF");
        switch (run.IsValue ? run.Value : null)
        {
          case "progress":
            rewritten.AddRange(OverlayDefaultRuns.Progress(color, run.Size));
            break;
          case "time":
            rewritten.AddRange(OverlayDefaultRuns.Time(color, run.Size));
            break;
          case "judgements":
            rewritten.AddRange(OverlayDefaultRuns.Judgements(color, run.Size));
            break;
          case string key when PercentValues.Contains(key):
            rewritten.Add(run);
            rewritten.Add(OverlayDefaultRuns.Literal("%", color, run.Size));
            break;
          default:
            rewritten.Add(run);
            break;
        }
      }
      layout.Text.Runs = rewritten;
    }
  }

  /// <summary>
  /// Before animation could be turned on per value, every combo grew on each
  /// hit, even inside a calculation. Those values keep doing so; nothing else
  /// starts moving. An element with storages was added by this same update
  /// in today's form, already growing by its storage.
  /// </summary>
  public static void AnimateCombos(List<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return;
    foreach (OverlayLayoutSettings layout in layouts)
    {
      List<OverlayTextRun> runs = layout?.Text?.Runs;
      if (runs == null || layout.Storages is { Count: > 0 })
        continue;
      foreach (OverlayTextRun run in runs)
        if (run != null && run.IsValue && OverlayVariable.Parse(run.Value).Mask.Contains(OverlayValueId.Combo))
          run.Animate = true;
    }
  }

  /// <summary>
  /// "바뀔 때 애니메이션" is gone: a value that grew when it changed keeps
  /// growing as a storage and a size. The element gets a storage with no
  /// name that takes the clock each time the value changes; the value's size
  /// grows by a third from that moment and settles back over half a second,
  /// the curve it grew by before, exactly its old size again once settled.
  /// A grow that held only under a condition grows only while it holds.
  /// </summary>
  public static void ConvertAnimations(List<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return;
    foreach (OverlayLayoutSettings layout in layouts)
      ConvertAnimation(layout);
  }

  // Keep the full old key so every reference (including cross-element reads)
  // continues to work. Defaults added after migration use this same path.
  public static void CollectStorages(List<OverlayLayoutSettings> layouts, List<OverlayStorageSettings> global)
  {
    global.RemoveAll(item => item == null || string.IsNullOrEmpty(item.Key));
    foreach (OverlayLayoutSettings layout in layouts)
    {
      if (layout?.Storages == null || layout.Storages.Count == 0 || string.IsNullOrEmpty(layout.Id))
        continue;
      foreach (OverlayStorageSettings storage in layout.Storages)
      {
        if (storage == null || string.IsNullOrEmpty(storage.Key))
          continue;
        string key = OverlayValueCatalog.StorageKey(layout.Id, storage.Key);
        if (global.Exists(item => item.Key == key))
          continue;
        storage.Key = key;
        global.Add(storage);
      }
      layout.Storages.Clear();
    }
    foreach (OverlayStorageSettings storage in global)
    {
      storage.Rules ??= new();
      storage.Rules.RemoveAll(rule => rule == null);
    }
  }

  // How ConvertAnimation ended the name it saved before version 16. It is saved data, not a text to translate.
  private const string SavedChangeSuffix = " 바뀐 때";

  /// <summary>
  /// Before version 16 the storage <see cref="ConvertAnimation"/> makes was
  /// saved with a Korean name, and a condition that watched one value was
  /// written so that it read back as watching nothing. The condition is
  /// written again; a storage still as it was made goes back to having no
  /// name, and a renamed or edited one keeps its name.
  /// </summary>
  public static void UpgradeAnimationStorages(List<OverlayStorageSettings> storages)
  {
    if (storages == null)
      return;
    foreach (OverlayStorageSettings storage in storages)
    {
      if (storage == null || !AnimationKey.IsMatch(storage.Key ?? string.Empty))
        continue;
      if (storage.Rules is { Count: 1 } && storage.Rules[0] != null)
        storage.Rules[0].When = Watching(storage.Rules[0].When);
      if (
        storage.Name != null
        && storage.Name.EndsWith(SavedChangeSuffix, StringComparison.Ordinal)
        && OverlayChangeTime.Watched(storage) != null
      )
        storage.Name = string.Empty;
    }
  }

  // "grow3" or "grow3-2", alone or after the element it was made in.
  private static readonly Regex AnimationKey = new(@"(^|\|)grow[0-9]+(-[0-9]+)?$", RegexOptions.CultureInvariant);

  // "changed(combo)" as versions 12 to 15 wrote it, with the value where it can be read; anything else as it is.
  private static string Watching(string when)
  {
    const string open = "changed(";
    if (
      when == null
      || !when.StartsWith(open, StringComparison.Ordinal)
      || !when.EndsWith(")", StringComparison.Ordinal)
    )
      return when;
    string watched = when.Substring(open.Length, when.Length - open.Length - 1);
    return OverlayValueCatalog.TryResolve(watched, out _) ? open + "{" + watched + "}" + ")" : when;
  }

  // A formula as it is written inside another: a value alone is saved by its bare name, which only reads on its own.
  private static string Nested(string formula) =>
    OverlayValueCatalog.TryResolve(formula.Trim(), out _) ? "{" + formula.Trim() + "}" : formula;

  /// <summary><see cref="ConvertAnimations"/> for one element.</summary>
  public static void ConvertAnimation(OverlayLayoutSettings layout)
  {
    List<OverlayTextRun> runs = layout?.Text?.Runs;
    if (runs == null || string.IsNullOrEmpty(layout.Id))
      return;
    layout.Storages ??= new List<OverlayStorageSettings>();
    for (int i = 0; i < runs.Count; i++)
    {
      OverlayTextRun run = runs[i];
      if (run == null)
        continue;
      bool grows = run.Animate || !string.IsNullOrEmpty(run.AnimateFormula);
      string condition = run.AnimateFormula ?? string.Empty;
      run.Animate = false;
      run.AnimateFormula = string.Empty;
      if (!grows || !run.IsValue)
        continue;
      OverlayVariable value = OverlayVariable.Parse(run.Value);
      if (value.IsEmpty)
        continue;
      string key = FreeKey(layout.Storages, "grow" + i);
      layout.Storages.Add(
        new OverlayStorageSettings
        {
          Key = key,
          Type = OverlayStorageTypes.Name(OverlayValueType.Time),
          Initial = "time(\"0:00\")",
          Rules =
          {
            new OverlayStorageRule { When = "changed(" + Nested(value.Serialize()) + ")", Value = "{clock}" },
          },
        }
      );
      string since = "({clock}-{" + OverlayValueCatalog.StorageKey(layout.Id, key) + "})";
      string size = string.IsNullOrEmpty(run.SizeFormula)
        ? Number((run.Size > 0 ? run.Size : OverlayElementDefaults.TextSize) * ScaleOf(layout))
        : "(" + Nested(run.SizeFormula) + ")";
      // 1 + 30/78 × 2^(−10 × the half second gone by), brought to exactly 1 as the half second ends.
      // A stored clock from yesterday may be ahead of today's. Skip the pulse until the next change.
      string pulse = "0.3846*2^(-20*" + since + ")*(1-2*" + since + ")";
      string grown = size + "*(1+if(all(" + since + ">=0);if(all(" + since + "<0.5);" + pulse + ";0);0))";
      run.SizeFormula = string.IsNullOrEmpty(condition)
        ? grown
        : "if(" + Nested(condition) + ";" + grown + ";" + size + ")";
    }
  }

  // How large the element draws: its own scale once moved, a built-in's at its first place. A combo converted
  // from before 1.1 is fitted on its first layout to its old scale times the built-in's.
  private static float ScaleOf(OverlayLayoutSettings layout)
  {
    float builtIn = OverlayElementDefaults.TryGet(layout.DefaultPlacement, out OverlayDefaultElement built)
      ? built.BaseScale
      : 1;
    if (!layout.Customized)
      return builtIn;
    if (!string.IsNullOrEmpty(layout.PendingGroup))
      return (layout.Scale > 0 ? layout.Scale : 1) * builtIn;
    float scale = layout.Scale > 0 ? layout.Scale : 1;
    return Layout.OverlayLayoutPosition.IsAnchored(layout) ? scale : Math.Max(.2f, Math.Min(5f, scale));
  }

  private static string Number(float value) =>
    Math.Round(value, 2).ToString(System.Globalization.CultureInfo.InvariantCulture);

  private static string FreeKey(List<OverlayStorageSettings> storages, string wanted)
  {
    string key = wanted;
    for (int n = 2; storages.Exists(storage => storage.Key == key); n++)
      key = wanted + "-" + n;
    return key;
  }

  /// <summary>
  /// A text color that followed a value becomes a color variable of nested
  /// conditions, the highest stop outermost: "the value ≥ this stop's number"
  /// gives that stop's color, and its default is the stops below it, down to
  /// the lowest stop's color. A color that blended between its stops now
  /// changes at each stop, and every stop takes the lowest stop's opacity.
  /// </summary>
  public static void ConvertValueColors(List<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return;
    foreach (OverlayLayoutSettings layout in layouts)
    {
      if (layout?.Text?.Runs == null)
        continue;
      foreach (OverlayTextRun run in layout.Text.Runs)
        if (run?.Color?.ValueColor != null)
          ConvertValueColor(run.Color);
    }
  }

  private static void ConvertValueColor(OverlayColorSettings color)
  {
    OverlayValueColor follows = color.ValueColor;
    color.ValueColor = null;
    OverlayVariable value = OverlayVariable.Parse(follows.Value);
    List<OverlayValueColorStop> stops = new();
    if (follows.Stops != null && !value.IsEmpty)
      foreach (OverlayValueColorStop stop in follows.Stops)
      {
        if (stop == null || float.IsNaN(stop.At) || float.IsInfinity(stop.At))
          continue;
        // Lowest first; of two at one number, the one made later counted.
        int at = stops.Count;
        while (at > 0 && stops[at - 1].At > stop.At)
          at--;
        if (at > 0 && stops[at - 1].At == stop.At)
          stops[at - 1] = stop;
        else
          stops.Insert(at, stop);
      }
    if (stops.Count < 2)
      return;
    OverlayValueColorStop lowest = stops[0];
    color.Gradient = null;
    color.Highlight = lowest.Highlight;
    if (!lowest.Highlight)
      color.Hex = lowest.Hex;
    color.Alpha = lowest.Alpha;
    color.AlphaFormula = string.Empty;
    // From the lowest stop up, each stop is a condition whose default is the stops below it.
    OverlayVariable below = new(Piece(lowest));
    for (int i = 1; i < stops.Count; i++)
    {
      OverlayPiece condition = Functions.OverlayFunctions.Condition(
        value.Clone(),
        new OverlayVariable(OverlayPiece.ComparePiece('≥')),
        OverlayVariable.FromNumber(Math.Round((double)stops[i].At, 2)),
        new OverlayVariable(Piece(stops[i])),
        below
      );
      below = new OverlayVariable(condition);
    }
    color.Formula = below.Serialize();
  }

  private static OverlayPiece Piece(OverlayValueColorStop stop) =>
    stop.Highlight ? OverlayPiece.ValuePiece(OverlayValueId.HighlightColor) : OverlayPiece.ColorPiece(stop.Hex);

  public static void Migrate(List<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return;
    for (int i = 0; i < layouts.Count; i++)
    {
      OverlayLayoutSettings layout = layouts[i];
      if (layout == null)
        continue;
      string template = string.IsNullOrEmpty(layout.TemplateId) ? layout.Id : layout.TemplateId;
      if (
        template == OverlayElementDefaults.ComboTitleId
        || !OverlayElementDefaults.TryGet(template, out OverlayDefaultElement element)
        || element.IsShape
      )
        continue;
      bool copy = layout.Id != template;
      layout.TemplateId = OverlayElementKinds.Text;
      layout.Text = new OverlayTextSettings { Runs = element.CreateRuns() };
      // Copies were placed when added, so they never used a built-in position.
      layout.DefaultPlacement = copy ? string.Empty : template;
      layout.PendingGroup = string.Empty;
      if (template == OverlayElementDefaults.ComboId)
      {
        layouts.Insert(++i, ComboTitleFor(layout, copy));
        if (layout.Customized)
          layout.PendingGroup = layout.Id;
        // Both halves are measured in their built-in arrangement first.
        layout.DefaultPlacement = template;
        continue;
      }
      if (layout.Customized)
        layout.Scale *= element.BaseScale;
    }
    OverlayElementDefaults.AddMissing(layouts);
  }

  /// <summary>
  /// The first progress bar, one bordered shape of JRP's prefab size, becomes
  /// JRP's three pieces as they show. Each piece still as it came is
  /// replaced; a changed one is left as it is. The new track follows whether
  /// the bar is shown.
  /// </summary>
  public static void UpgradeProgressBar(List<OverlayLayoutSettings> layouts)
  {
    if (layouts == null)
      return;
    int edgeIndex = OverlayElementDefaults.IndexOf(layouts, OverlayElementDefaults.ProgressBarId);
    if (edgeIndex < 0)
      return;
    OverlayLayoutSettings edge = layouts[edgeIndex];
    OverlayShapeSettings old = edge.Shape;
    if (
      old != null
      && old.StrokeWidth == 2
      && old.Width == 642
      && old.Height == 18
      && string.IsNullOrEmpty(old.WidthFormula)
    )
      edge.Shape = OverlayElementDefaults.ProgressEdge();
    int fillIndex = OverlayElementDefaults.IndexOf(layouts, OverlayElementDefaults.ProgressFillId);
    OverlayShapeSettings fill = fillIndex >= 0 ? layouts[fillIndex].Shape : null;
    if (fill != null && fill.Height == 14 && fill.WidthFormula == "{progress-current}*6.38")
    {
      OverlayColorSettings color = fill.Fill;
      layouts[fillIndex].Shape = OverlayElementDefaults.ProgressFill();
      // A color picked by hand stays; the first purple becomes the highlight.
      if (color != null && !color.Highlight && !string.Equals(color.Hex, "#EBCDF9", StringComparison.OrdinalIgnoreCase))
        layouts[fillIndex].Shape.Fill = color;
    }
    if (OverlayElementDefaults.IndexOf(layouts, OverlayElementDefaults.ProgressTrackId) >= 0)
      return;
    OverlayElementDefaults.TryGet(OverlayElementDefaults.ProgressTrackId, out OverlayDefaultElement track);
    OverlayLayoutSettings created = OverlayElementDefaults.Create(track);
    created.Enabled = edge.Enabled;
    layouts.Insert(edgeIndex + 1, created);
  }

  private static OverlayLayoutSettings ComboTitleFor(OverlayLayoutSettings combo, bool copy)
  {
    OverlayElementDefaults.TryGet(OverlayElementDefaults.ComboTitleId, out OverlayDefaultElement title);
    OverlayLayoutSettings settings = OverlayElementDefaults.Create(title);
    settings.Id = copy ? combo.Id + "/title" : OverlayElementDefaults.ComboTitleId;
    settings.Enabled = combo.Enabled;
    if (combo.Customized)
    {
      settings.CopyPlacementFrom(combo);
      settings.PendingGroup = combo.Id;
    }
    return settings;
  }
}
