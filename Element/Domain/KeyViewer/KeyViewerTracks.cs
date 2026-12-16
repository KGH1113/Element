using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using UnityEngine;

namespace Element.Domain.KeyViewer;

/// <summary>The tracks of a tab, in the same top-left space as its keys and stats.</summary>
internal sealed class KeyViewerTracks
{
  private readonly KeyViewerTrack[] _tracks;

  private int[] _groups;
  private List<(float Angle, int Index)> _angles;

  private KeyViewerTracks(int count) => _tracks = new KeyViewerTrack[2 * count];

  public KeyViewerBounds Bounds { get; private set; }

  public KeyViewerTrack Track(int key, bool ghost = false) => _tracks[2 * key + (ghost ? 1 : 0)];

  public static KeyViewerTracks Build(
    KeyViewerTab tab,
    KeyViewerNoteSettings notes,
    float padding,
    KeyViewerTracks reuse = null
  )
  {
    notes = tab.NotesOr(notes);
    KeyViewerBounds bounds = KeyViewerBounds.Of(tab, notes, padding);
    // The editor rebuilds these on every drag step. All slots are overwritten.
    var result = reuse?._tracks.Length == 2 * tab.Keys.Count ? reuse : new KeyViewerTracks(tab.Keys.Count);
    result.Bounds = bounds;
    float height = Math.Max(0, notes.TrackHeight);
    float top = Math.Max(0, padding) + height;
    int[] groups = null;
    for (int i = 0; i < tab.Keys.Count; i++)
    {
      KeyViewerKey key = tab.Keys[i];
      Vector2 position = bounds.Place(key.X, key.Y);
      double angle = key.Rotation * Math.PI / 180;
      Vector2 along = new((float)Math.Sin(angle), -(float)Math.Cos(angle));
      Vector2 across = new(-along.y, along.x);
      Vector2 middle = position + new Vector2(key.Width, key.Height) * .5f + along * (key.Height * .5f);
      float shift = key.Rotation == 0 ? position.y - top : FlowShift(tab, groups ??= result.FlowGroups(tab), i, along);
      for (int pair = 0; pair < 2; pair++)
      {
        KeyViewerNoteStyle style = pair == 0 ? key.Note : key.Ghost?.Note ?? key.Note;
        float width = style.Width > 0 ? Math.Max(1, style.Width) : key.Width;
        float alignment = style.Alignment switch
        {
          KeyViewerNoteAlignment.Left => (width - key.Width) * .5f,
          KeyViewerNoteAlignment.Right => (key.Width - width) * .5f,
          _ => 0,
        };
        Vector2 start =
          middle + across * (alignment + style.OffsetX) + along * ((style.AutoYCorrection ? shift : 0) - style.OffsetY);
        result._tracks[2 * i + pair] = notes.Reverse
          ? new KeyViewerTrack(start + along * height, -along, height, width)
          : new KeyViewerTrack(start, along, height, width);
      }
    }
    return result;
  }

  // Slight differences in hand-rotated keys still share a line. Start after the
  // largest gap so neighboring angles on opposite sides of 180 stay together.
  private int[] FlowGroups(KeyViewerTab tab)
  {
    var groups = _groups ??= new int[tab.Keys.Count];
    var sorted = _angles ??= new List<(float Angle, int Index)>(tab.Keys.Count);
    Array.Clear(groups, 0, groups.Length);
    sorted.Clear();
    for (int i = 0; i < tab.Keys.Count; i++)
      if (!tab.Keys[i].Hidden)
        sorted.Add((tab.Keys[i].Rotation, i));
    if (sorted.Count == 0)
      return groups;
    sorted.Sort();
    int first = 0;
    float gap = sorted[0].Angle + 360 - sorted[sorted.Count - 1].Angle;
    for (int i = 1; i < sorted.Count; i++)
    {
      float difference = sorted[i].Angle - sorted[i - 1].Angle;
      if (difference > gap)
      {
        first = i;
        gap = difference;
      }
    }
    int group = 0;
    float anchor = float.NegativeInfinity;
    for (int i = first; i < first + sorted.Count; i++)
    {
      var item = sorted[i % sorted.Count];
      float angle = item.Angle + (i >= sorted.Count ? 360 : 0);
      if (angle - anchor > .5f)
      {
        group++;
        anchor = angle;
      }
      groups[item.Index] = group;
    }
    return groups;
  }

  private static float FlowShift(KeyViewerTab tab, int[] groups, int index, Vector2 along)
  {
    float origin = Project(tab.Keys[index], along);
    float shift = 0;
    for (int i = 0; i < groups.Length; i++)
      if (i != index && groups[i] == groups[index] && !tab.Keys[i].Hidden)
        shift = Math.Max(shift, Project(tab.Keys[i], along) - origin);
    return shift;
  }

  private static float Project(KeyViewerKey key, Vector2 along)
  {
    double angle = key.Rotation * Math.PI / 180;
    Vector2 direction = new((float)Math.Sin(angle), -(float)Math.Cos(angle));
    Vector2 middle = new(key.X + key.Width / 2, key.Y + key.Height / 2);
    Vector2 edge = middle + direction * (key.Height / 2);
    return edge.x * along.x + edge.y * along.y;
  }
}
