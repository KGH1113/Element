using System;
using System.Collections.Generic;
using Element.Domain.Judgement;
using Element.Infrastructure.Game.Play;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  // The marks the game leaves on the track, hidden and shown on real Unity
  // objects with a stand-in for the game's class. That the game's own marks
  // reach this code is not exercised.
  internal static class JudgementMarkChecks
  {
    internal static int Run()
    {
      int count = 0;
      void Assert(bool condition, string message)
      {
        if (!condition)
          throw new InvalidOperationException("Judgement marks: " + message);
        count++;
      }
      var hidden = new HashSet<JudgementMark>();
      var made = new List<GameObject>();
      var marks = new JudgementMarks(mark => !hidden.Contains(mark));
      SpriteRenderer Leave(JudgementMark mark)
      {
        SpriteRenderer picture = new GameObject("Mark " + mark).AddComponent<SpriteRenderer>();
        made.Add(picture.gameObject);
        marks.Add(new scrMissIndicator { sprite = picture }, mark);
        return picture;
      }
      try
      {
        SpriteRenderer early = Leave(JudgementMark.TooEarly), death = Leave(JudgementMark.Death);
        Assert(early.enabled && death.enabled, "shown marks are left as the game draws them");

        hidden.Add(JudgementMark.TooEarly);
        marks.Refresh();
        Assert(!early.enabled && death.enabled, "a mark already on the track is hidden with its setting, the other kind stays");
        Assert(early.gameObject.activeInHierarchy, "a hidden mark's object stays on, for the game to blink and remove");
        SpriteRenderer next = Leave(JudgementMark.TooEarly);
        Assert(!next.enabled && next.gameObject.activeInHierarchy, "the next one is never drawn");

        Object.DestroyImmediate(next.gameObject);
        hidden.Clear();
        marks.Refresh();
        Assert(early.enabled && death.enabled, "the marks come back, and one the game removed is forgotten");

        hidden.UnionWith(new[] { JudgementMark.TooEarly, JudgementMark.Death });
        marks.Refresh();
        Assert(!early.enabled && !death.enabled, "both kinds can be hidden");
        // The game may hand over nothing, or a mark it hasn't given a picture: neither is touched, or throws.
        marks.Add(null, JudgementMark.Death);
        marks.Add(new scrMissIndicator(), JudgementMark.Death);
        marks.Dispose();
        Assert(early.enabled && death.enabled, "turning Element off gives the game its marks back");
      }
      finally
      {
        foreach (GameObject mark in made)
          if (mark != null)
            Object.DestroyImmediate(mark);
      }
      return count;
    }
  }
}
