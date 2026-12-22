using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Configuration.Overlay;
using Element.Domain.KeyViewer;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Images;
using Element.Presentation.Overlay.Shape;
using Element.Presentation.Localization;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.Parts.Dock;
using Element.Presentation.OverlayEditor.Parts.Property;
using Element.Presentation.OverlayEditor.ShapeEditor;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;

namespace Element.Editor
{
  // Images: Add Element → Image opens the shape editor on the picture list; a
  // picture sets the box's shape; the fit and tint are fields of the fill; a
  // condition gives images; the key viewers behind leave out only the pixels
  // the image draws.
  public static partial class SettingsPreview
  {
    private static string _images,
      _imageSources;

    /// <summary>The Images folder the checks start from (a star), and a wide picture the add tile brings in.</summary>
    private static void PrepareImages()
    {
      _images = Path.Combine(_output, "Images");
      _imageSources = Path.Combine(_output, "ImageSources");
      foreach (string folder in new[] { _images, _imageSources })
      {
        if (Directory.Exists(folder))
          Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
      }
      File.WriteAllBytes(Path.Combine(_images, "Star.png"), StarPicture(256));
      File.WriteAllBytes(Path.Combine(_imageSources, "Ribbon.png"), RibbonPicture(384, 160));
    }

    private static void UseImages(OverlayCanvasHost host)
    {
      foreach (string file in Directory.GetFiles(_images))
        if (Path.GetFileName(file) != "Star.png")
          File.Delete(file);
      host.Images.Immediate = true;
      host.Images.Use(
        new Element.Infrastructure.Storage.OverlayImageFolder(
          _images,
          new PreviewFontPicker(Path.Combine(_imageSources, "Ribbon.png")),
          (action, exception) => Debug.LogException(exception)
        )
      );
    }

    private static void CheckImages(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name)
    {
      // An image is a shape whose fill is a picture: Image in the fill's list makes it one.
      Kind<ShapeKind>(editor).Add(OverlayShapeKind.Square);
      ShapeOverlayElement image = host.LayoutTargets.OfType<ShapeOverlayElement>().Last();
      ShapeEditorScreen images = (ShapeEditorScreen)Kind<ShapeKind>(editor).Editor;
      Assert(images != null && images.IsOpen && !image.IsImage, "a new square opens its editor");
      OverlayShapeSettings working = Field<OverlayShapeSettings>(images, "_shape");
      PressBar(images, ShapeColorsOf(images).FillButton);
      DockProbe dock = DockOf(images);
      Assert(dock.Owner == "color" && DockListed(dock, "Value make-image")
        && !ShapeColorsOf(images).Picker.Root.GetComponentsInChildren<Pressable>(false).Any(button => button.name == "Fill with image"),
        "the fill lists Image among its values; the picker has no button for it");
      Press(DockChip(dock, "Value make-image"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Images, "an image's input method is the picture list: " + dock.Vm.Method.Value);
      Pressable[] tiles = dock.MethodRoot.GetComponentsInChildren<Pressable>(false).ToArray();
      Assert(tiles.Any(tile => tile.name == "Image tab Image") && tiles.Any(tile => tile.name == "Image tab Style")
        && tiles.Any(tile => tile.name == "Image Star.png") && tiles.Any(tile => tile.name == "Upload images")
        && tiles.Any(tile => tile.name == "Open images folder") && !tiles.Any(tile => tile.name.StartsWith("Fit ")),
        "the Image tab holds the folder's line, an upload tile and the folder's picture; the style waits in its own tab: "
        + string.Join(",", tiles.Select(tile => tile.name)));
      Assert(dock.MethodRoot.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text == "Mods/Element/Images"),
        "the folder's line says where uploads go");
      SaveFrame(camera, texture, canvases, name + "-image-library");

      // A picture: it fills the box as it is; the box stays.
      Press(tiles.Single(tile => tile.name == "Image Star.png"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(working.Fill.Image == "Star.png" && string.IsNullOrEmpty(working.Fill.Formula),
        "picking a picture makes it the fill's own: " + working.Fill.Image + " / " + working.Fill.Formula);
      float scale = Mathf.Max(.01f, image.EffectiveScale);
      Assert(Mathf.Abs(working.Width * scale - 160) < 1, "the box keeps its size: " + working.Width);
      CheckEditorTopLine(images, "Shape editor", Strings.ShapeEditor.Title.Shape);
      Assert(dock.ResultText.Contains("Star.png") && dock.FormulaText.Contains("Star.png"), "the picture is called by its file's name: " + dock.ResultText);
      SaveFrame(camera, texture, canvases, name + "-image-picked");

      // The add tile brings in a file, and it is picked.
      Settle();
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(tile => tile.name == "Upload images"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(File.Exists(Path.Combine(_images, "Ribbon.png")) && working.Fill.Image == "Ribbon.png",
        "an added file lands in the Images folder and is picked: " + working.Fill.Image);
      Assert(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Any(tile => tile.name == "Image Ribbon.png"),
        "the list shows the added picture");
      SaveFrame(camera, texture, canvases, name + "-image-added");

      // The Style tab: fit, flips, ratio and tint, each named.
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Image tab Style"));
      Settle();
      Pressable[] style = dock.MethodRoot.GetComponentsInChildren<Pressable>(false).ToArray();
      Assert(style.Count(key => key.name.StartsWith("Fit ")) == 3 && style.Any(key => key.name == "Flip across")
        && style.Any(key => key.name == "Flip down") && style.Any(key => key.name == "Keep ratio") && style.Any(key => key.name == "Image tint"),
        "the Style tab holds the three fits, the two flips, keeping the ratio and the tint: " + string.Join(",", style.Select(key => key.name)));
      Press(style.Single(key => key.name == "Fit Fill"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(working.Fill.ImageFit == OverlayImageFit.Fill && dock.Vm.Method.Value == DockMethod.Images,
        "a fit key sets the fit, and the tab stays");
      SaveFrame(camera, texture, canvases, name + "-image-fit");

      // A flip is a field like any: it opens in the dock as true or false, and Esc comes back to the image.
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Flip across"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Switch && dock.Vm.Line.Whose.Contains(Strings.Common.Image)
        && dock.Vm.Line.Name.Contains(Strings.ShapeEditor.Image.FlipHorizontal) && DockListed(dock, "Value make-condition"),
        "the flip opens as a true-or-false field of the image, which takes conditions: " + dock.Vm.Method.Value + " / " + dock.Vm.Line.Name);
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Switch true"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(working.Fill.ImageFlipX && !working.Fill.ImageFlipY, "true mirrors the picture");
      SaveFrame(camera, texture, canvases, name + "-image-flip");
      images.Escape();
      Settle();
      Call(images, "Render");
      Settle();
      Assert(dock.Vm.Method.Value == DockMethod.Images && dock.Vm.Images.Tab.Value == Element.Presentation.OverlayEditor.Parts.Dock.Images.ImageTab.Style,
        "Esc comes back to the image, on the tab it was on");
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Keep ratio"));
      Settle();
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Switch true"));
      Settle();
      Call(images, "Render");
      Settle();
      OverlayImage ribbon = host.Images.Get("Ribbon.png");
      Assert(working.KeepRatio && Mathf.Abs(working.Height / working.Width - (float)ribbon.Height / ribbon.Width) < .01f,
        "keeping the ratio gives the box the picture's ratio: " + working.Width + "×" + working.Height);
      images.Escape();
      Settle();
      Call(images, "Render");
      Settle();


      // The tint key opens the tint's color in the same place; Esc comes back to the picture.
      Press(dock.MethodRoot.GetComponentsInChildren<Pressable>(false).Single(key => key.name == "Image tint"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(ShapeColorsOf(images).Picker.Visible && ShapeColorsOf(images).ForTint
        && dock.Vm.Line.Whose.Contains(Strings.Common.Image) && dock.Vm.Line.Name.Contains(Strings.ShapeEditor.Image.Tint),
        "the tint opens the color picker, the line saying it is the image's: " + dock.Vm.Line.Whose + " / " + dock.Vm.Line.Name);
      Press(DockChip(dock, "Value highlight-color"));
      Settle();
      Call(images, "Render");
      Settle();
      Assert(working.Fill.TintHighlight, "the highlight color tints the image");
      Assert(!DockListed(dock, "Value make-gradient") && !DockListed(dock, "Value make-image"),
        "a tint is one color: a gradient and an image are dimmed for it");
      SaveFrame(camera, texture, canvases, name + "-image-tint");
      images.Escape();
      Settle();
      Call(images, "Render");
      Settle();
      Assert(!ShapeColorsOf(images).ForTint && dock.Vm.Method.Value == DockMethod.Images, "Esc goes back from the tint to the picture list");
      working.Fill.TintHighlight = false;

      // A condition gives images: past combo 100 the star, the ribbon otherwise.
      working.Fill.Formula = "if({combo};>=;100;img(\"Star.png\");img(\"Ribbon.png\"))";
      Call(images, "Render");
      Settle();
      Assert(dock.FormulaText.Length > 0, "the fill's condition is on the line: " + dock.FormulaText);
      SaveFrame(camera, texture, canvases, name + "-image-condition");
      ShapeColorsOf(images).Picker.Hide();
      working.Fill.Formula = string.Empty;

      // Turned a little and done.
      working.Rotation = 12;
      Call(images, "Render");
      Settle();
      SaveFrame(camera, texture, canvases, name + "-image-rotated");
      images.Close(true, true);
      Settle();
      Assert(image.Enabled && image.IsImage && image.Shape.Fill.Image == "Ribbon.png", "Done keeps the image");
      Assert(Kind<ImageKind>(editor).KindName(image) == Strings.Common.Image && image.Label == "Ribbon.png",
        "a shape filled with a picture is an image, called by its file's name: " + image.Label);
      SaveFrame(camera, texture, canvases, name + "-image-canvas");

      // Key viewers behind it leave out only where it draws: its transparent corners stay theirs.
      CheckImageCover(image);
      CheckLateImage();
    }

    // A picture read after the shape first drew (as the game reads them, in
    // the background) reaches the renderer: the shape doesn't stay white.
    private static void CheckLateImage()
    {
      GameObject root = new("Late image", typeof(RectTransform), typeof(Canvas));
      GameObject shapeObject = new("Late image shape", typeof(RectTransform));
      shapeObject.transform.SetParent(root.transform, false);
      ShapeGraphic graphic = shapeObject.AddComponent<ShapeGraphic>();
      ((RectTransform)shapeObject.transform).sizeDelta = new Vector2(100, 100);
      OverlayShapeSettings shape = Element.Domain.Overlay.Shape.OverlayShapeGeometry.Create();
      shape.Width = shape.Height = 100;
      OverlayImage picture = new("Late.png");
      graphic.SetShape(shape, Color.white, Color.clear, null, null, picture, OverlayImageFit.Fit, false, false);
      Canvas.ForceUpdateCanvases();
      Texture2D red = new(4, 4);
      typeof(OverlayImage).GetProperty("Texture").SetValue(picture, red);
      typeof(OverlayImage).GetProperty("Width").SetValue(picture, 2);
      typeof(OverlayImage).GetProperty("Height").SetValue(picture, 2);
      typeof(OverlayImage).GetProperty("Status").SetValue(picture, OverlayImageStatus.Ready);
      graphic.SetShape(shape, Color.white, Color.clear, null, null, picture, OverlayImageFit.Fit, false, false);
      Canvas.ForceUpdateCanvases();
      Assert(Field<Texture>(graphic, "_rendered") == red, "a picture read after the first draw is handed to the renderer");
      Object.DestroyImmediate(root);
      Object.DestroyImmediate(red);
    }

    private static void CheckImageCover(ShapeOverlayElement image)
    {
      image.Shape.Rotation = 0;
      image.Shape.Fill.Image = "Star.png";
      image.Shape.Fill.ImageFit = OverlayImageFit.Stretch;
      image.Apply();
      image.Redraw();
      Canvas.ForceUpdateCanvases();
      Assert(image.TryGetCoverBounds(out var bounds), "an image covers what is behind it");
      ViewerCoverRuns runs = new();
      int left = Mathf.FloorToInt(bounds.X), top = Mathf.FloorToInt(bounds.Y);
      int right = Mathf.CeilToInt(bounds.X + bounds.Width), bottom = Mathf.CeilToInt(bounds.Y + bounds.Height);
      runs.Reset(left, top, right, bottom);
      image.Rasterize(runs);
      int covered = 0;
      bool middle = false, corner = false;
      int middleRow = (top + bottom) / 2, middleColumn = (left + right) / 2;
      for (int i = 0; i < runs.Count; i++)
      {
        runs.Run(i, out int row, out int start, out int end);
        covered += end - start;
        if (row == middleRow && start <= middleColumn && middleColumn < end)
          middle = true;
        if (row == top + 1 && start <= left + 1 && left + 1 < end)
          corner = true;
      }
      int box = (right - left) * (bottom - top);
      Assert(covered > 0 && covered < box * .8f && middle && !corner,
        "the viewer behind leaves out the star, not its clear corners: " + covered + " of " + box + ", middle " + middle + ", corner " + corner);
    }

    // ---- Pictures for the checks ----

    // A gold star on nothing, its edges smooth.
    private static byte[] StarPicture(int size)
    {
      Texture2D picture = new(size, size, TextureFormat.RGBA32, false);
      Vector2 center = new(size * .5f, size * .5f);
      List<Vector2> points = new();
      for (int i = 0; i < 10; i++)
      {
        float angle = Mathf.PI / 2 + i * Mathf.PI / 5;
        float radius = i % 2 == 0 ? size * .46f : size * .2f;
        points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
      }
      Paint(picture, (x, y) => Coverage(x, y, point => Inside(points, point)), new Color32(246, 186, 46, 255));
      byte[] png = picture.EncodeToPNG();
      Object.DestroyImmediate(picture);
      return png;
    }

    // A wide blue ribbon with rounded ends, on nothing.
    private static byte[] RibbonPicture(int width, int height)
    {
      Texture2D picture = new(width, height, TextureFormat.RGBA32, false);
      float radius = height * .32f;
      Rect body = new(width * .08f, height * .18f, width * .84f, height * .64f);
      Paint(
        picture,
        (x, y) => Coverage(x, y, point =>
        {
          float dx = Mathf.Max(body.xMin + radius - point.x, 0, point.x - (body.xMax - radius));
          float dy = Mathf.Max(body.yMin + radius - point.y, 0, point.y - (body.yMax - radius));
          return dx * dx + dy * dy <= radius * radius;
        }),
        new Color32(74, 140, 240, 255)
      );
      byte[] png = picture.EncodeToPNG();
      Object.DestroyImmediate(picture);
      return png;
    }

    private static void Paint(Texture2D picture, System.Func<int, int, float> coverage, Color32 color)
    {
      Color32[] pixels = new Color32[picture.width * picture.height];
      for (int y = 0; y < picture.height; y++)
      for (int x = 0; x < picture.width; x++)
      {
        float alpha = coverage(x, y);
        // Clear pixels hold black, as many files do: the edges must not turn dark when drawn smaller.
        pixels[y * picture.width + x] = alpha > 0 ? new Color32(color.r, color.g, color.b, (byte)(alpha * 255)) : new Color32(0, 0, 0, 0);
      }
      picture.SetPixels32(pixels);
      picture.Apply();
    }

    // How much of pixel (x, y) is inside, from four by four samples.
    private static float Coverage(int x, int y, System.Func<Vector2, bool> inside)
    {
      int hits = 0;
      for (int sy = 0; sy < 4; sy++)
      for (int sx = 0; sx < 4; sx++)
        if (inside(new Vector2(x + (sx + .5f) / 4, y + (sy + .5f) / 4)))
          hits++;
      return hits / 16f;
    }

    private static bool Inside(List<Vector2> polygon, Vector2 point)
    {
      bool inside = false;
      for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        if ((polygon[i].y > point.y) != (polygon[j].y > point.y)
          && point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
          inside = !inside;
      return inside;
    }
  }
}
