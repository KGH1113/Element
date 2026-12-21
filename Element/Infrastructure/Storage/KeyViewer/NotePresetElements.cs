using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Application.KeyViewer;
using Element.Configuration.KeyViewer;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Element.Infrastructure.Storage.KeyViewer;

/// <summary>Pair slots by their original index first, then order all the resulting boxes together.</summary>
internal sealed class NotePresetElements
{
  private readonly KeyViewerTab _tab;
  private readonly NotePresetStyle _style;
  private readonly KeyViewerPreset _preset;
  private readonly List<(int depth, KeyViewerKey key, KeyViewerStat stat)> _layers = new();

  public NotePresetElements(KeyViewerTab tab, NotePresetStyle style, KeyViewerPreset preset)
  {
    _tab = tab;
    _style = style;
    _preset = preset;
  }

  public void Keys(JArray bindings, JArray boxes)
  {
    int slots = bindings?.Count ?? 0,
      positions = boxes?.Count ?? 0;
    if (slots != positions)
      _preset.Warnings |= KeyViewerPresetWarning.Adjusted;
    for (int i = 0; i < Math.Max(slots, positions); i++)
    {
      JObject p = i < positions ? Position(boxes[i]) : new JObject();
      string binding = i < slots ? NotePresetBindings.Read(bindings[i], _preset) : "";
      var key = new KeyViewerKey
      {
        Id = "k" + i,
        Binding = binding,
        DisplayText = p["displayText"].Text(),
        LayerName = p["layerName"].Text(),
        X = p["dx"].Number(i % 12 * 66, -100000, 100000),
        Y = p["dy"].Number(i / 12 * 66, -100000, 100000),
        Width = p["width"].Number(60, 1, 2000),
        Height = p["height"].Number(60, 1, 2000),
        Rotation = p["rotation"].Number(0, -180, 180),
        Hidden = p["hidden"].Flag(),
        LimiterExcluded =
          p["keyLimiterExcluded"].Flag()
          || p["className"].Text(2048).Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Contains("ghost"),
        Style = _style.Look(p),
        Note = _style.Note(p),
        Counter = _style.Counter(p),
      };
      if (p["ghost"].ObjectOrNull() is JObject ghost)
      {
        JObject look = ghost["settings"].ObjectOrNull() ?? p;
        key.Ghost = new KeyViewerGhost
        {
          Enabled = ghost["enabled"].Flag(),
          Binding = NotePresetBindings.Read(ghost["key"], _preset),
          DisplayText = look["displayText"].Text(),
          Style = _style.Look(look),
          Note = _style.Note(look),
          Counter = _style.Counter(look),
        };
      }
      _layers.Add((Depth(p), key, null));
    }
    FoldGhosts();
  }

  // Old ElementNote layouts put a limiter-excluded key directly over its owner.
  private void FoldGhosts()
  {
    for (int i = 0; i < _layers.Count; i++)
    {
      var top = _layers[i].key;
      if (!top.LimiterExcluded || top.Hidden || top.Binding.Length == 0 || HasGhost(top))
        continue;
      for (int j = 0; j < _layers.Count; j++)
      {
        var key = _layers[j].key;
        if (
          key.LimiterExcluded
          || key.Hidden
          || HasGhost(key)
          || key.Binding == top.Binding
          || Math.Abs(key.X - top.X) >= .5f
          || Math.Abs(key.Y - top.Y) >= .5f
          || Math.Abs(key.Width - top.Width) >= .5f
          || Math.Abs(key.Height - top.Height) >= .5f
          || Math.Abs(key.Rotation - top.Rotation) >= .5f
        )
          continue;
        key.Ghost = new KeyViewerGhost
        {
          Enabled = true,
          Binding = top.Binding,
          DisplayText = top.DisplayText,
          Style = top.Style,
          Counter = top.Counter,
          Note = top.Note,
        };
        _layers.RemoveAt(i--);
        break;
      }
    }
    static bool HasGhost(KeyViewerKey key) => key.Ghost.Enabled || key.Ghost.Binding.Length > 0;
  }

  public void Boxes(JArray boxes, KeyViewerVisualKind kind)
  {
    if (boxes == null)
      return;
    foreach (var token in boxes)
    {
      JObject p = Position(token);
      bool image = kind == KeyViewerVisualKind.Image;
      var box = new KeyViewerStat
      {
        Id = "s" + _layers.Count,
        Label = p["displayText"].Text(),
        LayerName = p["layerName"].Text(),
        X = p["dx"].Number(0, -100000, 100000),
        Y = p["dy"].Number(0, -100000, 100000),
        Width = p["width"]
          .Number(
            image ? 200
              : kind == KeyViewerVisualKind.Graph ? 120
              : 60,
            1,
            2000
          ),
        Height = p["height"].Number(image ? 200 : 60, 1, 2000),
        Rotation = p["rotation"].Number(0, -180, 180),
        Hidden = p["hidden"].Flag(),
        Style = _style.Look(p),
        Counter =
          kind == KeyViewerVisualKind.Statistic ? _style.Counter(p) : new KeyViewerCounterStyle { Enabled = false },
      };
      box.Visual.Kind = kind;
      if (kind is KeyViewerVisualKind.Statistic or KeyViewerVisualKind.Graph)
        box.Kind = p["statType"].Text() switch
        {
          "kpsAvg" or "kpsAverage" => KeyViewerStatKind.KpsAverage,
          "kpsMax" => KeyViewerStatKind.KpsMax,
          "total" => KeyViewerStatKind.Total,
          "kps" or "" => KeyViewerStatKind.Kps,
          _ => throw new InvalidDataException(),
        };
      switch (kind)
      {
        case KeyViewerVisualKind.Graph:
          box.Graph.Bars = p["graphType"].Text() == "bar";
          box.Graph.Color = _style.ColorOf(p["graphColor"], KeyViewerGraph.DefaultColor);
          box.Graph.Speed = p["graphSpeed"]
            .Number(KeyViewerGraph.DefaultSpeed, KeyViewerGraph.MinSpeed, KeyViewerGraph.MaxSpeed);
          box.Graph.ShowAverage = p["showAvgLine"].Flag(true);
          box.Graph.Animated = p["graphAnimationEnabled"].Flag(true);
          break;
        case KeyViewerVisualKind.Knob:
          box.Visual.AxisId = p["axisId"].Text();
          box.Visual.Sensitivity = p["sensitivity"].Number(1, .01f, 100);
          box.Visual.Reverse = p["reverse"].Flag();
          if (box.Visual.AxisId != KeyViewerVisual.Wheel)
            _preset.Warnings |= KeyViewerPresetWarning.Axis;
          break;
        case KeyViewerVisualKind.Image:
          Picture(p, box);
          break;
      }
      _layers.Add((Depth(p), null, box));
    }
  }

  private void Picture(JObject p, KeyViewerStat box)
  {
    box.Style.BorderWidth = box.Style.Radius = 0;
    box.Style.IdleBackground = box.Style.IdleBorder = Color.clear;
    if (p["baseImage"].Present())
      box.Style.IdleImage = _style.Picture(p["baseImage"]);
    if (p["imageRect"].ObjectOrNull() is JObject rect)
    {
      box.X += rect["x"].Number(0, -2000, 2000);
      box.Y += rect["y"].Number(0, -2000, 2000);
      box.Width = rect["width"].Number(box.Width, 1, 2000);
      box.Height = rect["height"].Number(box.Height, 1, 2000);
    }
    if (p["poses"] is JArray poses && poses.Count > 0)
      _preset.Warnings |= KeyViewerPresetWarning.Effects;
  }

  // OrderBy is stable for equal depths. Each ghost remains attached to the key it follows.
  public void Arrange()
  {
    foreach (var layer in _layers.OrderBy(item => item.depth))
    {
      if (layer.key != null)
        _tab.Keys.Add(layer.key);
      else
      {
        layer.stat.KeysBelow = _tab.Keys.Count;
        _tab.Stats.Add(layer.stat);
      }
    }
    foreach (var stat in _tab.Stats)
      if (stat.KeysBelow == _tab.Keys.Count)
        stat.KeysBelow = -1;
  }

  private static int Depth(JObject p) => p["zIndex"].Whole(0, -1000000, 1000000);

  private static JObject Position(JToken token)
  {
    if (
      token is not JObject p
      || !(p["dx"].Present() || p["dy"].Present() || p["width"].Present() || p["height"].Present())
    )
      throw new InvalidDataException();
    return p;
  }
}
