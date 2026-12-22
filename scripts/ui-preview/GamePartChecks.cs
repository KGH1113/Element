using System.Collections.Generic;
using Element.Presentation.Localization;
using System.Linq;
using Element.Application.Layout;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Hud;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.Layers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Editor
{
  // The game's own HUD pieces in the layout editor: listed under the game's
  // card in the order panel, picked and moved like elements but never scaled,
  // hidden with the eye in Delete's place, never deleted, each step undoable.
  public static partial class SettingsPreview
  {
    private static void CheckGameParts(
      OverlayEditorScreen editor,
      OverlayCanvasHost host,
      TMP_FontAsset font,
      Camera camera,
      RenderTexture texture,
      Canvas[] canvases,
      string name
    )
    {
      PreviewGameHud hud = new(host.Root.transform, font);
      host.GameHud = hud;
      host.ConfigureLayouts(host.LayoutSettings);
      Call(editor, "RebuildFrames");
      host.SetLayoutPreview(true);
      CanvasSelection selection = Selection(editor);
      ICanvasActions canvas = editor;
      List<OverlayLayoutSettings> layouts = host.LayoutSettings;
      OverlayLayoutSettings label = layouts.Single(l => l.Id == GameParts.BuildLabel);
      selection.Clear();

      canvas.Layers();
      Call(editor, "UpdateFrames");
      Settle();
      LayersPanel panel = Field<LayersPanel>(editor, "_layersPanel");
      LayersViewModel layers = panel.ViewModel;
      Assert(
        layers.Rows.All(row => !GameParts.All.Contains(row.Id)),
        "the game's pieces are not among the element cards"
      );
      Assert(layers.GameRows.Length == 0 && layers.GameWhat == Strings.Canvas.Layers.GamePieces(2), "the game's card says how many pieces it has, closed");
      layers.ToggleGame();
      Call(editor, "UpdateFrames");
      Settle();
      LayerRowViewModel[] rows = layers.GameRows;
      Assert(
        rows.Length == 2
          && rows[0].Name == Strings.Elements.Game.BuildLabel
          && rows[1].Name == Strings.Elements.Game.ErrorMeter
          && rows.All(row => row.What == Strings.Elements.Game.Kind && row.Game),
        "opened, the game's card lists its pieces on this screen, each named"
      );
      Assert(layers.DragOf(rows[0]) == null, "a piece's card carries nothing: it stays behind the elements");
      RectTransform card = ByName<RectTransform>(panel.Root, rows[1].Key);
      Assert(
        card != null && card.GetComponentsInChildren<Transform>(true).Any(child => child.name.StartsWith("Copy:")),
        "a piece's card shows the piece as the game draws it"
      );
      host.TickLayoutPreview();
      Transform standIns = host.Root.transform.Find("Game parts");
      Assert(
        standIns != null && standIns.GetComponentsInChildren<Transform>(true).Any(child => child.name == "Copy: " + GameParts.ErrorMeter && child.gameObject.activeSelf),
        "a piece the game isn't drawing now stands where it would be, as a faint copy"
      );

      // Picked: the toolbar has no scale and no Edit; Delete's place hides it.
      layers.Pick(rows[0], false);
      Call(editor, "UpdateFrames");
      Settle();
      IOverlayLayoutTarget piece = selection.Primary;
      Assert(piece is GamePartTarget && piece.Id == GameParts.BuildLabel, "a piece's card picks the piece");
      Assert(
        ToolbarModel(editor).Hides.Value && !ToolbarModel(editor).PiecesHidden.Value && !ToolbarModel(editor).Scalable.Value,
        "with a piece picked, the toolbar hides instead of deleting, and doesn't scale"
      );
      SaveFrame(camera, texture, canvases, name + "-game-parts");

      // Moved like an element; its size stays the game's.
      Rect before = piece.Bounds;
      Rect asked = new(before.x - 240, before.y + 90, before.width * 2, before.height * 2);
      piece.SetBounds(asked);
      piece.CommitLayout(true);
      Session(editor).Commit();
      Rect after = piece.Bounds;
      Assert(
        Mathf.Abs(after.width - before.width) < .5f
          && Mathf.Abs(after.center.x - asked.center.x) < 1
          && Mathf.Abs(after.center.y - asked.center.y) < 1,
        "a piece moves where it is put, keeping its size: " + before + " -> " + after
      );
      Assert(label.Customized && label.OffsetX < 0 && label.OffsetY > 0, "its move is kept in its entry, down positive");

      // Hidden with the eye, never deleted; faint in the editor.
      canvas.ToggleHidden();
      Call(editor, "UpdateFrames");
      Settle();
      Assert(!label.Visible && label.Enabled && hud.Opacity(GameParts.BuildLabel) < 1 && hud.Opacity(GameParts.BuildLabel) > 0,
        "the eye hides the piece: faint while editing");
      Assert(ToolbarModel(editor).PiecesHidden.Value && layers.GameRows[0].Hidden, "the eye and the card say it is hidden");
      SaveFrame(camera, texture, canvases, name + "-game-parts-hidden");
      canvas.Delete();
      Assert(label.Visible && label.Enabled && selection.Primary == piece, "Delete on a piece shows it again rather than deleting it");

      // Each was one step.
      canvas.Undo();
      Assert(!label.Visible, "undo hides it again");
      canvas.Undo();
      Assert(label.Visible && label.Customized, "undo shows it, still moved");
      canvas.Undo();
      Assert(!label.Customized && label.OffsetX == 0 && label.OffsetY == 0, "undo puts it back where the game has it");
      canvas.Redo();
      Assert(label.Customized, "redo moves it again");
      canvas.ResetSelected();
      Assert(!label.Customized && label.OffsetX == 0 && Mathf.Abs(piece.Bounds.x - before.x) < 1, "reset puts it back where the game has it");

      // Order steps and groups leave it.
      string order = string.Join(",", layouts.Select(l => l.Id));
      Assert(
        !Field<CanvasLayers>(editor, "_layers").Arrange(true, false)
          && string.Join(",", layouts.Select(l => l.Id)) == order,
        "a piece takes no step in the order"
      );

      // Gone again for the checks that follow.
      selection.Clear();
      layers.ToggleGame();
      canvas.Layers();
      host.SetLayoutPreview(true);
      host.GameHud = null;
      host.ConfigureLayouts(host.LayoutSettings);
      Call(editor, "RebuildFrames");
      hud.Dispose();
      Call(editor, "UpdateFrames");
      Settle();
    }

    // Two pieces of a pretend game: its build label, drawn at the top right,
    // and its hit error meter, not drawn now, at the bottom.
    private sealed class PreviewGameHud : IGameHud
    {
      private readonly Dictionary<string, (RectTransform Rect, CanvasGroup Fade, Vector2 Home, bool Drawn)> _pieces = new();
      private readonly GameObject _root;

      public PreviewGameHud(Transform parent, TMP_FontAsset font)
      {
        _root = new GameObject("Fixture game HUD", typeof(RectTransform));
        RectTransform root = (RectTransform)_root.transform;
        root.SetParent(parent, false);
        root.SetAsFirstSibling();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        GameObject words = new("Build label", typeof(RectTransform), typeof(CanvasGroup));
        TextMeshProUGUI text = words.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = "Alpha Build";
        text.fontSize = 34;
        text.alignment = TextAlignmentOptions.TopRight;
        Add(GameParts.BuildLabel, words, root, new Vector2(1, 1), new Vector2(-13, -8), new Vector2(240, 44), true);
        GameObject meter = new("Error meter", typeof(RectTransform), typeof(CanvasGroup));
        meter.AddComponent<Image>().color = new Color(.36f, .8f, .39f);
        Add(GameParts.ErrorMeter, meter, root, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(330, 22), false);
      }

      private void Add(string id, GameObject made, RectTransform root, Vector2 anchor, Vector2 home, Vector2 size, bool drawn)
      {
        RectTransform rect = (RectTransform)made.transform;
        rect.SetParent(root, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = home;
        made.GetComponent<Graphic>().enabled = drawn;
        _pieces[id] = (rect, made.GetComponent<CanvasGroup>(), home, drawn);
      }

      public int Version => 0;

      public bool Has(string piece) => _pieces.ContainsKey(piece);

      public bool TryGetBounds(string piece, out Rect bounds)
      {
        bounds = default;
        if (!_pieces.TryGetValue(piece, out var item))
          return false;
        Vector3[] corners = new Vector3[4];
        item.Rect.GetWorldCorners(corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
        bounds = new Rect(min.x, Screen.height - max.y, max.x - min.x, max.y - min.y);
        return true;
      }

      public bool Drawn(string piece) => _pieces.TryGetValue(piece, out var item) && item.Drawn && item.Fade.alpha > 0;

      public float PixelsPerUnit(string piece) => _pieces.TryGetValue(piece, out var item) ? item.Rect.parent.lossyScale.x : 1;

      public float Opacity(string piece) => _pieces[piece].Fade.alpha;

      public void Place(string piece, Vector2 offset, float opacity)
      {
        if (!_pieces.TryGetValue(piece, out var item))
          return;
        item.Rect.anchoredPosition = item.Home + new Vector2(offset.x, -offset.y);
        item.Fade.alpha = opacity;
      }

      public RectTransform Copy(string piece, Transform parent, out Rect screen)
      {
        screen = default;
        if (!_pieces.TryGetValue(piece, out var item))
          return null;
        Vector3[] corners = new Vector3[4];
        item.Rect.GetWorldCorners(corners);
        screen = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        GameObject copy = Object.Instantiate(item.Rect.gameObject, parent, false);
        copy.name = "Copy: " + piece;
        copy.GetComponent<Graphic>().enabled = true;
        copy.GetComponent<CanvasGroup>().alpha = 1;
        RectTransform rect = (RectTransform)copy.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        return rect;
      }

      public void Release() { }

      public void Dispose() => Object.DestroyImmediate(_root);
    }
  }
}
