using System.IO;
using System.Text;
using System.Xml.Serialization;
using Element.Configuration;
using Element.Configuration.Overlay;
using Element.Domain.Layout;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Tests.Domain.Overlay;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Domain.Layout;

/// <summary>
/// An element's 이동 and 보이기: kept plain or as formulas, saved and read
/// back (old settings read as unmoved and shown), scaled to the screen as
/// places are, and worked out from values.
/// </summary>
internal static class LayoutFieldsTests
{
  internal static void Run()
  {
    PlainAndWorkedOutAreKept();
    OldSettingsReadUnmovedAndShown();
    MovesScaleAsPlacesDo();
    ValuesMoveAndHide();
  }

  private static void PlainAndWorkedOutAreKept()
  {
    OverlayLayoutSettings settings = new();
    OverlayElementFields.Store(
      settings,
      new OverlayVariable(OverlayPiece.NumberPiece(24)),
      OverlayVariable.Parse("map({progress-current};0;100;-40;0)"),
      new OverlayVariable(OverlayPiece.BoolPiece(false))
    );
    Check(
      settings.MoveX == 24 && settings.MoveXFormula == "" && settings.MoveYFormula == "map({progress-current};0;100;-40;0)",
      "a number typed by hand is kept as the number, a function as its formula"
    );
    Check(!settings.Visible && settings.VisibleFormula == "", "a plain 거짓 is kept as itself");
    OverlayElementFields.Store(settings, null, null, OverlayVariable.Parse("if(all({miss}=0);true;false)"));
    Check(
      settings.MoveX == 0 && settings.MoveY == 0 && settings.VisibleFormula == "if(all({miss}=0);true;false)",
      "emptied moves are none; a condition is kept as its formula"
    );
    OverlayLayoutSettings copy = settings.Clone();
    Check(copy.SameAs(settings) && copy.VisibleFormula == settings.VisibleFormula, "a copy keeps them");
    copy.MoveX = 3;
    Check(!copy.SameAs(settings), "a move counts as a change to the element");

    using MemoryStream file = new();
    using (StreamWriter writer = new(file, new UTF8Encoding(false), 1024, true))
      new XmlSerializer(typeof(OverlayLayoutSettings)).Serialize(writer, settings);
    file.Position = 0;
    OverlayLayoutSettings loaded = SettingsXml.Read<OverlayLayoutSettings>(file);
    Check(loaded.SameAs(settings), "they are saved and read back");
  }

  private static void OldSettingsReadUnmovedAndShown()
  {
    const string old =
      "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<OverlayLayoutSettings><Id>text:a</Id><TemplateId>text</TemplateId></OverlayLayoutSettings>";
    using MemoryStream file = new(Encoding.UTF8.GetBytes(old));
    OverlayLayoutSettings loaded = SettingsXml.Read<OverlayLayoutSettings>(file);
    Check(
      loaded.MoveX == 0 && loaded.MoveY == 0 && loaded.Visible && loaded.MoveXFormula == "" && loaded.VisibleFormula == "",
      "settings saved before read as not moved and shown"
    );
    OverlayElementFields fields = new();
    fields.Read(loaded, null);
    Check(fields.MoveX == 0 && fields.MoveY == 0 && fields.Shown && fields.Mask.IsEmpty, "and read nothing live");
  }

  private static void MovesScaleAsPlacesDo()
  {
    (float x, float y) = OverlayElementFields.InViewport(30, 20, 1920, 1080);
    Equal(30, x, .001f, "at 1080p a move is in canvas units as typed");
    Equal(-20, y, .001f, "down is minus up");
    (float bigX, float bigY) = OverlayElementFields.InViewport(30, 20, 3840, 2160);
    Equal(60, bigX, .001f, "at 4K it is twice as far, as places are");
    Equal(-40, bigY, .001f, "both ways");
  }

  private static void ValuesMoveAndHide()
  {
    OverlayLayoutSettings settings = new()
    {
      MoveXFormula = "map({progress-current};0;100;0;300)",
      VisibleFormula = "if(all({miss}=0);true;false)",
    };
    OverlayFixtures.Numbers values = new() { [OverlayValueId.ProgressCurrent] = 50, [OverlayValueId.Miss] = 0 };
    OverlayElementFields fields = new();
    fields.Read(settings, values);
    Check(fields.MoveX == 150 && fields.Shown, "halfway slides it half the way; no miss shows it");
    Check(
      fields.Mask.Overlaps(OverlayValueMask.Of(OverlayValueId.ProgressCurrent))
        && fields.Mask.Overlaps(OverlayValueMask.Of(OverlayValueId.Miss))
        && !fields.Mask.Overlaps(OverlayValueMask.Of(OverlayValueId.Combo)),
      "it follows only the values it reads"
    );
    values[OverlayValueId.Miss] = 1;
    Check(fields.WorkOut(values) && !fields.Shown, "a miss hides it");
    Check(!fields.WorkOut(values), "nothing new, nothing changes");
    values.Remove(OverlayValueId.Miss);
    values.Remove(OverlayValueId.ProgressCurrent);
    Check(fields.WorkOut(values) && fields.MoveX == 0, "with no data the move is none");
    Check(fields.MoveXVariable.Serialize() == settings.MoveXFormula, "it keeps the formula it works out");
  }
}
