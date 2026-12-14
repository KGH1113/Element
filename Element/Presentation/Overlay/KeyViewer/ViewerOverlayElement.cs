using Element.Configuration.KeyViewer;
using Element.Domain.KeyViewer;
using Element.Domain.Overlay.Values;
using Element.Domain.Overlay.Variables;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Elements;
using UnityEngine;
using UnityEngine.UI;
using static Element.Presentation.Ui.Theme.UiLocale;

namespace Element.Presentation.Overlay.KeyViewer;

internal sealed class ViewerOverlayElement : OverlayElementTarget
{
  private readonly OverlayCanvasHost _host;
  private KeyViewerTab _tab;
  private KeyViewerNoteSettings _notes;
  private float _padding;
  private KeyViewerPlay _play;
  private bool _preview;
  private int _advanced = -1;
  private Vector2 _size;
  private string _label;

  public ViewerOverlayElement(Transform parent, OverlayCanvasHost host)
    : base(parent, "Key viewer")
  {
    _host = host;
    _host.ViewerCounts.Reset += Restart;
    var sample = Rect.gameObject.AddComponent<Image>();
    sample.color = new Color(.28f, .21f, .14f, .55f);
    sample.raycastTarget = false;
  }

  public override string Label => _label ?? L("키뷰어", "Key viewer");
  public string TabId => _tab?.Id;

  public static string NameOf(KeyViewerTab tab) =>
    (tab.Limb == KeyViewerLimb.Hand ? L("손 ", "Hand ") : L("발 ", "Foot ")) + tab.Name;

  protected override IOverlayNumberSource FieldValues => _preview ? _host.Values.WithSamples : _host.Values;

  protected override bool TryGetLocalContent(out Rect local)
  {
    local = Rect.rect;
    return true;
  }

  protected override void ResetPose()
  {
    SetPose(Rect, Vector2.zero, Vector2.zero, Vector2.zero, _size);
    Rect.localScale = Vector3.one;
  }

  public override void SetPreview(bool preview)
  {
    base.SetPreview(preview);
    if (_preview == preview)
      return;
    _preview = preview;
    Restart();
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
      _label = null;
      _size = new Vector2(160, 80);
      return;
    }
    var notes = tab.NotesOr(viewers.Notes);
    if (_tab != null && _tab.SameAs(tab) && _notes.SameAs(notes) && _padding == viewers.Padding)
      return;
    Stop();
    _tab = tab.Clone();
    _notes = notes.Clone();
    _padding = viewers.Padding;
    _label = NameOf(tab);
    _size = KeyViewerBounds.Of(tab, notes, _padding).Size;
    _play = _preview ? Example(_tab, _notes) : _host.ViewerCounts.Create(_tab, _notes);
    if (!_preview)
      _host.ViewerInput.Add(_play);
    _advanced = -1;
    CoverChanged();
  }

  private static KeyViewerPlay Example(KeyViewerTab tab, KeyViewerNoteSettings notes)
  {
    var play = new KeyViewerPlay(tab, notes);
    for (int i = 0; i < tab.Keys.Count; i++)
    {
      var binding = tab.Keys[i].Binding;
      if (string.IsNullOrEmpty(binding))
        continue;
      string[] members = binding.Split('|')[0].Split('+');
      double time = 1 + i * .01;
      foreach (string key in members)
        play.Press(key.Trim(), time);
      if (i % 4 != 1)
        foreach (string key in members)
          play.Release(key.Trim(), time + .008);
    }
    play.Advance(1.3 + tab.Keys.Count * .01 + notes.KeyDisplayDelayMs / 1000d);
    return play;
  }

  public override void Refresh(OverlayValueMask changes, bool settle)
  {
    if (!Enabled || _play == null)
      return;
    FollowGrowth(changes, FieldValues);
    FollowFields(changes);
    if (!_preview && _advanced != Time.frameCount)
    {
      _advanced = Time.frameCount;
      _play.Advance(_host.Clock.Now);
    }
  }

  public override void Rasterize(ViewerCoverRuns runs)
  {
    Rect bounds = Bounds;
    runs.FillRect(bounds.x, bounds.y, bounds.width, bounds.height);
  }

  private void Stop()
  {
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
    Stop();
    base.Dispose();
  }
}
