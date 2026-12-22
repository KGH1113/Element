using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Layout;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Localization;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Elements;
using Element.Presentation.Overlay.Mods;
using ElementUI;
using UnityEngine;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.Overlay.KeyViewer;

internal sealed class ViewerOverlayElement : OverlayElementTarget
{
  // A viewer that draws nothing, with no key or count shown, keeps this size: a box in the editor to pick and move.
  private static readonly Vector2 EmptySize = new(240, 80);

  private readonly OverlayCanvasHost _host;
  private KeyViewerTab _tab;
  private KeyViewerNoteSettings _notes;
  private float _padding;
  private KeyViewerPlay _play;
  private KeyViewerDrawing _drawing;
  private ViewerDrawingCover _cover;
  private bool _preview;
  private int _advanced = -1;
  private Vector2 _size;
  private ModBodyPanel _placeholder;
  private string _placeholderLine;
  private int _language;

  public ViewerOverlayElement(Transform parent, OverlayCanvasHost host)
    : base(parent, "Key viewer")
  {
    _host = host;
    _host.ViewerCounts.Reset += Restart;
  }

  public override string Label => _tab != null ? NameOf(_tab) : L("키뷰어", "Key viewer");
  public string TabId => _tab?.Id;
  public float ReferenceScale => KeyViewerScale.Valid(Settings?.KeyViewer?.ReferenceScale ?? 0);

  public static string NameOf(KeyViewerTab tab) =>
    string.IsNullOrWhiteSpace(tab.Name) ? L("키뷰어", "Key viewer") : tab.Name;

  protected override IOverlayNumberSource FieldValues => _preview ? _host.Values.WithSamples : _host.Values;

  protected override bool TryGetLocalContent(out Rect local)
  {
    local = Rect.rect;
    return true;
  }

  protected override void ResetPose()
  {
    SetPose(Rect, Vector2.zero, Vector2.zero, Vector2.zero, _size);
    float scale = ReferenceScale;
    Rect.localScale = new Vector3(scale, scale, 1);
  }

  public override void SetPreview(bool preview)
  {
    base.SetPreview(preview);
    _preview = preview;
    ShowPlaceholder();
  }

  private void Restart()
  {
    _tab = null;
    if (Settings != null)
      Apply();
  }

  protected override void ApplyContent()
  {
    var viewers = _host.ViewerSettings?.Invoke();
    var tab = KeyViewerLayout.Resolve(viewers, Settings.KeyViewer);
    if (!Enabled || tab == null)
    {
      Stop();
      _tab = null;
      _size = EmptySize;
      ShowPlaceholder();
      return;
    }
    var notes = tab.NotesOr(viewers.Notes);
    if (_tab != null && _tab.SameAs(tab) && _notes.SameAs(notes) && _padding == viewers.Padding)
      return;
    Stop();
    _tab = tab.Clone();
    _notes = notes.Clone();
    _padding = viewers.Padding;
    _play = _host.ViewerCounts.Create(_tab, _notes);
    _drawing = new KeyViewerDrawing(Rect, _host.Fonts, _host.Images, _host.ViewerRainShader)
    {
      Axes = _host.ViewerAxes,
    };
    _drawing.Show(_tab, _notes, _padding);
    _size = Shows(_tab) ? _drawing.Size : EmptySize;
    _host.ViewerInput.Add(_play);
    _drawing.Tick(_play);
    _advanced = -1;
    ShowPlaceholder();
    CoverChanged();
  }

  private static bool Shows(KeyViewerTab tab)
  {
    foreach (KeyViewerKey key in tab.Keys)
      if (key != null && !key.Hidden)
        return true;
    foreach (KeyViewerStat stat in tab.Stats)
      if (stat != null && !stat.Hidden)
        return true;
    return false;
  }

  // In the editor only: a viewer that draws nothing shows a labeled box, so it can still be found.
  private void ShowPlaceholder()
  {
    _language = Locale.Version;
    string line =
      !_preview || !Enabled || Settings == null ? null
      : _tab == null ? L("키뷰어 없음", "No key viewer")
      : Shows(_tab) ? null
      : L(Label + " · 키 없음", Label + " · No keys");
    if (line == null)
    {
      _placeholderLine = null;
      _placeholder?.Clear();
      return;
    }
    _placeholder ??= new ModBodyPanel(Rect, "Placeholder", _host.Fonts);
    _placeholder.SetFonts(_host.Fonts);
    if (line == _placeholderLine && _placeholder.Shown)
      return;
    _placeholderLine = line;
    _placeholder.Show(() => Placeholder(line));
  }

  private static View Placeholder(string line) =>
    UI.Text(line)
      .Font(ElementUI.Font.Body.Sized(24))
      .Foreground(new Color(1, 1, 1, .6f))
      .TextAlignment(TextAlign.Center)
      .LineLimit(1)
      .Frame(maxWidth: EmptySize.x - 24)
      .Frame(width: EmptySize.x, height: EmptySize.y)
      .Background(new Color(1, 1, 1, .08f), 10);

  public override void Refresh(OverlayValueMask changes, bool settle)
  {
    // The box's words; a viewer with no tab has nothing else to redraw.
    if (_preview && _language != Locale.Version)
      ShowPlaceholder();
    if (!Enabled || _play == null)
      return;
    FollowGrowth(changes, FieldValues);
    FollowFields(changes);
    // Use the same frame and timestamp as the pump that supplied the edges.
    Tick(_host.Clock.Frame, _host.Clock.Now);
  }

  internal void Tick(int frame, double now)
  {
    if (_advanced == frame)
      return;
    _advanced = frame;
    _play.Advance(now);
    _drawing.Tick(_play);
  }

  public override int CoverVersion => base.CoverVersion + (_drawing?.CoverVersion ?? 0);

  public override bool TryGetCoverBounds(out LayoutBounds screenTopLeft)
  {
    screenTopLeft = default;
    if (!OnScreen || _drawing == null)
      return false;
    _cover ??= new ViewerDrawingCover();
    return _cover.Bounds(_drawing, base.CoverVersion, out screenTopLeft);
  }

  public override void Rasterize(ViewerCoverRuns runs)
  {
    if (TryGetCoverBounds(out _))
      _cover.CopyTo(runs);
  }

  private void Stop()
  {
    _drawing?.Dispose();
    _drawing = null;
    _cover = null;
    if (_play != null)
    {
      _host.ViewerInput.Remove(_play);
      _host.ViewerCounts.Release(_play);
    }
    _play = null;
  }

  public override void Dispose()
  {
    _host.ViewerCounts.Reset -= Restart;
    _placeholder?.Dispose();
    Stop();
    base.Dispose();
  }
}
