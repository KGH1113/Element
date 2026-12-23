using System;
using System.Collections.Generic;
using System.Linq;
using Element.Application.Mods;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Covers;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Mods;
using ElementKit;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  // Mods load after Element. An element whose mod just loaded is made while
  // the overlay is still hidden, so a screen layer (a web page, a video) is
  // ready when the first play starts, and stands in its place from that
  // play's first frame.
  internal static class ModElementPreloadChecks
  {
    private const string ModId = "Preview";

    public static int Run(TMP_FontAsset font)
    {
      int checks = 0;
      Action<bool, string> check = (condition, message) =>
      {
        if (!condition)
          throw new InvalidOperationException("Mod element before the first play: " + message);
        checks++;
      };
      PreviewModAssemblies mods = new PreviewModAssemblies();
      List<string> warnings = new List<string>();
      OverlayCanvasHost host = new OverlayCanvasHost { ModElements = new ModElements(mods, warnings.Add) };
      try
      {
        host.SetFonts(new OverlayFonts(font, font.material, null, null));
        host.ConfigureLayouts(new List<OverlayLayoutSettings>
        {
          new OverlayLayoutSettings
          {
            Id = OverlayElementIds.New(OverlayElementIds.ModPrefix),
            TemplateId = ModId + "/card",
            Customized = true,
            Scale = 1.25f,
            LayoutVersion = 1,
            Anchor = Anchor9.BottomRight,
            OffsetX = 40,
            OffsetY = 60,
            Mod = new OverlayModSettings { KoreanName = "미리보기 카드", EnglishName = "Preview card" },
          },
        });
        KeyViewerCovers covers = new KeyViewerCovers(host);
        Action frame = () =>
        {
          host.TickHidden();
          covers.Tick();
        };
        ModOverlayElement element = host.LayoutTargets.OfType<ModOverlayElement>().Single();
        frame();
        check(!host.Root.activeSelf && element.Class == null && host.Surfaces.Elements.Count == 0,
          "an element waits while its mod hasn't loaded");

        bool on = true;
        mods.Add(new ModAssembly(ModId, typeof(PreviewCard).Assembly, () => on));
        frame();
        PreviewCard card = element.ToolbarOwner as PreviewCard;
        check(card != null && !host.Root.activeSelf, "it is made once its mod loads, with the overlay still hidden: "
          + string.Join(" | ", warnings));
        check(card.ScreenChanges == 1 && !card.LastPlace.Shown && card.LastPlace.Rect.width > 0 && card.LastPlace.Rect.height > 0,
          "its layer hears where it goes and that it is hidden, so it can load: " + card.ScreenChanges + " " + card.LastPlace.Rect);
        frame();
        check(card.ScreenChanges == 1 && ReferenceEquals(element.ToolbarOwner, card), "nothing more happens until something changes");

        host.SetVisible(true);
        covers.Tick();
        ScreenPlace first = card.LastPlace;
        check(first.Shown, "the first frame of the first play shows the layer");
        Canvas.ForceUpdateCanvases();
        host.ApplyLayouts();
        covers.Tick();
        ScreenPlace settled = card.LastPlace;
        check(Same(first.Rect, settled.Rect), "at once where it stays: " + first.Rect + " / " + settled.Rect);
        check(Same(settled.Rect, element.Bounds), "which is the element's place: " + element.Bounds);

        host.SetVisible(false);
        check(!card.LastPlace.Shown && ReferenceEquals(element.ToolbarOwner, card), "after the play the same layer only hides");
        on = false;
        frame();
        check(element.Class == null && host.Surfaces.Elements.Count == 0, "a mod turned off outside a play takes its layer away");
        on = true;
        frame();
        check(element.ToolbarOwner is PreviewCard again && !ReferenceEquals(again, card) && !again.LastPlace.Shown,
          "and turned on again it is ready before the next play");
        check(warnings.Count == 0, "without a problem: " + string.Join(" | ", warnings));
      }
      finally
      {
        if (host.Root != null)
          Object.DestroyImmediate(host.Root);
      }
      return checks;
    }

    private static bool Same(Rect a, Rect b) =>
      Mathf.Abs(a.x - b.x) < .5f && Mathf.Abs(a.y - b.y) < .5f && Mathf.Abs(a.width - b.width) < .5f && Mathf.Abs(a.height - b.height) < .5f;
  }
}
