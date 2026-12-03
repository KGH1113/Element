using System;
using System.Collections.Generic;

namespace Element.Configuration.Overlay;

[Serializable]
[CopiedInPlace]
public sealed class OverlayLayoutSettings
{
  public string Id = string.Empty;

  // One of OverlayElementKinds. Settings saved before 1.1 name a built-in
  // overlay here (or leave it empty); loading converts those to text.
  public string TemplateId = string.Empty;

  // Field initialization also supplies the migration default for older XML saves.
  public bool Enabled = true;
  public bool Customized;
  public float CenterX = 0.5f;
  public float CenterY = 0.5f;
  public float Scale = 1f;

  // Version zero retains the legacy normalized center and scale interpretation.
  // Only a completed explicit edit writes the anchored format; loading or fitting
  // a viewport must not migrate the persisted placement.
  public int LayoutVersion;
  public Anchor9 Anchor = Anchor9.Center;
  public float OffsetX;
  public float OffsetY;
  public OverlayGrowth GrowFrom = OverlayGrowth.Auto;

  // The grow point as a variable, when it is worked out (a condition giving
  // points); empty while it is the plain point above, which then also keeps
  // the point last worked out.
  public string GrowFromFormula = string.Empty;

  // 이동: how far the element is moved from where it is placed, right and
  // down, in 1080p pixels, on top of the dragged position (dragging, the
  // arrows and lining up move only the place). Each is worked out when its
  // formula is set (a range over progress slides it); empty keeps the plain
  // number.
  public float MoveX;
  public float MoveY;
  public string MoveXFormula = string.Empty;
  public string MoveYFormula = string.Empty;

  // 보이기: whether the element is drawn, or worked out from values when its
  // formula is set. Never Enabled, which means the element was deleted.
  public bool Visible = true;
  public string VisibleFormula = string.Empty;

  // 잔상: how long what the element draws each frame stays where it was drawn,
  // in seconds; 0 for none. Worked out when its formula is set.
  public float Afterimage;
  public string AfterimageFormula = string.Empty;

  // The element's storages: values it keeps, changed by their own conditions.
  public List<OverlayStorageSettings> Storages = new();

  // A text converted from a built-in overlay sits where that overlay did until
  // it is moved. Empty for elements added in the editor.
  public string DefaultPlacement = string.Empty;

  // The combo's title and number were one element. Both halves keep the old
  // placement here until they are fitted together on their first layout.
  public string PendingGroup = string.Empty;

  // The group this element is in, or empty. The list's order is the drawing
  // order, back to front; a group's elements sit next to each other in it.
  public string Group = string.Empty;

  // The group's name as typed, kept on each of its elements; empty for a
  // built-in group, which is named in the player's language.
  public string GroupName = string.Empty;

  public OverlayTextSettings Text;
  public OverlayShapeSettings Shape;

  // Set for an element another mod draws (OverlayElementKinds.IsMod).
  public OverlayModSettings Mod;

  public OverlayLayoutSettings Clone()
  {
    OverlayLayoutSettings copy = new();
    copy.CopyFrom(this);
    return copy;
  }

  public void CopyFrom(OverlayLayoutSettings source)
  {
    Id = source.Id;
    TemplateId = source.TemplateId;
    Enabled = source.Enabled;
    CopyPlacementFrom(source);
    DefaultPlacement = source.DefaultPlacement;
    PendingGroup = source.PendingGroup;
    Group = source.Group;
    GroupName = source.GroupName;
    CopyFieldsFrom(source);
    Text = source.Text?.Clone();
    Shape = source.Shape?.Clone();
    Mod = source.Mod?.Clone();
    Storages = CopyStorages(source.Storages);
  }

  public static List<OverlayStorageSettings> CopyStorages(List<OverlayStorageSettings> storages)
  {
    List<OverlayStorageSettings> copy = new();
    if (storages != null)
      foreach (OverlayStorageSettings storage in storages)
        if (storage != null)
          copy.Add(storage.Clone());
    return copy;
  }

  private static bool SameStorages(List<OverlayStorageSettings> a, List<OverlayStorageSettings> b)
  {
    int count = a?.Count ?? 0;
    if (count != (b?.Count ?? 0))
      return false;
    for (int i = 0; i < count; i++)
      if (!(a[i]?.SameAs(b[i]) ?? b[i] == null))
        return false;
    return true;
  }

  public void CopyPlacementFrom(OverlayLayoutSettings source)
  {
    Customized = source.Customized;
    CenterX = source.CenterX;
    CenterY = source.CenterY;
    Scale = source.Scale;
    LayoutVersion = source.LayoutVersion;
    Anchor = source.Anchor;
    OffsetX = source.OffsetX;
    OffsetY = source.OffsetY;
    GrowFrom = source.GrowFrom;
    GrowFromFormula = source.GrowFromFormula;
  }

  /// <summary>Takes <paramref name="source"/>'s 이동, 보이기 and 잔상.</summary>
  public void CopyFieldsFrom(OverlayLayoutSettings source)
  {
    Afterimage = source.Afterimage;
    AfterimageFormula = source.AfterimageFormula ?? string.Empty;
    MoveX = source.MoveX;
    MoveY = source.MoveY;
    MoveXFormula = source.MoveXFormula ?? string.Empty;
    MoveYFormula = source.MoveYFormula ?? string.Empty;
    Visible = source.Visible;
    VisibleFormula = source.VisibleFormula ?? string.Empty;
  }

  public bool SameAs(OverlayLayoutSettings other) =>
    other != null
    && Id == other.Id
    && TemplateId == other.TemplateId
    && Enabled == other.Enabled
    && Customized == other.Customized
    && CenterX == other.CenterX
    && CenterY == other.CenterY
    && Scale == other.Scale
    && LayoutVersion == other.LayoutVersion
    && Anchor == other.Anchor
    && OffsetX == other.OffsetX
    && OffsetY == other.OffsetY
    && GrowFrom == other.GrowFrom
    && (GrowFromFormula ?? string.Empty) == (other.GrowFromFormula ?? string.Empty)
    && MoveX == other.MoveX
    && MoveY == other.MoveY
    && (MoveXFormula ?? string.Empty) == (other.MoveXFormula ?? string.Empty)
    && (MoveYFormula ?? string.Empty) == (other.MoveYFormula ?? string.Empty)
    && Visible == other.Visible
    && (VisibleFormula ?? string.Empty) == (other.VisibleFormula ?? string.Empty)
    && Afterimage == other.Afterimage
    && (AfterimageFormula ?? string.Empty) == (other.AfterimageFormula ?? string.Empty)
    && SameStorages(Storages, other.Storages)
    && DefaultPlacement == other.DefaultPlacement
    && PendingGroup == other.PendingGroup
    && Group == other.Group
    && GroupName == other.GroupName
    && (Text?.SameAs(other.Text) ?? other.Text == null)
    && (Shape?.SameAs(other.Shape) ?? other.Shape == null)
    && (Mod?.SameAs(other.Mod) ?? other.Mod == null);
}
