using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using ElementUI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerGalleryViewModel : ViewModel
{
  /// <summary>How wide the popover is, and the room around its rows.</summary>
  public const float Width = 352,
    ListPadding = 8;

  /// <summary>One layout's row, and the gap between rows.</summary>
  public const float RowHeight = 52,
    RowGap = 2;

  /// <summary>The fixed footer under the list (its line included).</summary>
  public const float FootHeight = 53;

  /// <summary>No more rows than this show at once; the rest scroll.</summary>
  public const int MaxRows = 6;

  public readonly List<KeyViewerTab> Tabs;
  public readonly KeyViewerTab Current;

  /// <summary>How tall the scrolling list is: all its rows, up to <see cref="MaxRows"/>, and never more than the room there is.</summary>
  public readonly float ListHeight;
  public readonly Action<KeyViewerTab> Choose,
    More;
  public readonly Action Add,
    Import;
  public readonly State<string> Editing = new("");
  public string Name = "";
  private readonly Action<KeyViewerTab, string> _rename;

  public ViewerGalleryViewModel(
    List<KeyViewerTab> tabs,
    KeyViewerTab current,
    float listHeight,
    Action<KeyViewerTab> choose,
    Action<KeyViewerTab> more,
    Action add,
    Action<KeyViewerTab, string> rename,
    Action import
  )
  {
    Tabs = tabs;
    Current = current;
    ListHeight = listHeight;
    Choose = choose;
    More = more;
    Add = add;
    Import = import;
    _rename = rename;
  }

  /// <summary>Where row <paramref name="index"/> starts in the scrolled content.</summary>
  public static float RowTop(int index) => ListPadding + index * (RowHeight + RowGap);

  /// <summary>
  /// The list's height for <paramref name="count"/> rows with <paramref name="room"/> to spare for it:
  /// every row when they fit under <see cref="MaxRows"/> and the room, else as many whole rows
  /// as fit (at least one), so a long list scrolls and never runs off the view.
  /// </summary>
  public static float ListHeightFor(int count, float room)
  {
    int rows = Math.Max(1, Math.Min(count, MaxRows));
    float wanted = Content(rows);
    if (wanted <= room)
      return wanted;
    int fit = (int)Math.Floor((room - ListPadding * 2 + RowGap) / (RowHeight + RowGap));
    return Content(Math.Max(1, Math.Min(rows, fit)));
  }

  private static float Content(int rows) => ListPadding * 2 + rows * RowHeight + (rows - 1) * RowGap;

  public void Begin(KeyViewerTab tab)
  {
    Name = tab.Name;
    Editing.Value = tab.Id;
  }

  public void End(bool cancelled)
  {
    if (Editing.Value == "")
      return;
    KeyViewerTab tab = Tabs.Find(t => t.Id == Editing.Value);
    Editing.Value = "";
    if (!cancelled && tab != null)
      _rename(tab, Name);
  }
}
