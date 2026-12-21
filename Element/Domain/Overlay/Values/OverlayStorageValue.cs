using System;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Gradient;
using Element.Domain.Overlay.Variables;

namespace Element.Domain.Overlay.Values;

/// <summary>The typed snapshot saved in settings and profile exports. Reuse it during play.</summary>
internal static class OverlayStorageValue
{
  public static void Write(OverlayStoredValue target, OverlayDatum value)
  {
    target.Type = value.Type switch
    {
      OverlayValueType.Image => "image",
      OverlayValueType.Font => "font",
      OverlayValueType.Point => "point",
      _ => OverlayStorageTypes.Name(value.Type),
    };
    target.Text = null;
    target.Number = 0;
    if (value.Type != OverlayValueType.List)
      target.Items = null;
    switch (value.Type)
    {
      case OverlayValueType.Number:
      case OverlayValueType.Time:
        target.Number = value.Number;
        break;
      case OverlayValueType.Bool:
        target.Number = value.Bool ? 1 : 0;
        break;
      case OverlayValueType.Color:
        target.Text = value.Rgba.ToHex();
        target.Number = value.Rgba.A;
        break;
      case OverlayValueType.Point:
        target.Text = value.Point.ToString();
        break;
      case OverlayValueType.List:
        target.Items ??= new();
        for (int i = 0; i < value.Count; i++)
        {
          if (target.Items.Count == i)
            target.Items.Add(new());
          Write(target.Items[i] ??= new(), value.Item(i));
        }
        if (target.Items.Count > value.Count)
          target.Items.RemoveRange(value.Count, target.Items.Count - value.Count);
        break;
      default:
        target.Text = value.Words.ToString();
        break;
    }
  }

  public static bool Read(OverlayStoredValue saved, OverlayDatum into, int depth = 0)
  {
    if (saved == null || depth > 16 || double.IsInfinity(saved.Number) || double.IsNaN(saved.Number))
      return false;
    switch (saved.Type)
    {
      case "number":
      case "time":
        into.SetNumber(saved.Number, saved.Type == "time");
        break;
      case "bool":
        into.SetBool(saved.Number != 0);
        break;
      case "color":
        into.SetColor(OverlayRgba.Parse(saved.Text, (float)saved.Number));
        break;
      case "point":
        if (!Enum.TryParse(saved.Text, out OverlayGrowth point))
          return false;
        into.SetPoint(point);
        break;
      case "list":
        into.SetList();
        if (saved.Items != null)
          foreach (OverlayStoredValue item in saved.Items)
            if (!Read(item, into.AddItem(), depth + 1))
              return false;
        break;
      case "image":
      case "font":
      case "key":
      case "text":
        into.SetWords(
          saved.Type switch
          {
            "image" => OverlayValueType.Image,
            "font" => OverlayValueType.Font,
            "key" => OverlayValueType.Key,
            _ => OverlayValueType.Text,
          },
          saved.Text ?? string.Empty
        );
        break;
      default:
        return false;
    }
    return true;
  }
}
