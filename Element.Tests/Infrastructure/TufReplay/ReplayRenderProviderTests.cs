using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Element.Application.Input;
using Element.Application.KeyViewer;
using Element.Application.Rendering;
using Element.Configuration.KeyViewer;
using Element.Infrastructure.Game.Input;
using Element.Infrastructure.TufReplay;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Infrastructure.TufReplay;

// TUFReplay's ReplayApi finds the provider's methods by name and signature
// (TUFReplay/ModApi/Providers/ReplayProvider.cs), so these look them up the same way.
internal static class ReplayRenderProviderTests
{
  private const BindingFlags Public = BindingFlags.Public | BindingFlags.Instance;

  [Suite("rendered TUFReplay runs deliver recorded keys to the overlay")]
  public static void Run()
  {
    FollowsTheContract();
  }

  [Suite("viewer playback and video frames use the recorded inputs and keep live counts intact")]
  public static void ViewerPlayback()
  {
    var tab = new KeyViewerTab
    {
      Id = "hands",
      Keys =
      {
        new KeyViewerKey { Binding = "21", Id = "ralt" },
      },
    };
    foreach (bool render in new[] { false, true })
    {
      var counts = new KeyViewerCounts();
      counts.Create(tab, new()).Press("21", 1);
      var keys = new OverlayKeyFeed(() => render, () => true, () => 0, null, null);
      var provider = new KeyCountRunStateProvider(counts, keys);
      var video = new ReplayRenderProvider(new FakeOverlay(), keys);
      var pump = new OverlayKeyPump { Source = keys };
      using var input = new KeyViewerInput(pump);
      var state = provider.CaptureRunState().Result;
      provider.OnReplayBegin(render);
      video.OnReplayBegin(render);
      provider.OnReplayState(state, 0);
      var play = counts.Create(tab, new());
      input.Add(play);
      keys.OnHook(SkyHook.KeyLabel.RAlt, 0, true, 0);
      provider.OnReplayClock(1000000);
      video.OnReplayClock(1000000);
      provider.OnReplayKey(KeyCode.RightAlt, null, true, 750000);
      video.OnReplayKey(KeyCode.RightAlt, null, true, 750000);
      provider.OnReplayKey(KeyCode.RightAlt, null, false, 900000);
      video.OnReplayKey(KeyCode.RightAlt, null, false, 900000);
      pump.Tick(1, 4);
      play.Advance(4);
      Equal(2, play.Count(0));
      Equal(3.975, play.CountedAt(0), 1e-8);
      Equal(false, play.IsDown(0));
      Equal(1, play.NoteCount);
      video.OnReplayEnd();
      provider.OnReplayEnd();
      Equal(1, counts.Create(tab, new()).Count(0));
    }
  }

  private static void FollowsTheContract()
  {
    Type type = typeof(ReplayRenderProvider);
    Has(type, "OnReplayBegin", typeof(void), typeof(bool));
    Has(type, "OnReplayEnd", typeof(void));
    Has(type, "OnReplayClock", typeof(void), typeof(long));
    Has(type, "OnReplayKey", typeof(void), typeof(KeyCode), typeof(int?), typeof(bool), typeof(long));
    Has(type, "GetReplayCanvases", typeof(IEnumerable<Canvas>));
    Check(type.GetMethod("CaptureRunState", Public) == null, "the render provider saves no state with runs");
    Check(type.GetMethod("OnReplayState", Public) == null, "the render provider takes no saved value back");
    Check(type.GetMethod("OnReplayEvent", Public) == null, "the render provider takes no events");
    Check(ReplayRenderProvider.Id == "Element.Render", "the render provider keeps its id");
  }

  private static void Has(Type type, string name, Type returns, params Type[] parameters)
  {
    MethodInfo method = type.GetMethod(name, Public, null, parameters, null);
    Check(method != null && method.ReturnType == returns, type.Name + " has " + name + " as TUFReplay binds it");
  }

  private sealed class FakeOverlay : IRenderOverlay
  {
    public IEnumerable<Canvas> Canvases() => Array.Empty<Canvas>();
  }
}
