using System;
using System.Collections.Generic;
using Element.Application.Layout;
using Element.Application.Mods;
using Element.Configuration.Overlay;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.AddMenu;
using Element.Presentation.OverlayEditor.Canvas.ElementBar;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using ElementKit;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Kinds;

/// <summary>
/// Elements other mods add through ElementKit: listed beside the add menu's
/// More row with the mod they come from, with the toolbar the mod writes
/// (Element's parts in it) and, when the mod writes one, their own editing screen.
/// </summary>
internal sealed class ModKind : ContentElementKind<ModOverlayElement>
{
  private const float MenuWidth = 240;
  private const float GrowWidth = 312;
  private const int MenuRows = 6;
  private readonly ListMenu _menu;
  private readonly ListMenu _grow = new("Grow from points", GrowWidth, UiPalette.Popover);
  private readonly ModToolPopover _tool = new();
  private readonly PopoverStack _stack;
  private readonly Func<RectTransform> _bar;
  private readonly List<AddMenuRow> _rows = new();
  private ModToolbarParts _parts;
  private ModOverlayElement _growing;
  private ModBarViewModel _toolBar;
  private GrowPickerViewModel _points;

  public ModKind(ICanvasContext context, ICanvasActions canvas, PopoverStack stack, Func<RectTransform> bar)
    : base(context, canvas)
  {
    _menu = new ListMenu("Mod element menu", MenuWidth, UiPalette.Menu);
    context.AddMenu.AddSubmenu(_menu);
    _stack = stack;
    _bar = bar;
    stack.Add(_grow);
    stack.Add(_tool);
    _grow.Hidden = () =>
    {
      _growing = null;
      _points = null;
    };
  }

  public override string Label(IOverlayLayoutTarget target) => ((ModOverlayElement)target).Label;

  // Which mod it comes from: what tells it apart from Element's own.
  public override string KindName(IOverlayLayoutTarget target)
  {
    string mod = OverlayElementKinds.ModOf(target.TemplateId);
    return string.IsNullOrEmpty(mod) ? L("다른 모드", "Another mod") : mod;
  }

  public override string EditCaption => L("요소 편집", "Edit element");

  public override bool SizedInEditor(IOverlayLayoutTarget target) =>
    ((ModOverlayElement)target).Class?.Info.Scales != true;

  // Its Edit button is a part of its own toolbar, wherever the mod put it.
  public override bool EditsFromToolbar(IOverlayLayoutTarget target) => false;

  // Without its mod nothing says whether it has a screen: opening says what is missing.
  protected override bool Editable(ModOverlayElement target) => target.Class?.HasEditor != false;

  /// <summary>
  /// The toolbar the mod writes, with Element's parts bound to this element;
  /// Grip and Edit when it writes none but has an editing screen; none otherwise.
  /// </summary>
  public override ElementBarContent Bar(IOverlayLayoutTarget target)
  {
    ModOverlayElement element = (ModOverlayElement)target;
    ElementClass type = element.Class;
    if (type == null || element.ToolbarOwner == null || (!type.HasToolbar && !type.HasEditor))
      return null;
    CanvasSession session = Context.Session;
    // Pickers on the bar: their edits are the bar's, a frame's work for a recording shortcut or an open font list.
    ModPickerContext pickers = new(() => session.Host.Fonts, session.ReduceMotion());
    ModBarViewModel bar = new(element, session, Actions, this, pickers);
    pickers.Edits = bar.Edited;
    // The parts stay this bar's while it shows: a branch the mod's toolbar shows later makes its parts then.
    ModToolbarParts parts = new(bar, pickers);
    _parts = parts;
    EditorParts.Host = parts;
    // What the mod says from its toolbar shows on the status line.
    OverlayElement owner = element.ToolbarOwner;
    Action<string, bool> notice = (message, warning) =>
    {
      if (warning)
        Context.Status.ShowError(message);
      else
        Context.Status.ShowNote(message);
    };
    owner.Noticed = notice;
    void Release()
    {
      if (EditorParts.Host == parts)
        EditorParts.Host = null;
      if (_parts == parts)
        _parts = null;
      if (owner.Noticed == notice)
        owner.Noticed = null;
    }
    ElementUI.View controls = null;
    if (type.HasToolbar)
    {
      controls = element.Toolbar(out ElementUI.ViewModel model);
      bar.Hold(model);
    }
    controls ??= type.HasEditor ? EditorParts.Bar(EditorParts.Grip(), EditorParts.EditButton()) : null;
    if (controls == null)
    {
      Release();
      bar.Dispose();
      return null;
    }
    // Controls take Element's toolbar look (a mod's own ControlStyle inside wins); pickers open over the bar.
    ElementUI.View shown = controls
      .ControlStyle(new ModBarStyle())
      .Environment(ModToolOpener.Key, new BarTools(this, bar));
    return new ElementBarContent(bar, shown, filled: false, Release);
  }

  /// <summary>Where the pickers of one bar open their tools.</summary>
  private sealed class BarTools : IModToolOpener
  {
    private readonly ModKind _kind;
    private readonly ModBarViewModel _bar;

    public BarTools(ModKind kind, ModBarViewModel bar)
    {
      _kind = kind;
      _bar = bar;
    }

    public void Open(string title, Func<ModCommandsViewModel, ElementUI.View> tool, float width, ToolHeight height) =>
      _kind.OpenTool(_bar, title, tool, width, height);
  }

  // A picker's tool over the bar; pressing the same picker again closes it.
  private void OpenTool(
    ModBarViewModel bar,
    string title,
    Func<ModCommandsViewModel, ElementUI.View> tool,
    float width,
    ToolHeight height
  )
  {
    if (_tool.Visible && _toolBar == bar && _tool.Title == title)
    {
      _tool.Hide();
      return;
    }
    _stack.CloseAll();
    CanvasSession session = Context.Session;
    _tool.Resized = () => PlaceAbove(_tool.Root, _tool.Size.x, _tool.Size.y);
    _tool.Open(session.Root.transform, session.NewBackend(), title, tool, width, height, bar.Edited, bar.Editing);
    _toolBar = bar;
    _stack.Opened(_tool);
    PlaceAbove(_tool.Root, _tool.Size.x, _tool.Size.y);
  }

  /// <summary>The nine points above the bar for <paramref name="element"/>, or closes them.</summary>
  internal void ToggleGrow(ModOverlayElement element)
  {
    if (_grow.Visible)
    {
      _grow.Hide();
      return;
    }
    _stack.CloseAll();
    _points = new GrowPickerViewModel(growth => PickGrowth(element, growth));
    _points.Show(element.Settings.GrowFrom, element.GrowPoint);
    _grow.Open(Context.Session.Root.transform, Context.Session.NewBackend(), new GrowPopoverView(_points), _points);
    _growing = element;
    _stack.Opened(_grow);
    PlaceGrow();
  }

  private void PickGrowth(ModOverlayElement element, OverlayGrowth growth)
  {
    if (element.Settings == null || element.Settings.GrowFrom == growth)
      return;
    element.SetGrowFrom(growth);
    Context.Session.Commit();
    Actions.UpdateFrames();
    _points?.Show(growth, element.GrowPoint);
    PlaceGrow();
  }

  /// <summary>Above the element toolbar, as the key viewer's list opens.</summary>
  internal void PlaceGrow()
  {
    if (_grow.Visible)
      PlaceAbove(_grow.Root, GrowWidth, _grow.Height);
  }

  private void PlaceAbove(RectTransform root, float width, float height)
  {
    if (root == null || _bar() == null || width <= 0 || height <= 0)
      return;
    CanvasSession session = Context.Session;
    Rect bar = PopoverPlacement.ScreenRect(_bar());
    float scale = Mathf.Min(session.ToolbarScale, (session.ViewHeight - 16) / height);
    Rect bounds = PopoverPlacement.Above(
      bar,
      bar.center.x - width * scale / 2,
      width * scale,
      height * scale,
      8,
      session.ViewWidth,
      session.ViewHeight
    );
    PopoverPlacement.PlaceScaled(root, bounds, width, height);
  }

  /// <summary>The points and a picker's tool close with the toolbar they opened from.</summary>
  internal void CloseGrow(ModBarViewModel bar)
  {
    _grow.Hide();
    if (_toolBar == bar)
    {
      _tool.Hide();
      _toolBar = null;
    }
  }

  /// <summary>Once a frame while the toolbar shows: the points stay above the bar, and close when another element is selected.</summary>
  internal void SyncGrow(ModOverlayElement element, ModBarViewModel bar)
  {
    if (_tool.Visible && _toolBar == bar)
    {
      _tool.Sync();
      PlaceAbove(_tool.Root, _tool.Size.x, _tool.Size.y);
    }
    if (!_grow.Visible)
      return;
    if (_growing != element)
    {
      _grow.Hide();
      return;
    }
    PlaceGrow();
  }

  private int Offered
  {
    get
    {
      ModElements types = Context.Session.Host.ModElements;
      if (types == null)
        return 0;
      types.Refresh();
      return types.Offered.Count;
    }
  }

  // A row once a mod offers an element.
  public override bool HasRow => Offered > 0;

  public override AddMenuRow Row()
  {
    int offered = Offered;
    return new AddMenuRow(
      UiIconKind.Extension,
      L("기타", "More"),
      L(
        "다른 모드가 추가한 요소 " + offered + "개",
        offered == 1 ? "1 element from other mods" : offered + " elements from other mods"
      ),
      true,
      ToggleMenu
    );
  }

  // Each type with the mod it comes from, beside the More row.
  private void ToggleMenu()
  {
    if (_menu.Visible)
    {
      _menu.Hide();
      return;
    }
    ModElements types = Context.Session.Host.ModElements;
    if (types == null)
      return;
    types.Refresh();
    IReadOnlyList<ElementClass> offered = types.Offered;
    _rows.Clear();
    for (int i = 0; i < offered.Count && i < MenuRows; i++)
    {
      ElementClass type = offered[i];
      _rows.Add(
        new AddMenuRow(
          UiIconKind.Extension,
          L(type.Info.KoreanName, type.Info.EnglishName),
          type.ModId,
          true,
          () => Add(type),
          "Add " + type.FullKey
        )
      );
    }
    Context.AddMenu.OpenSubmenu(_menu, _rows.ToArray());
  }

  // Placed in the middle; with an editing screen it opens right away, as a shape's does.
  internal void Add(ElementClass type)
  {
    Context.AddMenu.Close();
    ModOverlayElement element = (ModOverlayElement)Context.Session.Host.Add(ModElementKind.NewSettings(type));
    if (element == null)
      return;
    element.SetPreview(true);
    if (!type.HasEditor)
    {
      Actions.PlaceNew(element, true);
      return;
    }
    Actions.PlaceNew(element, false);
    // History records the element when its editor is done; cancelling removes it.
    Open(element, true);
  }

  protected override IContentEditor MakeEditor()
  {
    Canvas.CanvasSession session = Context.Session;
    return new ModEditorScreen(
      session.Root.transform,
      session.Font,
      session.ReduceMotion,
      () => session.Host.Fonts,
      (type, doing, exception) => session.Host.ModElements?.Failed(type, doing, exception)
    );
  }

  // Its mod is missing, off or failing: say which and what to do.
  protected override void Refused(ModOverlayElement element) => Context.Status.ShowError(element.Unavailable);

  protected override void Closed(ModOverlayElement element, bool isNew, bool committed) =>
    KeepOrDrop(element, element.Settings, isNew, committed);

  public override void Dispose()
  {
    _grow.Hide();
    _tool.Hide();
    if (_parts != null && EditorParts.Host == _parts)
      EditorParts.Host = null;
    base.Dispose();
  }
}
