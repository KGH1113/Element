using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Text;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.Overlay.Values;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Formula;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.TextEditor;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using ElementKit.Hosting;
using ElementKit.Values;
using ElementUI.Ugui;
using ElementUI;
using Object = UnityEngine.Object;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using TMPro;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

namespace Element.Editor
{
  // A function's input method turning from one shape into another with motion on: whole, opened up around a
  // slot, opened up around another, and whole again. The slot gone into starts where it stood and grows or
  // shrinks into its place; frames at the start, halfway and at rest show the two shapes crossing over.
  public static partial class SettingsPreview
  {
    private static void RenderShapeMotion()
    {
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      OverlayValues live = new OverlayValues();
      live.Set(OverlayValueId.Combo, new System.Text.StringBuilder("412"), 412);
      ShapeMotion(font, live, "map({combo};0;100;0;100)", "shape-map", 0, 4);
      ShapeMotion(font, live, "if(all({combo}>=100);60;40)", "shape-condition", OverlayFunctions.Then, OverlayFunctions.Otherwise);
    }

    private static void ShapeMotion(TMP_FontAsset font, OverlayValues live, string formula, string name, int slot, int across)
    {
      RDString.language = SystemLanguage.Korean;
      const int width = 420, height = 460;
      GameObject root = new GameObject("Shape motion fixture", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
      Canvas canvas = root.GetComponent<Canvas>();
      canvas.renderMode = RenderMode.ScreenSpaceOverlay;
      GameObject cameraRoot = new GameObject("Shape motion camera", typeof(Camera));
      Camera camera = cameraRoot.GetComponent<Camera>();
      camera.orthographic = true;
      camera.clearFlags = CameraClearFlags.SolidColor;
      camera.backgroundColor = new Color(.08f, .08f, .09f);
      RenderTexture target = new RenderTexture(width, height, 24);
      camera.targetTexture = target;
      UiFactory ui = new UiFactory(font);
      ScreenPanel method = null;
      System.Action refresh = _refresh;
      // Saving a frame mustn't let time pass: the motion is caught where it is.
      _refresh = Canvas.ForceUpdateCanvases;
      try
      {
        RectTransform view = ui.Rect("View", root.transform, 0, 0, width, height);
        OverlayVariable[] held = { OverlayVariable.Parse(formula) };
        FormulaEditing editing = new FormulaEditing();
        editing.Activate(new FormulaSlot("size", OverlayValueType.Number, () => held[0], variable => held[0] = variable));
        // Motion on: the dock's own arrival still rests at once below, so only the shapes move.
        InputDockViewModel model = new InputDockViewModel(live, editing, NoDockActions.Instance, false);
        method = new ScreenPanel("Input method", view, Color.clear, false);
        method.Mount(
          new ElementBackend(new ElementTheme(UiFonts.Choose(font), false) { Compact = true }),
          new InputMethodView(model).Environment(EditorEnvironment.ReduceMotion, false),
          null,
          KeypadView.Width
        );
        method.Root.anchoredPosition = new Vector2((width - KeypadView.Width) / 2, -20);
        void Show()
        {
          model.Show("size", L("크기", "Size"), "");
          model.Arrival.Play(0);
        }
        void Step(int frames)
        {
          for (int i = 0; i < frames; i++)
            ElementUI.Runtime.Flush(1f / 60);
          Canvas.ForceUpdateCanvases();
        }
        // The slot's button drawn in the opened-up shape, or in the whole one.
        Rect SlotIn(int which, bool opened)
        {
          Pressable found = method.Root.GetComponentsInChildren<Pressable>(false).FirstOrDefault(button =>
            (button.name == "Function slot " + which || button.name == "Condition slot " + which)
            && button.GetComponentsInParent<RectTransform>(true).Any(part => part.name == "Function morph") == opened);
          Assert(found != null, name + ": slot " + which + " is drawn " + (opened ? "opened up" : "whole"));
          return ScreenRectOf((RectTransform)found.transform);
        }
        bool Near(Rect a, Rect b) =>
          Mathf.Abs(a.center.x - b.center.x) < 1.5f && Mathf.Abs(a.center.y - b.center.y) < 1.5f
          && Mathf.Abs(a.width - b.width) < 1.5f && Mathf.Abs(a.height - b.height) < 1.5f;

        Show();
        Step(30);
        Assert(model.Method.Value == DockMethod.Function && !model.Morphing.Value, name + ": the function stands whole");
        Rect whole = SlotIn(slot, false);
        SaveFrame(camera, target, new[] { canvas }, name + "-whole");

        // Into the slot: it starts where it stood in the whole function, at its size, and settles into its place.
        editing.Enter(slot);
        Show();
        Step(1);
        Assert(model.Morphing.Value, name + ": into a slot the function opens up");
        Rect start = SlotIn(slot, true);
        Assert(Near(start, whole), name + ": the slot starts where it stood in the whole function, at its size: " + start + " / " + whole);
        SaveFrame(camera, target, new[] { canvas }, name + "-in-start", false);
        Step(5);
        Rect half = SlotIn(slot, true);
        SaveFrame(camera, target, new[] { canvas }, name + "-in-half", false);
        Step(40);
        Rect rest = SlotIn(slot, true);
        Assert(!Near(rest, whole) && !Near(half, rest) && !Near(half, whole), name + ": on its way, then in its own place: " + half + " / " + rest);
        Step(5);
        Assert(Near(SlotIn(slot, true), rest), name + ": at rest it stays");
        SaveFrame(camera, target, new[] { canvas }, name + "-in-rest");

        // Across to another slot: the function opens up under that one, its slots moving to their new places.
        Rect other = SlotIn(across, true);
        editing.HopInside(across);
        Show();
        Step(1);
        Assert(Near(SlotIn(across, true), other), name + ": across, the other slot starts where it stood: " + SlotIn(across, true) + " / " + other);
        Step(5);
        SaveFrame(camera, target, new[] { canvas }, name + "-across-half", false);
        Step(40);
        SaveFrame(camera, target, new[] { canvas }, name + "-across-rest");

        // Back out: the whole function again, the slot moving back from where it stood opened up.
        Rect opened = SlotIn(across, true);
        editing.LeaveInside();
        Show();
        Step(1);
        Assert(!model.Morphing.Value && Near(SlotIn(across, false), opened),
          name + ": back out, the slot starts where it stood opened up: " + SlotIn(across, false) + " / " + opened);
        Step(5);
        SaveFrame(camera, target, new[] { canvas }, name + "-out-half", false);
        Step(40);
        SaveFrame(camera, target, new[] { canvas }, name + "-out-rest");
      }
      finally
      {
        _refresh = refresh;
        method?.Dispose();
        ui.Dispose();
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(cameraRoot);
        Object.DestroyImmediate(target);
      }
    }
  }
}
