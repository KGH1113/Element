using Element.Presentation.Localization;
using System.Linq;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.Overlay.Text;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.OverlayEditor.Parts.Place;
using Element.Presentation.OverlayEditor.ShapeEditor;
using Element.Presentation.OverlayEditor.TextEditor;
using ElementUI.Ugui;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Editor
{
  // 이동 and 보이기 as the player sets them in the column's Element group, the
  // column scrolling when its rows don't fit above the dock, and Done saving
  // what the game then draws: moved on top of its place, or not drawn (faint,
  // and marked on its order card, in the editor).
  public static partial class SettingsPreview
  {
    private static void CheckElementFields(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name)
    {
      TextOverlayElement accuracy = host.LayoutTargets.OfType<TextOverlayElement>().Single(target => target.Id == "accuracy");
      Select(editor, IndexOf(editor, accuracy));
      PressEdit(editor);
      TextEditorScreen text = (TextEditorScreen)Kind<TextKind>(editor).Editor;
      Assert(text.IsOpen, "the X-Accuracy text opens in the editor");
      ElementPlace place = Field<ElementPlace>(text, "_place");
      InspectorPanel inspector = EditorInspector(text);
      Settle();

      // The Element group: where it grows from, 이동 as one row of → and ↓, and 보이기.
      Pressable moveX = ByName<Pressable>(inspector.Root, "Move x"), moveY = ByName<Pressable>(inspector.Root, "Move y");
      RectTransform moveRow = ByName<RectTransform>(inspector.Root, "Move");
      Pressable visible = ByName<Pressable>(inspector.Root, "Visible");
      Assert(moveX != null && moveY != null && moveRow != null && visible != null, "the column has 이동 → and ↓ in one row, and 보이기");
      Rect xRect = ScreenRectOf((RectTransform)moveX.transform), yRect = ScreenRectOf((RectTransform)moveY.transform),
        rowRect = ScreenRectOf(moveRow);
      Assert(Mathf.Abs(xRect.center.y - yRect.center.y) < 1 && xRect.xMax <= yRect.xMin + .5f
        && rowRect.Contains(xRect.center) && rowRect.Contains(yRect.center),
        "→ and ↓ stand side by side in the 이동 row: " + xRect + " / " + yRect);
      Assert(place.MoveXButton.Chips.Value.Length == 1 && place.VisibleButton.Chips.Value.Length == 1,
        "each shows what it holds: no move, shown");

      // Rows past the dock scroll, with the list's cue.
      ScrollRect rows = ByName<ScrollRect>(inspector.Root, "Inspector rows");
      float shownHeight = ((RectTransform)rows.transform).rect.height;
      Assert(rows != null && shownHeight <= inspector.Bottom - inspector.Top + 1, "the column keeps above the dock: " + shownHeight);
      if (rows.content.rect.height > shownHeight + 1)
      {
        rows.verticalNormalizedPosition = 0;
        Settle();
        Assert(InsideScreen(ScreenRectOf((RectTransform)visible.transform))
          && ScreenRectOf((RectTransform)visible.transform).yMin >= ScreenRectOf((RectTransform)rows.transform).yMin - 1,
          "scrolled to its end, the last row shows");
      }
      SaveFrame(camera, texture, canvases, name + "-fields-scroll");
      rows.verticalNormalizedPosition = 1;
      Settle();

      // 이동 → typed on the keypad.
      Press(moveX);
      Settle();
      DockProbe dock = DockOf(text);
      Assert(dock.Vm.Line.Name == Strings.EditorParts.Place.MoveX && dock.Vm.Method.Value == DockMethod.Keypad && place.MoveXButton.Edge.Value.Literal.a > 0,
        "→ opens in the dock as a number, its part lit: " + dock.Vm.Line.Name);
      foreach (string key in new[] { "Key 3", "Key 0" })
        Press(DockKey(dock, key));
      Settle();
      Assert(place.MoveX.Read().TryNumber(null, out double typed, out _) && typed == 30,
        "the keypad types the move: " + place.MoveX.Read().Serialize());
      Finish(text);

      // 보이기 set to 거짓 with its two keys.
      Press(visible);
      Settle();
      Assert(dock.Vm.Line.Name == Strings.EditorParts.Place.Visible && dock.Vm.Method.Value == DockMethod.Switch,
        "보이기 opens with the true and false keys: " + dock.Vm.Method.Value);
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Switch false"));
      Settle();
      Assert(place.Visible.Read().Count == 1 && !place.Visible.Read()[0].Bool, "false is picked");
      Finish(text);
      Settle();
      // Scrolled to its end, both rows show what they hold now.
      rows.verticalNormalizedPosition = 0;
      Settle();
      Assert(place.MoveXButton.Chips.Value.Length == 1 && place.VisibleButton.Chips.Value.Length == 1, "the rows show the move and 거짓");
      SaveFrame(camera, texture, canvases, name + "-fields-move-visible");
      rows.verticalNormalizedPosition = 1;
      Settle();

      // Done saves them: the text is drawn 30 units right of its place, and faint on the editor's canvas.
      Rect before = accuracy.Bounds;
      PressEditorButton(text, "Text editor done");
      Settle();
      Rect after = accuracy.Bounds;
      float expected = 30 * Element.Domain.Layout.OverlayLayoutPosition.ScreenScale(Screen.width, Screen.height);
      Assert(!text.IsOpen && accuracy.Settings.MoveX == 30 && !accuracy.Settings.Visible && !accuracy.Shown,
        "Done saves the move and the visibility: " + accuracy.Settings.MoveX + " / " + accuracy.Settings.Visible);
      Assert(Mathf.Abs(after.x - before.x - expected) < 2 && Mathf.Abs(after.y - before.y) < 1,
        "it is drawn moved right on top of its place: " + before + " → " + after);
      CanvasGroup fade = accuracy.Rect.GetComponent<CanvasGroup>();
      Assert(fade != null && Mathf.Abs(fade.alpha - Element.Presentation.Overlay.Elements.OverlayElementTarget.HiddenFaint) < .01f,
        "hidden, it is faint on the editor's canvas, still there to pick");

      // The place saved is without the move: committing again keeps the move on top.
      accuracy.CommitLayout(false, initialize: true);
      accuracy.Apply();
      Settle();
      Assert(Mathf.Abs(accuracy.Bounds.x - after.x) < 1, "the place doesn't take the move in: " + accuracy.Bounds + " / " + after);

      // Back as it was, for what comes after.
      accuracy.SetFields(
        new OverlayVariable(OverlayPiece.NumberPiece(0)),
        new OverlayVariable(OverlayPiece.NumberPiece(0)),
        new OverlayVariable(OverlayPiece.BoolPiece(true))
      );
      Settle();
      Assert(accuracy.Shown && Mathf.Abs(accuracy.Bounds.x - before.x) < 1 && (fade == null || fade.alpha > .99f),
        "put back, it is shown at its place again");

      // The shape editor has the same fields; its longer column scrolls too.
      ShapeOverlayElement shape = host.LayoutTargets.OfType<ShapeOverlayElement>().First();
      Select(editor, IndexOf(editor, shape));
      PressEdit(editor);
      ShapeEditorScreen shapes = (ShapeEditorScreen)Kind<ShapeKind>(editor).Editor;
      Settle();
      InspectorPanel shapeColumn = EditorInspector(shapes);
      Assert(ByName<Pressable>(shapeColumn.Root, "Move x") != null && ByName<Pressable>(shapeColumn.Root, "Visible") != null,
        "the shape editor has 이동 and 보이기 too");
      ScrollRect shapeRows = ByName<ScrollRect>(shapeColumn.Root, "Inspector rows");
      Assert(((RectTransform)shapeRows.transform).rect.height <= shapeColumn.Bottom - shapeColumn.Top + 1,
        "the shape column keeps above the dock");
      PressEditorButton(shapes, "Shape editor cancel");
      Settle();
    }
  }
}
