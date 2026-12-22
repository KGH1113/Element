using System.Collections.Generic;
using System.Linq;
using Element.Configuration;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using Element.Presentation.OverlayEditor.KeyViewerEditor.Layers;
using Element.Presentation.Ui.Popovers;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  public static partial class SettingsPreview
  {
    private static Rect ViewerPixels(RectTransform rect, Camera camera)
    {
      var corners = new Vector3[4];
      rect.GetWorldCorners(corners);
      Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
      Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
      return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void CheckViewerGallery(KeyViewerEditorScreen screen, Camera camera, RenderTexture target, string name)
    {
      Transform root = screen.Frame.Root.transform;
      Press(ByName<Pressable>(root, "Viewer chooser"));
      Settle();
      var gallery = Field<ViewerGalleryPanel>(screen, "_gallery");
      var row = ByName<Pressable>(gallery.Root, "Choose hand-12k");
      var current = ByName<Pressable>(gallery.Root, "Choose hand-16k");
      var more = ByName<Pressable>(gallery.Root, "More hand-12k");
      var add = ByName<Pressable>(gallery.Root, "New viewer");
      var import = ByName<Pressable>(gallery.Root, "Import viewer");
      Rect Area(Pressable button) => ViewerPixels((RectTransform)button.transform, camera);
      Rect box = Area(row);
      Rect popup = ViewerPixels(gallery.Root, camera);
      Assert(popup.xMin >= 0 && popup.yMin >= 0 && popup.xMax <= target.width && popup.yMax <= target.height, name + ": gallery stays on screen");
      Rect dots = Area(more);
      Assert(box.width > popup.width * .7f && box.xMax <= dots.xMin &&
        Mathf.Abs((box.xMin - popup.xMin) - (popup.xMax - dots.xMax)) < 2,
        name + ": single full-width hit area, separate actions " + box + " " + dots + " " + popup);
      var canvas = row.GetComponentInParent<Canvas>();
      var raycaster = canvas.GetComponent<GraphicRaycaster>();
      bool added = raycaster == null;
      if (added) raycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
      if (!UnityEngine.Application.isPlaying) Call(raycaster, "OnEnable");
      try
      {
        var before = Capture(camera, target, name + "-gallery");
        var pointer = new PointerEventData(EventSystem.current);
        var hits = new List<RaycastResult>();
        void Over(Pressable button, float x, float y)
        {
          pointer.position = Rect.NormalizedToPoint(Area(button), new Vector2(x, y));
          EventSystem.current.RaycastAll(pointer, hits);
          Assert(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Pressable>() == button,
            name + ": " + button.name + " " + x + "," + y + " hit " + (hits.Count == 0 ? "nothing" : string.Join(", ", hits.Take(7).Select(h => h.gameObject.name + " @ " + h.depth))) + " wanted " + button.targetGraphic?.depth + " at " + pointer.position);
        }
        Over(row, .1f, .5f);
        Over(row, .36f, .5f);
        Over(row, .93f, .12f);
        Over(row, .93f, .88f);
        Over(more, .5f, .5f);
        Over(add, .5f, .5f);
        Over(import, .5f, .5f);
        Assert(Area(import).xMin > Area(add).xMax, name + ": file import and new layout have separate hit areas");
        Over(row, .8f, .5f);
        row.OnPointerEnter(pointer);
        Settle();
        var after = Capture(camera, target, name + "-gallery-hover");
        int pixels = Changed(before, after, target.width, box, out float center);
        // The miniature is drawn over the row and keeps its own color: a third of a narrow row.
        // Everything after it lights up, but for the letters.
        Rect words = box;
        words.xMin = ViewerPixels(row.GetComponentInChildren<TMP_Text>().rectTransform, camera).xMin;
        int beside = Changed(before, after, target.width, words, out _);
        Assert(beside > words.width * words.height * .85f && pixels > box.width * box.height * .6f
          && Mathf.Abs(center - box.center.x) < box.width * .1f,
          name + ": hover lights the whole row: " + pixels + " in " + box + ", " + beside + " in " + words);
        Assert(Changed(before, after, target.width, Area(more), out _) == 0 &&
               Changed(before, after, target.width, Area(current), out _) == 0, name + ": hover leaves other buttons alone");
        row.OnPointerExit(pointer);
        Settle();

        var scroll = ByName<ScrollRect>(gallery.Root, "Viewer list");
        var menu = Field<ListMenu>(gallery, "_menu");
        scroll.velocity = new Vector2(0, 300);
        Press(more);
        Settle();
        Assert(menu.Visible && scroll.velocity.sqrMagnitude == 0, name + ": a menu pins its source row during inertia");
        var model = Field<ViewerGalleryViewModel>(gallery, "_model");
        Assert(model.Actions.Value == "hand-12k", name + ": the menu marks its own button");
        var rename = ByName<Pressable>(menu.Root, "Rename viewer");
        camera.Render();
        Rect actions = ViewerPixels(menu.Root, camera);
        Assert(actions.xMin >= popup.xMax && actions.xMax <= target.width &&
          Mathf.Abs(Area(rename).center.y - Area(more).center.y) < 2, name + ": actions follow their row");
        Over(rename, .08f, .5f);
        Over(rename, .95f, .5f);
        foreach (var label in menu.Root.GetComponentsInChildren<TextMeshProUGUI>())
          Assert(!label.isTextOverflowing && label.textInfo.lineCount == 1, name + ": menu label fits " + label.text);
        rename.OnPointerEnter(pointer);
        Settle();
        Capture(camera, target, name + "-actions-hover");
        rename.OnPointerExit(pointer);
        scroll.content.anchoredPosition += new Vector2(0, 44);
        Call(scroll, "LateUpdate");
        Assert(!menu.Visible && gallery.Visible && model.Actions.Value == "", name + ": scrolling cannot leave actions beside another viewer");
        scroll.verticalNormalizedPosition = 1;
        Settle();
        var inUse = ByName<Pressable>(gallery.Root, "More hand-16k");
        Press(inUse);
        Settle();
        var status = ByName<TextMeshProUGUI>(menu.Root, "Viewer status");
        Assert(menu.Visible && Shown(status) && !status.isTextOverflowing &&
          status.GetComponentInParent<Pressable>() == null && ByName<Pressable>(menu.Root, "Delete viewer") == null,
          name + ": in-use status is readable and cannot be pressed");
        Capture(camera, target, name + "-actions-used");
        Press(inUse);
        Settle();
        Assert(!menu.Visible && model.Actions.Value == "", name + ": a second press closes the same menu");
        if (UnityEngine.Application.isPlaying)
        {
          Press(more);
          Settle();
          Press(ByName<Pressable>(root, "Rename viewer"));
          Settle();
          TMP_InputField field = ByName<TMP_InputField>(gallery.Root, "Viewer name");
          Call(field, "LateUpdate");
          Settle();
          Assert(field.isFocused && field.text == "12K"
            && Mathf.Abs(field.selectionStringAnchorPosition - field.selectionStringFocusPosition) == field.text.Length,
            name + ": inline rename focuses and selects just the layout name");
          Capture(camera, target, name + "-gallery-rename");
          field.text = "Cancelled";
          gallery.Escape();
          Settle();
          Assert(gallery.Visible && !gallery.Typing && Field<ViewerGalleryViewModel>(gallery, "_model").Tabs[1].Name == "12K",
            name + ": Escape abandons the inline rename and keeps the picker open");
        }
      }
      finally
      {
        if (added)
        {
          if (!UnityEngine.Application.isPlaying) Call(raycaster, "OnDisable");
          Object.DestroyImmediate(raycaster);
        }
        screen.Escape();
        Settle();
      }
      CheckViewerGalleryWidth(screen, camera, target, name);
    }

    private static void CheckViewerGalleryWidth(KeyViewerEditorScreen screen, Camera camera,
      RenderTexture target, string name)
    {
      var settings = new ElementSettings { KeyViewers = screen.Working.Clone() };
      var session = new KeyViewerSession(settings, screen.Tab.Id, null);
      using var panel = new ViewerGalleryPanel(screen.Frame, session, () => { }, () => { }, null);
      panel.Show();
      Settle();
      panel.Sync();
      Settle();
      var list = ByName<ScrollRect>(panel.Root, "Viewer list");
      var model = Field<ViewerGalleryViewModel>(panel, "_model");
      var last = model.Tabs.Last();
      var original = last.Name;
      float compact = panel.Root.rect.width;
      Assert(compact < 270, name + ": compact picker for 16K, 12K and other short names " + compact);
      list.verticalNormalizedPosition = 0;
      Settle();
      float offset = list.content.anchoredPosition.y;
      float Rename(string value)
      {
        float prior = panel.Root.rect.width;
        model.Begin(last);
        Settle();
        var field = panel.Root.GetComponentsInChildren<TMP_InputField>(false).Single(f => f.name == "Viewer name");
        Assert(field.text == last.Name && Mathf.Abs(list.content.anchoredPosition.y - offset) < 1,
          name + ": rename starts on the current name and row " + field.text + " / " + last.Name);
        field.text = value;
        panel.Sync();
        Settle();
        Assert(panel.Root.rect.width == prior, name + ": typing does not move the picker");
        field.onEndEdit.Invoke(field.text);
        Assert(!panel.Typing && last.Name == value, name + ": finishing the edit updates the viewer");
        panel.Sync();
        Settle();
        var row = ByName<Pressable>(panel.Root, "Choose " + last.Id);
        var label = row.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(t => t.text == value);
        Assert(label != null && !label.isTextTruncated && label.rectTransform.rect.width + 1 >= label.preferredWidth,
          name + ": full name fits after rename " + value + " at width " + panel.Root.rect.width);
        Assert(Mathf.Abs(list.content.anchoredPosition.y - offset) < 1,
          name + ": rename kept the scroll offset " + offset + " -> " + list.content.anchoredPosition.y);
        Rect popup = ViewerPixels(panel.Root, camera);
        Rect dots = ViewerPixels((RectTransform)ByName<Pressable>(panel.Root, "More " + last.Id).transform, camera);
        Assert(dots.xMax < popup.xMax && popup.xMax <= target.width, name + ": actions stay in the resized picker");
        return panel.Root.rect.width;
      }
      float small = Rename("iiiiiiiiii");
      float korean = Rename("양손 연습용 키뷰어");
      Capture(camera, target, name + "-gallery-korean");
      float wide = Rename("WWWWWWWWWW");
      Assert(korean > small && wide > korean,
        name + ": width follows glyphs for equal-length names " + small + ", " + korean + ", " + wide);
      Capture(camera, target, name + "-gallery-wide");
      list.verticalNormalizedPosition = 1;
      panel.Sync();
      Settle();
      Assert(panel.Root.rect.width == wide, name + ": width does not change while scrolling");
      list.verticalNormalizedPosition = 0;
      Settle();
      Assert(Rename(original) == compact, name + ": width shrinks after shortening the longest name");
      last.Name = "WWWWWWWWWW";
      panel.Show();
      Settle();
      Assert(panel.Root.rect.width == wide, name + ": an offscreen name contributes on open");
      Debug.Log("VIEWER_WIDTH " + name + " short=" + compact + " Korean=" + korean + " wide=" + wide);
    }

    private static void CheckLayersScroll(KeyViewerEditorScreen screen, Camera camera, string name)
    {
      var panel = Field<KeyViewerLayersPanel>(screen, "_layers");
      var model = panel.List;
      var scroll = Field<ScrollRect>(panel, "_scroll");
      var rows = model.Rows;
      void UpdateList() { Settle(); panel.Tick(); Settle(); }
      UpdateList();
      float height = scroll.viewport.rect.height;
      float room = Mathf.Max(0, scroll.content.sizeDelta.y - height);
      if (room <= 4)
      {
        Assert(model.Below == 0, name + ": a list that fits has no jump button");
        return;
      }
      Pressable More() => screen.Frame.Root.GetComponentsInChildren<Pressable>(false).FirstOrDefault(b => b.name == "Layers more below");
      void Check(float offset)
      {
        scroll.content.anchoredPosition = new Vector2(0, offset);
        UpdateList();
        int below = model.Below;
        UpdateList();
        Assert(Mathf.Abs(height - scroll.viewport.rect.height) < .5f && Mathf.Abs(scroll.content.anchoredPosition.y - offset) < .5f,
          name + ": showing the jump button leaves the scroll position and viewport fixed");
        Rect viewport = ViewerPixels(scroll.viewport, camera);
        int missing = 0;
        foreach (var row in rows)
        {
          var button = ByName<Pressable>(screen.Frame.Root.transform, "Layer row " + row.Key);
          Rect box = ViewerPixels((RectTransform)button.transform, camera);
          if (box.yMin < viewport.yMin - .5f) missing++;
        }
        Assert(below == model.Below && below == missing && (More() != null) == (missing > 0),
          name + ": the jump button reflects clipped rows: " + below + " then " + model.Below + " expected " + missing + " at " + offset);
        if (missing > 0)
        {
          Rect pill = ViewerPixels((RectTransform)More().transform, camera);
          Assert(pill.yMax <= viewport.yMin && Mathf.Abs(pill.center.x - viewport.center.x) < 1 && pill.width > pill.height * 3,
            name + ": the full text and chevron sit centered below the list");
        }
      }
      Check(0);
      Press(More());
      UpdateList();
      Assert(model.Below == 0 && Mathf.Abs(scroll.content.anchoredPosition.y - room) < .5f, name + ": click reveals the last row");
      foreach (float gap in new[] { 0, 5, 10, 41, 45, 100 }) Check(Mathf.Max(0, room - gap));
      Check(0);
      var next = rows[rows.Length - 2];
      if (next.Stat) screen.Select(stats: new[] { next.Index });
      else screen.Select(new[] { next.Index });
      UpdateList();
      UpdateList();
      Rect revealed = ViewerPixels((RectTransform)ByName<Pressable>(screen.Frame.Root.transform, "Layer row " + next.Key).transform, camera);
      Assert(revealed.yMin >= ViewerPixels(scroll.viewport, camera).yMin - .5f, name + ": external selection reveals the whole row");
      Check(0);
    }
  }
}
