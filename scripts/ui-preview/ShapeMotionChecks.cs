using Element.Domain.Overlay.Functions;
using Element.Domain.Overlay.Text;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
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
  // shrinks into its place. Capture the same paths with a real keypad and interrupted changes.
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
        // Use the same animation and hit targets as the real dock.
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
          model.Show("size", Strings.Common.Measure.Size, "");
        }
        // Optional 60 fps source frames for reviewing the complete motion at normal speed.
        bool record = name == "shape-condition" && Environment.GetEnvironmentVariable("UI_PREVIEW_MOTION_FRAMES") == "1";
        bool capture = record;
        int serial = 0;
        void Step(int frames)
        {
          for (int i = 0; i < frames; i++)
          {
            ElementUI.Runtime.Flush(1f / 60);
            if (capture)
              SaveFrame(camera, target, new[] { canvas }, "morph-" + (serial++).ToString("D4"), false);
          }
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

        Pressable ActiveKey(string label) =>
          method.Root.GetComponentsInChildren<Pressable>(false).Single(button => button.name == label);

        Rect Control(string label)
        {
          RectTransform found = method.Root.GetComponentsInChildren<RectTransform>(false).FirstOrDefault(button => button.name == label);
          Assert(found != null, name + ": " + label + " is on screen");
          return ScreenRectOf(found);
        }

        Show();
        Step(30);
        Assert(model.Method.Value == DockMethod.Function && !model.Morphing.Value, name + ": the function stands whole");
        Rect whole = SlotIn(slot, false);
        Rect divide = Control("Key ÷");
        bool condition = name == "shape-condition";
        Rect mark = condition ? Control("Condition mark true") : default;
        SaveFrame(camera, target, new[] { canvas }, name + "-whole");

        // Into the slot: it starts where it stood in the whole function, at its size, and settles into its place.
        editing.Enter(slot);
        Show();
        Step(1);
        Assert(model.Morphing.Value, name + ": into a slot the function opens up");
        Rect start = SlotIn(slot, true);
        Assert(Near(divide, Control("Key ÷")), name + ": division starts in the operator row");
        if (condition)
          Assert(Near(mark, Control("Condition mark true")), "the check starts at the end of its branch");
        Assert(Near(Control("Function focus"), start), name + ": the outline starts around the pressed card");
        Assert(Near(start, whole), name + ": the slot starts where it stood in the whole function, at its size: " + start + " / " + whole);
        SaveFrame(camera, target, new[] { canvas }, name + "-in-start", false);
        Step(5);
        Rect half = SlotIn(slot, true);
        Assert(!Near(Control("Key ÷"), divide), name + ": operators travel to the keypad with their cards");
        SaveFrame(camera, target, new[] { canvas }, name + "-in-half", false);
        Step(40);
        Rect rest = SlotIn(slot, true);
        Assert(Near(Control("Function focus"), rest) && !model.Shapes.Running, name + ": the outline rests on the open slot");
        Assert(!Near(rest, whole) && !Near(half, rest) && !Near(half, whole), name + ": on its way, then in its own place: " + half + " / " + rest);
        Step(5);
        Assert(Near(SlotIn(slot, true), rest), name + ": at rest it stays");
        SaveFrame(camera, target, new[] { canvas }, name + "-in-rest");

        // Across to another slot: the function opens up under that one, its slots moving to their new places.
        Rect other = SlotIn(across, true);
        Rect keypad = Control("Key 7");
        Pressable seven = ActiveKey("Key 7");
        editing.HopInside(across);
        Show();
        Step(1);
        Assert(Near(SlotIn(across, true), other), name + ": across, the other slot starts where it stood: " + SlotIn(across, true) + " / " + other);
        Step(5);
        if (condition)
        {
          Assert(ReferenceEquals(seven, ActiveKey("Key 7")), "the same keypad stays mounted between the two answers");
          Assert(Near(keypad, Control("Key 7")), "moving across the two answers leaves the keypad where it is");
          Rect focus = Control("Function focus");
          Assert(focus.width > rest.width + 5, "the focus ring leads with its forward edge");
          Assert(focus.center.x > rest.center.x && focus.center.x < other.center.x, "the outline glides between the two answers");
          foreach (CanvasGroup group in method.Root.GetComponentsInChildren<CanvasGroup>(false))
            if (group.GetComponentsInChildren<Pressable>(false).Any(button => button.name == "Key 7"))
              Assert(group.alpha > .98f, "staying on the keypad never fades the keypad");
        }
        SaveFrame(camera, target, new[] { canvas }, name + "-across-half", false);
        Step(40);
        SaveFrame(camera, target, new[] { canvas }, name + "-across-rest");

        // Back out: the whole function again, the slot moving back from where it stood opened up.
        Rect opened = SlotIn(across, true);
        Rect flatMark = condition ? Control("Condition mark true") : default;
        editing.LeaveInside();
        Show();
        Step(1);
        if (condition)
          Assert(Near(flatMark, Control("Condition mark true")), "the check leaves the crossbar without jumping");
        Assert(!model.Morphing.Value && Near(SlotIn(across, false), opened),
          name + ": back out, the slot starts where it stood opened up: " + SlotIn(across, false) + " / " + opened);
        Step(5);
        SaveFrame(camera, target, new[] { canvas }, name + "-out-half", false);
        Step(40);
        SaveFrame(camera, target, new[] { canvas }, name + "-out-rest");
        Assert(Near(Control("Key ÷"), divide), name + ": division settles in the operator row again");
        Assert(!model.Shapes.Running && !model.Shapes.Closing.Value, name + ": the clock stops as the opening closes");
        Assert(!method.Root.GetComponentsInChildren<Pressable>(false).Any(button => button.name == "Key 7"),
          name + ": the retired keypad doesn't catch presses");

        if (condition)
        {
          // A different tool, with the answers moving below it, then the same number pad between different rows.
          editing.Enter(OverlayFunctions.Sign);
          Show();
          Step(8);
          SaveFrame(camera, target, new[] { canvas }, name + "-compare-half", false);
          Step(35);
          Assert(model.Method.Value == DockMethod.Compare, "the comparison opens between the question and the answers");
          editing.HopInside(OverlayFunctions.Right);
          Show();
          Step(8);
          SaveFrame(camera, target, new[] { canvas }, name + "-number-half", false);
          Step(35);
          editing.HopInside(OverlayFunctions.Then);
          Show();
          Step(8);
          SaveFrame(camera, target, new[] { canvas }, name + "-row-half", false);
          Step(35);

          // Reverse twice while moving. Every hand-off must start at the actual presentation position.
          editing.LeaveInside();
          Show();
          Step(6);
          Rect moving = SlotIn(slot, false);
          Rect movingKey = Control("Key ÷");
          editing.Enter(across);
          Show();
          Step(1);
          Assert(Near(moving, SlotIn(slot, true)) && Near(movingKey, Control("Key ÷")),
            "reopening during a close continues at the visible card and operator");
          Step(5);
          Rect interrupted = SlotIn(slot, true);
          editing.HopInside(OverlayFunctions.Right);
          Show();
          Step(1);
          Assert(Near(interrupted, SlotIn(slot, true)), "a second redirection preserves the partially moved card");
          Step(35);
          editing.LeaveInside();
          Show();
          Step(45);
          Assert(Near(whole, SlotIn(slot, false)) && Near(divide, Control("Key ÷")), "interruptions leave no accumulated offset");
          capture = false;

          // Compare the same instant at frame rates below and above 60 Hz.
          Rect sample = default;
          foreach (int hz in new[] { 30, 60, 120 })
          {
            editing.Enter(slot);
            Show();
            Step(1);
            for (int step = 0; step < hz / 10; step++)
              ElementUI.Runtime.Flush(1f / hz);
            Canvas.ForceUpdateCanvases();
            Rect current = SlotIn(slot, true);
            if (hz != 30)
              Assert(Near(sample, current), "same position after 100 ms at " + hz + " Hz: " + current + " / " + sample);
            sample = current;
            Step(30);
            editing.LeaveInside();
            Show();
            Step(30);
          }

          SetField(model, "_reduceMotion", true);
          editing.Enter(slot);
          Show();
          Step(1);
          Assert(!model.Shapes.Running && Near(rest, SlotIn(slot, true)), "reduced motion opens at the final frame");
          editing.LeaveInside();
          Show();
          Step(1);
          Assert(!model.Shapes.Running && !model.Shapes.Closing.Value && Near(whole, SlotIn(slot, false)), "reduced motion leaves no outgoing controls");
          SetField(model, "_reduceMotion", false);

          // The first nested function grows out of its containing card.
          capture = record;
          editing.Deactivate();
          held[0] = OverlayVariable.Parse("if(all({combo}>=100);round({combo};2;4;false);40)");
          editing.Activate(new FormulaSlot("size", OverlayValueType.Number, () => held[0], variable => held[0] = variable));
          Show();
          Step(30);
          Rect parent = SlotIn(slot, false);
          Pressable parentKey = ActiveKey("Key ÷");
          Rect parentKeyBounds = Control("Key ÷");
          editing.Enter(slot);
          Show();
          Step(1);
          SaveFrame(camera, target, new[] { canvas }, name + "-nested-start", false);
          Rect nested = Control("Input method body");
          Assert(Near(SlotIn(slot, false), parent), "the parent stays visible at the instant the child starts growing");
          Assert(!model.Folded.Value && !model.Morphing.Value && model.Form.Key.Value == OverlayFunctions.Round
            && Vector2.Distance(parent.center, nested.center) < 1.5f && nested.width <= parent.width + 1,
            "the nested tool starts at the parent slot: " + nested + " / " + parent + ", scale " + model.BodyScale);
          float startScale = model.BodyScale;
          Step(7);
          SaveFrame(camera, target, new[] { canvas }, name + "-nested-half", false);
          Assert(model.BodyScale > startScale && model.BodyScale < 1, "the nested tool expands continuously");
          Assert(ReferenceEquals(parentKey, ActiveKey("Key ÷")), "parent and child share one live operator row");
          Assert(Near(parentKeyBounds, Control("Key ÷")), "the operator row stays in place while the child expands");
          Step(30);
          Assert(Mathf.Abs(model.BodyScale - 1) < .001f, "the nested tool arrives at full size");
          Assert(!method.Root.GetComponentsInChildren<RectTransform>(false).Any(view => view.name == "Previous function"),
            "the parent is retired when the nested form arrives");
          Rect originalDigits = Control("Digits number");
          editing.Enter(OverlayFunctions.DigitsValue);
          Show();
          Step(1);
          Assert(model.Folded.Value && model.Morphing.Value && Near(originalDigits, Control("Digits number")),
            "the number preview stays connected to its nested function");
          Step(7);
          SaveFrame(camera, target, new[] { canvas }, name + "-digits-half", false);
          Step(30);
          Assert(!Near(originalDigits, Control("Digits number")), "the digit preview moves with its field");
          editing.LeaveInside();
          Show();
          Step(30);
          Assert(Near(originalDigits, Control("Digits number")), "the digit preview settles back at its original height");
          Rect fullChild = Control("Input method body");
          editing.LeaveInside();
          Show();
          Step(1);
          Assert(Near(fullChild, Control("Previous function")), "the nested form starts its return at full size");
          Step(6);
          Rect shrinking = Control("Previous function");
          Assert(shrinking.width < fullChild.width && shrinking.width > nested.width, "the tool shrinks toward the parent slot");
          SaveFrame(camera, target, new[] { canvas }, name + "-nested-return", false);
          Step(30);
          Assert(Near(SlotIn(slot, false), parent), "returning from a nested function lands on the same card");

          capture = false;
          editing.Enter(slot);
          Show();
          Step(6);
          Rect partialChild = Control("Input method body");
          editing.LeaveInside();
          Show();
          Step(1);
          Assert(Near(partialChild, Control("Previous function")), "an interrupted expansion returns from the visible bounds");
          Step(3);
          Rect returning = Control("Previous function");
          editing.Enter(slot);
          Show();
          Step(1);
          Assert(Near(returning, Control("Input method body")), "reopening a nested form continues at its current size");
          Step(30);
          editing.LeaveInside();
          Show();
          Step(30);

          // A different function within the same edited field has its own identities.
          var oldCard = model.Form.Slot(slot).Identity.Value;
          Assert(model.Shapes.TryFrame(oldCard, out _), "the open form keeps the current card bounds");

          // The result swatch has a different size in each layout.
          capture = record;
          editing.Deactivate();
          held[0] = OverlayVariable.Parse("tone(#FF0000;120;100;100)");
          editing.Activate(new FormulaSlot("size", OverlayValueType.Color, () => held[0], variable => held[0] = variable));
          Show();
          Step(30);
          Assert(!model.Shapes.TryFrame(oldCard, out _), "leaving a function discards its old card bounds");
          Rect swatch = Control("Function result");
          editing.Enter(1);
          Show();
          Step(1);
          Assert(Near(swatch, Control("Function result")), "the opening preserves the color preview's initial bounds");
          Assert(!model.Shapes.HasOperatorRow.Value, "a color function opens without a row of floating operators");
          Step(7);
          Rect inFlight = Control("Function result");
          SaveFrame(camera, target, new[] { canvas }, "shape-tone-half", false);
          Step(30);
          Rect small = Control("Function result");
          Assert(swatch.width > inFlight.width && inFlight.width > small.width,
            "the color preview shrinks with the fields: " + swatch + " / " + inFlight + " / " + small);
          editing.HopInside(3);
          Show();
          Step(30);
          Assert(Near(small, Control("Function result")), "moving between sliders leaves the color preview still");
          editing.LeaveInside();
          Show();
          Step(30);
          Assert(Near(swatch, Control("Function result")), "closing restores the original preview bounds");

          capture = false;
          // The Boolean field of Round keeps the parent in place.
          editing.Deactivate();
          held[0] = OverlayVariable.Parse("round({combo};2;4;false)");
          editing.Activate(new FormulaSlot("size", OverlayValueType.Number, () => held[0], variable => held[0] = variable));
          Show();
          Step(30);
          Rect beforeToggle = Control("Digits number");
          editing.Enter(OverlayFunctions.DigitsCommas);
          Show();
          Step(1);
          Assert(!model.Morphing.Value && Mathf.Abs(model.BodyScale - 1) < .001f && Near(beforeToggle, Control("Digits number")),
            "selecting a Boolean leaves the same function in place");
          Step(30);
          editing.LeaveInside();
          Show();
          Step(1);
          Assert(Mathf.Abs(model.BodyScale - 1) < .001f, "leaving a Boolean never zooms the form");
          Step(30);
          Assert(Near(beforeToggle, Control("Digits number")), "the number preview returns to its initial position");

          // A non-empty Mix uses an actual number between its two fixed endpoints.
          editing.Deactivate();
          held[0] = OverlayVariable.Parse("mix(50;#FFFFFF;#B8722C)");
          editing.Activate(new FormulaSlot("color", OverlayValueType.Color, () => held[0], variable => held[0] = variable));
          void MixAmount(string expected, string frame)
          {
            model.Show("color", Strings.Common.Paint.Color, "");
            Step(30);
            SaveFrame(camera, target, new[] { canvas }, "shape-mix-" + frame, false);
            Pressable amount = ActiveKey("Function slot 0");
            TextMeshProUGUI label = amount.GetComponentsInChildren<TextMeshProUGUI>(false).Single(t => t.text == expected);
            label.ForceMeshUpdate();
            Assert(label.textInfo.characterCount == expected.Length && label.textInfo.characterInfo.Take(expected.Length).All(c => c.isVisible)
              && DrawnOpacity(label.transform) > .99f, "Mix must draw " + expected + " in the " + frame + " amount field: "
              + label.rectTransform.rect + " at " + label.fontSize + "pt, characters " + label.textInfo.characterCount);
          }
          MixAmount("50", "whole");
          editing.Enter(0);
          MixAmount("50", "open");
          editing.Erase();
          MixAmount("5", "edited");
          editing.Erase();
          editing.Press('1');
          editing.Press('0');
          editing.Press('0');
          MixAmount("100", "end");
          editing.Press('.');
          editing.Press('5');
          MixAmount("100.5", "decimal");
          editing.LeaveInside();
          MixAmount("100.5", "closed");
        }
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
