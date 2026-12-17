using System.Collections.Generic;
using System.IO;
using Element.Presentation.OverlayEditor.KeyViewerEditor;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  // Execute in Unity Play Mode so TMP owns both the Caret child and the mesh.
  public static partial class SettingsPreview
  {
    // Real LateUpdates must keep the insertion point alive through a model refresh.
    private static IEnumerable<int> ViewerTypingFrames(KeyViewerEditorScreen screen, int key, TMP_InputField input,
      Camera camera, RenderTexture target, string name)
    {
      var canvas = input.GetComponentInParent<Canvas>();
      var raycaster = canvas.GetComponent<GraphicRaycaster>();
      bool added = raycaster == null;
      if (added) raycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
      try
      {
        Assert(string.IsNullOrEmpty(input.text), name + ": the default binding is a placeholder");
        var original = CaretOf(input);
        Vector2 point = Point(input, 0);
        Click(input, point, point, advance: false);
        yield return Time.frameCount;
        screen.Tick();
        yield return Time.frameCount;
        Assert(input.isFocused && input.stringPosition == 0, name + ": native frame focus in an empty field");
        input.ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Z, character = 'z' });
        input.ForceLabelUpdate();
        yield return Time.frameCount;
        screen.Tick();
        yield return Time.frameCount;
        Assert(screen.Tab.Keys[key].DisplayText == "z" && input.text == "z" && input.stringPosition == 1,
          name + ": typing updates the live key without a shortcut");
        Assert(input.isFocused && CaretOf(input) == original && original.GetComponent<CanvasRenderer>().GetMesh().vertexCount >= 4,
          name + ": the real TMP caret survives editing through a screen refresh");
        Capture(camera, target, name + "-typed");
        input.ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Backspace });
        input.ForceLabelUpdate();
        yield return Time.frameCount;
        screen.Tick();
        Assert(input.isFocused && input.text == "" && screen.Keys.Count == 1 && screen.Tab.Keys.Count == 16,
          name + ": Backspace edits text, leaving the selected key in place");
        input.DeactivateInputField();
        EventSystem.current.SetSelectedGameObject(null);
        yield return Time.frameCount;
      }
      finally
      {
        if (added) Object.DestroyImmediate(raycaster);
      }
    }

    // Use the actual field on the mounted panel and the fixture's own EventSystem.
    private static void CheckViewerCaret(TMP_InputField input, Camera camera, RenderTexture target, string name, bool number = false)
    {
      Canvas canvas = input.GetComponentInParent<Canvas>();
      Assert(EventSystem.current != null && camera.targetTexture == target && canvas.renderMode != RenderMode.ScreenSpaceOverlay, "caret: the fixture's event system is current and the camera draws the canvas into the texture");
      Assert(UnityEngine.Application.isPlaying && !input.onFocusSelectAll, "a click places an insertion point");
      GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
      bool added = raycaster == null;
      if (added) raycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
      string text = input.text;
      float blink = input.caretBlinkRate;
      try
      {
        Assert(CaretOf(input) != null, "caret: TMP made the Caret child with its renderer");
        input.caretBlinkRate = 0;
        if (number)
        {
          Click(input, Point(input, 2), Point(input, 2));
          Settle();
          var viewport = input.GetComponentInParent<ScrollRect>().viewport;
          float y = viewport.InverseTransformPoint(input.targetGraphic.rectTransform.TransformPoint(input.targetGraphic.rectTransform.rect.center)).y;
          Assert(y >= viewport.rect.yMin + 14 && y <= viewport.rect.yMax - 14, name + ": the focused field clears both viewport edges");
          input.DeactivateInputField();
          EventSystem.current.SetSelectedGameObject(null);
          Settle();
          CaretCase(input, camera, target, name + "-mid", text, 2, 2);
          CaretCase(input, camera, target, name + "-selection", text, 1, 3);
        }
        else
        {
          CaretCase(input, camera, target, name + "-empty", "", 0, 0);
          CaretCase(input, camera, target, name + "-mid", "Hello world", 5, 5);
          CaretCase(input, camera, target, name + "-selection", "Hello world", 2, 7);
          CaretCase(input, camera, target, name + "-korean", "안녕하세요", 2, 2);
        }
        CheckViewerFieldHits(input, camera, name);
      }
      finally
      {
        input.DeactivateInputField(); EventSystem.current.SetSelectedGameObject(null);
        input.text = text; input.caretBlinkRate = blink;
        if (added) Object.DestroyImmediate(raycaster);
        Canvas.ForceUpdateCanvases();
      }
      _checks++;
    }

    // A click (from == to) or a drag between two insertion points of `text`: what changes on screen is the caret or the selection.
    private static void CaretCase(TMP_InputField input, Camera camera, RenderTexture target, string shot, string text, int from, int to)
    {
      input.SetTextWithoutNotify(text); input.textComponent.ForceMeshUpdate();
      Color32[] before = Capture(camera, target, null);
      Vector3[] c = new Vector3[4];
      input.textViewport.GetWorldCorners(c);
      Camera eye = input.GetComponentInParent<Canvas>().worldCamera;
      Vector2 low = RectTransformUtility.WorldToScreenPoint(eye, c[0]), high = RectTransformUtility.WorldToScreenPoint(eye, c[2]);
      Rect field = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
      Assert(Changed(before, Capture(camera, target, null), target.width, field, out _) == 0, "caret (" + shot + "): the picture is steady before the click");
      Vector2 a = Point(input, from), b = Point(input, to);
      Click(input, a, b);
      input.textComponent.ForceMeshUpdate();
      bool drag = from != to;
      Assert(input.isFocused && input.selectionStringAnchorPosition == from && input.stringPosition == to,
        "caret (" + shot + "): a press and release (or drag) focus the field with the caret at " + from + ".." + to + ": " + input.isFocused + " " + input.selectionStringAnchorPosition + ".." + input.stringPosition);
      Settle();
      int count = Changed(before, Capture(camera, target, shot), target.width, field, out float middle);
      Assert(count >= (drag ? 20 : 3) && (drag ? middle > a.x && middle < b.x : Mathf.Abs(middle - a.x) <= 5),
        "caret (" + shot + "): the " + (drag ? "selection" : "caret") + " is on screen at the insertion point: " + count + " px, centre " + middle + " for " + a.x + ".." + b.x);
      input.DeactivateInputField(); EventSystem.current.SetSelectedGameObject(null);
      Settle();
    }

    private static void CheckViewerFieldHits(TMP_InputField input, Camera camera, string name)
    {
      var graphic = input.targetGraphic.rectTransform;
      var pointer = new PointerEventData(EventSystem.current);
      var hits = new List<RaycastResult>();
      foreach (float padding in new[] { -12f, 12f })
      {
        Vector3 point = graphic.TransformPoint(graphic.rect.center + padding * Vector2.up);
        pointer.position = RectTransformUtility.WorldToScreenPoint(camera, point);
        EventSystem.current.RaycastAll(pointer, hits);
        Assert(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<TMP_InputField>() == input,
          name + ": a click near the field edge reaches the input at y " + padding);
      }
    }

    // As the event system delivers it: a raycast that must hit the field, then down, (drag,) up and click.
    private static void Click(TMP_InputField input, Vector2 at, Vector2 to, bool advance = true)
    {
      PointerEventData p = new PointerEventData(EventSystem.current) { position = at, pressPosition = at, button = PointerEventData.InputButton.Left };
      List<RaycastResult> hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(p, hits);
      Assert(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(input.transform), "caret: a click on the field reaches it, not " + (hits.Count > 0 ? hits[0].gameObject.name : "nothing"));
      p.pointerCurrentRaycast = p.pointerPressRaycast = hits[0];
      p.pointerPress = p.rawPointerPress = p.pointerDrag = input.gameObject; p.eligibleForClick = true;
      Set(input, "m_PointerDownClickStartTime", -100f); // not a double click
      GameObject go = input.gameObject;
      ExecuteEvents.Execute(go, p, ExecuteEvents.initializePotentialDrag); ExecuteEvents.Execute(go, p, ExecuteEvents.pointerDownHandler);
      if (advance) Call(input, "LateUpdate");
      if (at != to)
      {
        ExecuteEvents.Execute(go, p, ExecuteEvents.beginDragHandler); p.position = to; p.dragging = true;
        ExecuteEvents.Execute(go, p, ExecuteEvents.dragHandler); ExecuteEvents.Execute(go, p, ExecuteEvents.endDragHandler);
      }
      ExecuteEvents.Execute(go, p, ExecuteEvents.pointerUpHandler);
      if (at == to)
        ExecuteEvents.Execute(go, p, ExecuteEvents.pointerClickHandler);
    }

    // The insertion point before character `index`, in the picture's pixels (origin bottom left).
    private static Vector2 Point(TMP_InputField input, int index)
    {
      TMP_Text text = input.textComponent;
      Vector3 local = new Vector3(text.rectTransform.rect.xMin + 1, text.rectTransform.rect.center.y);
      TMP_CharacterInfo[] chars = text.textInfo.characterInfo;
      if (text.textInfo.characterCount > 0)
        local = new Vector3(index <= 0 ? chars[0].bottomLeft.x : chars[index - 1].xAdvance, (chars[Mathf.Max(index, 1) - 1].topLeft.y + chars[Mathf.Max(index, 1) - 1].bottomLeft.y) * .5f);
      return RectTransformUtility.WorldToScreenPoint(text.canvas.worldCamera, text.transform.TransformPoint(local));
    }

    // How many pixels inside the rect differ clearly between two pictures, and their middle's x.
    private static int Changed(Color32[] a, Color32[] b, int width, Rect rect, out float middle)
    {
      double sx = 0; int n = 0;
      for (int y = Mathf.Max(0, (int)rect.yMin); y < Mathf.Min(a.Length / width, (int)rect.yMax); y++)
        for (int x = Mathf.Max(0, (int)rect.xMin); x < Mathf.Min(width, (int)rect.xMax); x++)
        {
          Color32 p = a[y * width + x], q = b[y * width + x];
          if (Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b) >= 40) { sx += x; n++; }
        }
      middle = n == 0 ? float.NaN : (float)(sx / n);
      return n;
    }

    private static Color32[] Capture(Camera camera, RenderTexture target, string save)
    {
      Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
      Texture2D image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
      image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
      Color32[] pixels = image.GetPixels32();
      if (save != null) File.WriteAllBytes(Path.Combine(_output, save + ".png"), image.EncodeToPNG());
      RenderTexture.active = null; Object.DestroyImmediate(image);
      return pixels;
    }

    private static Transform CaretOf(TMP_InputField input) => input.textComponent.transform.parent.Find("Caret");
    private static void Set(TMP_InputField input, string name, object value) => typeof(TMP_InputField).GetField(name, Private).SetValue(input, value);

  }
}
