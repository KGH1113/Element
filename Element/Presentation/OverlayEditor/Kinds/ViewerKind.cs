using System;
using Element.Application.Layout;
using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.KeyViewer;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Presentation.OverlayEditor.Canvas.AddMenu;
using Element.Presentation.OverlayEditor.Canvas.ElementBar;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.OverlayEditor.Kinds;

internal sealed class ViewerKind : IElementKind
{
  private readonly ICanvasContext _context;
  private readonly ICanvasActions _actions;
  private readonly PopoverStack _stack;
  private readonly Func<RectTransform> _bar;
  private readonly ListMenu _menu = new("Viewer chooser", 288, UiPalette.Menu);
  private CanvasSession Session => _context.Session;
  private KeyViewerSettings Viewers => Session.Preferences.KeyViewers;

  public ViewerKind(ICanvasContext context, ICanvasActions actions, PopoverStack stack, Func<RectTransform> bar)
  {
    _context = context;
    _actions = actions;
    _stack = stack;
    _bar = bar;
    stack.Add(_menu);
  }

  public bool Owns(IOverlayLayoutTarget target) => target is ViewerOverlayElement;

  public string Label(IOverlayLayoutTarget target) => ((ViewerOverlayElement)target).Label;

  public string KindName(IOverlayLayoutTarget target) => L("키뷰어", "Key viewer");

  public bool SizedInEditor(IOverlayLayoutTarget target) => false;

  public string EditCaption => null;

  public bool EditsFromToolbar(IOverlayLayoutTarget target) => false;

  public bool HasRow => true;
  public IViewerEditor ViewerEditor { get; set; }
  public IContentEditor Editor => ViewerEditor;

  public AddMenuRow Row() =>
    new(
      UiIconKind.KeyViewer,
      L("키뷰어", "Key viewer"),
      L("누른 키와 입력 속도를 보여 줘요", "Shows your keys and presses per second"),
      KeyViewerLayout.Resolve(Viewers, null) != null,
      Add,
      "Add Viewer"
    );

  private void Add()
  {
    _context.AddMenu.Close();
    var tab = KeyViewerLayout.Resolve(Viewers, null);
    if (tab == null)
      return;
    var element = Session.Host.Add(ViewerElementKind.NewSettings(tab, Session.Host.ViewerReferenceScale()));
    element.SetPreview(true);
    _actions.PlaceNew(element, true);
  }

  public bool Edit(IOverlayLayoutTarget target)
  {
    if (target is not ViewerOverlayElement element || !_actions.Settle())
      return false;
    if (ViewerEditor == null)
    {
      _context.Status.ShowError(L("키뷰어 편집기를 열 수 없어요.", "The key viewer editor is unavailable."));
      return false;
    }
    ViewerEditor.Open(
      element.TabId,
      chosen =>
      {
        if (chosen != null)
        {
          if (element.TabId != chosen.Id)
            element.Settings.KeyViewer = KeyViewerLayout.Select(chosen, element.ReferenceScale);
          Session.CommitViewer();
          _actions.RefreshLayouts();
        }
        _actions.UpdateFrames();
      }
    );
    _actions.UpdateFrames();
    return true;
  }

  public ElementBarContent Bar(IOverlayLayoutTarget target)
  {
    ViewerBarViewModel model = new(this, (ViewerOverlayElement)target);
    return new ElementBarContent(model, new ViewerBarView(model));
  }

  internal void Choose(ViewerOverlayElement target)
  {
    if (_menu.Visible)
    {
      _menu.Hide();
      return;
    }
    _stack.CloseAll();
    var model = new ViewerMenuViewModel(Viewers, target.TabId, tab => Pick(target, tab));
    _menu.Open(Session.Root.transform, Session.NewBackend(), new ViewerMenuView(model), model);
    _stack.Opened(_menu);
    PlaceMenu();
  }

  internal void PlaceMenu()
  {
    if (!_menu.Visible || _bar() == null)
      return;
    Rect bar = PopoverPlacement.ScreenRect(_bar());
    float scale = Mathf.Min(Session.ToolbarScale, (Session.ViewHeight - 16) / _menu.Height);
    Rect bounds = PopoverPlacement.Above(
      bar,
      bar.center.x - _menu.Width * scale / 2,
      _menu.Width * scale,
      _menu.Height * scale,
      8,
      Session.ViewWidth,
      Session.ViewHeight
    );
    PopoverPlacement.PlaceScaled(_menu.Root, bounds, _menu.Width, _menu.Height);
  }

  internal void Pick(ViewerOverlayElement target, KeyViewerTab tab)
  {
    _menu.Hide();
    if (target.TabId == tab.Id)
      return;
    target.Settings.KeyViewer = KeyViewerLayout.Select(tab, target.ReferenceScale);
    Session.Commit();
    _actions.RefreshLayouts();
    _actions.UpdateFrames();
  }

  internal void CloseMenu() => _menu.Hide();

  public void Dispose()
  {
    _menu.Hide();
    ViewerEditor?.Dispose();
  }
}
