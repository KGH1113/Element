using System;
using System.Collections.Generic;
using Element.Configuration.KeyViewer;
using Element.Presentation.Overlay.KeyViewer;
using ElementUI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

internal sealed class ViewerGalleryViewModel : ViewModel
{
  public const float ListPadding = 8;

  /// <summary>One layout's row, and the gap between rows.</summary>
  public const float RowHeight = 52,
    RowGap = 2;

  /// <summary>The fixed footer under the list (its line included).</summary>
  public const float FootHeight = 53;

  /// <summary>No more rows than this show at once; the rest scroll.</summary>
  public const int MaxRows = 6;

  public readonly List<KeyViewerTab> Tabs;
  public readonly IReadOnlyList<State<string>> Names;
  public readonly KeyViewerTab Current;

  /// <summary>How tall the scrolling list is: all its rows, up to <see cref="MaxRows"/>, and never more than the room there is.</summary>
  public readonly float ListHeight;
  public readonly Action<KeyViewerTab> Choose,
    More;
  public readonly Action Add,
    Import;
  public readonly State<string> Editing = new("");
  public readonly State<string> Actions = new("");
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
    Names = tabs.ConvertAll(t => new State<string>(ViewerOverlayElement.NameOf(t)));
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
    Name = ViewerOverlayElement.NameOf(tab);
    Editing.Value = tab.Id;
  }

  public void End(bool cancelled)
  {
    if (Editing.Value == "")
      return;
    int index = Tabs.FindIndex(t => t.Id == Editing.Value);
    Editing.Value = "";
    if (cancelled || index < 0)
      return;
    var tab = Tabs[index];
    // An unnamed viewer's field starts with the words shown for it; leaving them does not make them its name.
    if (Name != ViewerOverlayElement.NameOf(tab))
      _rename(tab, Name);
    // The row stays mounted while its inline editor is visible.
    Names[index].Value = ViewerOverlayElement.NameOf(tab);
  }
}
