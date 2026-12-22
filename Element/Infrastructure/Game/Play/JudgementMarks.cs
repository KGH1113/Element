using System;
using System.Collections.Generic;
using Element.Domain.Judgement;
using UnityEngine;

namespace Element.Infrastructure.Game.Play;

/// <summary>
/// The marks the game left on the track, each seen or not as the settings say. A
/// hidden mark only stops being drawn. Its object stays on: the game blinks it with
/// a coroutine and finds it by its tag to remove it, and neither reaches an object
/// that is off, so the mark would stay behind and show up later.
/// </summary>
internal sealed class JudgementMarks : IDisposable
{
  private readonly Func<JudgementMark, bool> _shows;
  private readonly List<TrackMark> _onTrack = new();

  /// <param name="shows">Whether marks of a kind are seen now.</param>
  public JudgementMarks(Func<JudgementMark, bool> shows) => _shows = shows;

  /// <summary>The game left <paramref name="indicator"/> on the track just now.</summary>
  public void Add(scrMissIndicator indicator, JudgementMark kind)
  {
    SpriteRenderer picture = indicator != null ? indicator.sprite : null;
    if (picture == null)
      return;
    ForgetRemoved();
    _onTrack.Add(new TrackMark(picture, kind));
    picture.enabled = _shows(kind);
  }

  /// <summary>The settings or record mode changed: the marks already on the track follow.</summary>
  public void Refresh()
  {
    ForgetRemoved();
    foreach (TrackMark mark in _onTrack)
      mark.Picture.enabled = _shows(mark.Kind);
  }

  /// <summary>Gives the game its marks back as it draws them.</summary>
  public void Dispose()
  {
    ForgetRemoved();
    foreach (TrackMark mark in _onTrack)
      mark.Picture.enabled = true;
    _onTrack.Clear();
  }

  // The game removes them itself: once the tile is hit, after a blink, or with the scene.
  private void ForgetRemoved()
  {
    for (int i = _onTrack.Count - 1; i >= 0; i--)
      if (_onTrack[i].Picture == null)
        _onTrack.RemoveAt(i);
  }

  private readonly struct TrackMark
  {
    public readonly SpriteRenderer Picture;
    public readonly JudgementMark Kind;

    public TrackMark(SpriteRenderer picture, JudgementMark kind)
    {
      Picture = picture;
      Kind = kind;
    }
  }
}
