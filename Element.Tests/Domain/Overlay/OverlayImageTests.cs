using System.Collections.Generic;
using Element.Configuration.Overlay;
using Element.Domain.Overlay.Images;
using Element.Domain.Overlay.Variables;
using Element.Tests.Support;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Overlay;

internal static class OverlayImageTests
{
  [Suite("overlay images: pieces, types, fitting, file heads, pixels and the images layouts use")]
  public static void Run()
  {
    AnImageIsSavedByItsNameAndReadBack();
    AnImageOnlyFillsAShape();
    AConditionGivesImagesOrColors();
    EachFitPlacesThePicture();
    ANewImageTakesThePicturesSizeWithinBounds();
    FileHeadsGiveTheSize();
    HugePicturesAreTurnedAway();
    ClearPixelsTakeTheirNeighboursColor();
    TheRingIsClearAndLevelsWeighByAlpha();
    TheMaskKeepsTheMostOpaquePixel();
    LayoutsNameTheirImages();
    ImageSettingsCopyAndCompare();
  }

  private static void AnImageIsSavedByItsNameAndReadBack()
  {
    OverlayVariable image = new(OverlayPiece.ImagePiece("Gold \"S\".png"));
    string saved = image.Serialize();
    Check(saved == "img(\"Gold \\\"S\\\".png\")", "an image is saved as img(\"name\"), quotes kept: " + saved);
    OverlayVariable read = OverlayVariable.Parse(saved);
    Check(
      read.Count == 1 && read[0].Kind == OverlayPieceKind.Image && read[0].Text == "Gold \"S\".png",
      "and reads back whole"
    );
    OverlayVariable condition = OverlayVariable.Parse("if({combo};>=;100;img(\"Gold.png\");img(\"Silver.png\"))");
    Check(
      condition.Count == 1
        && condition[0].Slots[Element.Domain.Overlay.Functions.OverlayFunctions.Then][0].Text == "Gold.png"
        && condition[0].Slots[Element.Domain.Overlay.Functions.OverlayFunctions.Otherwise][0].Text == "Silver.png",
      "a condition's answers can be images"
    );
    Check(OverlayVariable.Parse("img(\"\")")[0].Text == "", "an image yet to be picked reads as one with no name");
  }

  private static void AnImageOnlyFillsAShape()
  {
    OverlayVariable image = new(OverlayPiece.ImagePiece("Gold.png"));
    Check(OverlayVariableTypes.Check(image, OverlayValueType.Paint) == null, "a fill takes an image");
    Check(
      OverlayVariableTypes.Check(image, OverlayValueType.Color)?.Kind == OverlayTypeProblemKind.WrongType,
      "a text color doesn't"
    );
    Check(
      OverlayVariableTypes.Check(image, OverlayValueType.Any)?.Kind == OverlayTypeProblemKind.WrongType,
      "a text's content doesn't"
    );
    Check(
      OverlayVariableTypes.Check(image, OverlayValueType.Number)?.Kind == OverlayTypeProblemKind.WrongType,
      "a number doesn't"
    );
    Check(
      OverlayVariableTypes.Check(new OverlayVariable(OverlayPiece.ColorPiece("#FF0000")), OverlayValueType.Paint)
        == null,
      "a fill still takes a color"
    );
    Check(
      OverlayVariableTypes.Check(new OverlayVariable(OverlayPiece.ImagePiece("")), OverlayValueType.Paint)?.Kind
        == OverlayTypeProblemKind.Empty,
      "an image not picked yet can't be finished"
    );
  }

  private static void AConditionGivesImagesOrColors()
  {
    OverlayVariable mixed = OverlayVariable.Parse("if({combo};>=;100;img(\"Gold.png\");#FFFFFF)");
    Check(
      OverlayVariableTypes.Check(mixed, OverlayValueType.Paint) == null,
      "a fill's condition may give an image or a color"
    );
    Check(
      OverlayVariableTypes.Check(mixed, OverlayValueType.Color) != null,
      "a text color's condition can't give an image"
    );
    OverlayVariable holds = OverlayVariable.Parse("if(1;>=;0;img(\"Gold.png\");#FFFFFF)");
    Check(
      holds.TryPaint(null, out OverlayPiece given) && given.Kind == OverlayPieceKind.Image && given.Text == "Gold.png",
      "while it holds, the condition gives its image"
    );
    OverlayVariable otherwise = OverlayVariable.Parse("if(0;>=;1;img(\"Gold.png\");#FFFFFF)");
    Check(otherwise.TryPaint(null, out given) && given.Kind == OverlayPieceKind.Color, "otherwise its color");
    Check(!holds.TryColor(null, out _), "an image is no color");
  }

  private static void EachFitPlacesThePicture()
  {
    // A wide picture in a square box.
    OverlayImageFitting.Frame(
      OverlayImageFit.Fit,
      100,
      100,
      200,
      100,
      out float x,
      out float y,
      out float w,
      out float h
    );
    Check(
      Near(w, 100, .01f) && Near(h, 50, .01f) && Near(x, 0, .01f) && Near(y, 25, .01f),
      "Fit shows all of it, centered"
    );
    OverlayImageFitting.Frame(OverlayImageFit.Fill, 100, 100, 200, 100, out x, out y, out w, out h);
    Check(
      Near(w, 200, .01f) && Near(h, 100, .01f) && Near(x, -50, .01f) && Near(y, 0, .01f),
      "Fill covers the box, centered"
    );
    OverlayImageFitting.Frame(OverlayImageFit.Stretch, 100, 100, 200, 100, out x, out y, out w, out h);
    Check(w == 100 && h == 100 && x == 0 && y == 0, "Stretch takes the box");
  }

  private static void ANewImageTakesThePicturesSizeWithinBounds()
  {
    OverlayImageFitting.StartSize(256, 128, 320, out float w, out float h);
    Check(w == 256 && h == 128, "a small picture keeps its size");
    OverlayImageFitting.StartSize(1600, 800, 320, out w, out h);
    Check(w == 320 && h == 160, "a large one is brought down, its ratio kept");
  }

  private static void FileHeadsGiveTheSize()
  {
    byte[] png = new byte[32];
    byte[] signature =
    {
      0x89,
      (byte)'P',
      (byte)'N',
      (byte)'G',
      13,
      10,
      26,
      10,
      0,
      0,
      0,
      13,
      (byte)'I',
      (byte)'H',
      (byte)'D',
      (byte)'R',
    };
    signature.CopyTo(png, 0);
    png[18] = 0x01;
    png[19] = 0x2C; // 300 wide
    png[22] = 0x00;
    png[23] = 0xC8; // 200 tall
    Check(
      OverlayImageFiles.TryReadSize(png, png.Length, out int width, out int height) && width == 300 && height == 200,
      "a PNG's size comes from its header: " + width + "×" + height
    );
    // SOI, an APP0 segment of 16 bytes, then a baseline frame header.
    List<byte> jpeg = new() { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
    jpeg.AddRange(new byte[14]);
    jpeg.AddRange(new byte[] { 0xFF, 0xC0, 0x00, 0x11, 0x08, 0x01, 0xE0, 0x02, 0x80, 0x03 });
    jpeg.AddRange(new byte[16]);
    Check(
      OverlayImageFiles.TryReadSize(jpeg.ToArray(), jpeg.Count, out width, out height) && width == 640 && height == 480,
      "a JPEG's size comes from its frame header: " + width + "×" + height
    );
    Check(
      !OverlayImageFiles.TryReadSize(new byte[] { 0x47, 0x49, 0x46, 0x38 }, 4, out _, out _),
      "a GIF is no picture this reads"
    );
    Check(
      OverlayImageFiles.IsImageName("a.PNG")
        && OverlayImageFiles.IsImageName("b.jpeg")
        && !OverlayImageFiles.IsImageName("c.gif"),
      "PNG and JPEG names count"
    );
  }

  private static void HugePicturesAreTurnedAway()
  {
    Check(OverlayImageFiles.Fits(4096, 4096), "a 4096 square picture is read");
    Check(!OverlayImageFiles.Fits(10000, 100), "one too wide is not");
    Check(!OverlayImageFiles.Fits(6000, 6000), "one with too many pixels is not");
  }

  private static void ClearPixelsTakeTheirNeighboursColor()
  {
    // A red pixel in the middle of clear black ones.
    OverlayImagePixels image = new(3, 3);
    image.Rgba[4 * 4] = 255;
    image.Rgba[4 * 4 + 3] = 255;
    OverlayImageProcessing.Bleed(image);
    Check(image.Rgba[0] == 255 && image.Rgba[3] == 0, "a clear pixel beside red takes red, and stays clear");
    Check(image.Rgba[4 * 4 + 3] == 255, "the visible pixel is untouched");
  }

  private static void TheRingIsClearAndLevelsWeighByAlpha()
  {
    OverlayImagePixels image = new(2, 2);
    for (int i = 0; i < 4; i++)
    {
      image.Rgba[i * 4] = 200;
      image.Rgba[i * 4 + 3] = 255;
    }
    OverlayImagePixels padded = OverlayImageProcessing.Pad(image);
    Check(padded.Width == 4 && padded.Height == 4, "a ring of one pixel goes around it");
    Check(
      padded.AlphaAt(0, 0) == 0 && padded.AlphaAt(3, 3) == 0 && padded.AlphaAt(1, 1) == 255,
      "the ring is clear, the picture as it was"
    );
    Check(padded.Rgba[0] == 200, "the ring carries the edge's color, so filtering adds no fringe");

    // Half: an opaque white pixel beside clear black ones stays white, only fainter.
    OverlayImagePixels mixed = new(2, 2);
    mixed.Rgba[0] = mixed.Rgba[1] = mixed.Rgba[2] = mixed.Rgba[3] = 255;
    OverlayImagePixels half = OverlayImageProcessing.Half(mixed);
    Check(
      half.Rgba[0] == 255 && half.Rgba[3] == 64,
      "a smaller level keeps the color and averages the alpha: " + half.Rgba[0] + "/" + half.Rgba[3]
    );

    OverlayImagePrepared prepared = OverlayImageProcessing.Prepare(new OverlayImagePixels(5, 3));
    OverlayImagePixels last = prepared.Levels[prepared.Levels.Count - 1];
    Check(
      last.Width == 1 && last.Height == 1 && prepared.Levels[0].Width == 7,
      "levels go down to one pixel from the ringed picture"
    );
  }

  private static void TheMaskKeepsTheMostOpaquePixel()
  {
    OverlayImagePixels image = new(4, 4);
    image.Rgba[(1 * 4 + 1) * 4 + 3] = 200;
    OverlayImageMask mask = OverlayImageProcessing.Mask(image, 2);
    Check(
      mask.Width == 2 && mask.Height == 2 && mask.Alpha[0] == 200 && mask.Alpha[3] == 0,
      "each cell keeps its most opaque pixel"
    );
    Check(
      mask.At(.1f, .1f) == 200 && mask.At(.9f, .9f) == 0 && mask.At(-.1f, .5f) == 0,
      "and is read across the picture, nothing outside it"
    );
  }

  private static void LayoutsNameTheirImages()
  {
    OverlayLayoutSettings own = new() { Shape = new OverlayShapeSettings() };
    own.Shape.Fill = OverlayColorSettings.Custom("#FFFFFF");
    own.Shape.Fill.Image = "Gold.png";
    OverlayLayoutSettings cases = new() { Shape = new OverlayShapeSettings() };
    cases.Shape.Fill.Formula = "if({combo};>=;100;img(\"Gold.png\");img(\"Silver.png\"))";
    OverlayLayoutSettings plain = new() { Shape = new OverlayShapeSettings() };
    HashSet<string> names = new();
    OverlayImageUse.Collect(new[] { own, cases, plain, new OverlayLayoutSettings() }, names);
    Check(names.SetEquals(new[] { "Gold.png", "Silver.png" }), "the layouts name the images they can show, once each");
    Check(
      OverlayImageUse.Holds(own.Shape.Fill) && OverlayImageUse.Holds(cases.Shape.Fill),
      "fills with images are images"
    );
    Check(!OverlayImageUse.Holds(plain.Shape.Fill), "a color is not");
    OverlayColorSettings waiting = OverlayColorSettings.Custom("#FFFFFF");
    waiting.Formula = "img(\"\")";
    Check(OverlayImageUse.Holds(waiting), "an image yet to be picked is an image");

    OverlayImageUse.Rename(new[] { own, cases }, "Gold.png", "Gold (2).png");
    Check(
      own.Shape.Fill.Image == "Gold (2).png"
        && cases.Shape.Fill.Formula.Contains("img(\"Gold (2).png\")")
        && cases.Shape.Fill.Formula.Contains("img(\"Silver.png\")"),
      "renaming follows into conditions: " + cases.Shape.Fill.Formula
    );
  }

  private static void ImageSettingsCopyAndCompare()
  {
    OverlayColorSettings fill = OverlayColorSettings.Custom("#FFFFFF");
    fill.Image = "Gold.png";
    fill.ImageFit = OverlayImageFit.Fill;
    fill.TintHighlight = true;
    OverlayColorSettings copy = fill.Clone();
    Check(
      copy.SameAs(fill) && copy.Image == "Gold.png" && copy.ImageFit == OverlayImageFit.Fill && copy.TintHighlight,
      "an image fill copies whole"
    );
    copy.ImageFit = OverlayImageFit.Stretch;
    Check(!copy.SameAs(fill), "a different fit is a change");
    copy = fill.Clone();
    copy.TintHex = "#FF0000";
    Check(copy.SameAs(fill), "the tint's hex counts for nothing while the tint follows the highlight");
    copy.TintHighlight = false;
    Check(!copy.SameAs(fill), "a different tint is a change");
    copy = fill.Clone();
    copy.ImageFlipX = true;
    Check(!copy.SameAs(fill) && copy.Clone().ImageFlipX, "a flipped picture is a change, and copies");

    OverlayShapeSettings shape = new()
    {
      Rotation = 30,
      RotationFormula = "{combo}",
      KeepRatio = true,
    };
    OverlayShapeSettings shapeCopy = shape.Clone();
    Check(shapeCopy.SameAs(shape) && shapeCopy.Rotation == 30 && shapeCopy.KeepRatio, "a turned shape copies whole");
    shapeCopy.KeepRatio = false;
    Check(!shapeCopy.SameAs(shape), "letting go of the ratio is a change");
  }
}
