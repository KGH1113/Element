using System;
using Element.Application.ElementNoteMod;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Input;
using Element.Presentation.Ui.Theme;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The window that says ElementNote's in-game viewer moved to ElementNoteMod,
/// over the game: a dim over everything and the card in the middle, above the
/// settings window. While it is open the game waits for input. Built when it
/// opens and taken apart when it closes.
/// </summary>
internal sealed class MoveScreen : IDisposable
{
  private const int SortingOrder = 32761;
  private readonly IElementNoteModInstall _install;
  private readonly TMP_FontAsset _font;
  private readonly Func<bool> _reduceMotion;
  private readonly string _about;
  private readonly bool _windows;
  private GameObject _root;
  private Canvas _canvas;
  private ScreenPanel _card;
  private MoveViewModel _model;
  private GameObject _ownedEvents;
  private int _width,
    _height;
  private UiLook _look;

  /// <param name="about">Element's version and the system, added to a copied error.</param>
  /// <param name="windows">Whether the game runs on Windows, where a locked Mods folder opens as administrator.</param>
  public MoveScreen(
    IElementNoteModInstall install,
    TMP_FontAsset font,
    Func<bool> reduceMotion,
    string about,
    bool? windows = null
  )
  {
    _install = install ?? throw new ArgumentNullException(nameof(install));
    _font = font;
    _reduceMotion = reduceMotion ?? (() => false);
    _about = about ?? "";
    _windows =
      windows ?? UnityEngine.Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor;
  }

  public bool IsOpen => _root != null;

  /// <summary>The card; null while closed.</summary>
  internal RectTransform Card => _card?.Root;

  internal GameObject Root => _root;

  internal MoveViewModel Model => _model;

  public void Open()
  {
    if (IsOpen)
      return;
    _root = new GameObject("ElementNoteMod move", typeof(RectTransform));
    if (UnityEngine.Application.isPlaying)
      Object.DontDestroyOnLoad(_root);
    _canvas = _root.AddComponent<Canvas>();
    _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    _canvas.sortingOrder = SortingOrder;
    _root.AddComponent<GraphicRaycaster>();
    Image dim = new GameObject("Dim", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
    dim.transform.SetParent(_root.transform, false);
    RectPeer.Stretch(dim.rectTransform, 0, 0, 0, 0);
    dim.color = new Color(0, 0, 0, .5f);
    dim.raycastTarget = true;
    _model = new MoveViewModel(_install, Close, Copy, () => Time.unscaledTime, _reduceMotion, _windows);
    _card = new ScreenPanel("Card", _root.transform, UiPalette.Surface, keyboard: true, radius: 16);
    _card.Root.anchorMin = _card.Root.anchorMax = _card.Root.pivot = new Vector2(.5f, .5f);
    MountCard();
    if (UnityEngine.Application.isPlaying)
    {
      EnsureEventSystem();
      UiInputCapture.Begin();
    }
    Resize(Screen.width, Screen.height);
  }

  // The highlight color or the language changed: the card is made again, showing the same moment.
  private void FollowLook()
  {
    if (_root == null || _look.IsCurrent)
      return;
    MountCard();
    Fit(_card.Size);
  }

  private void MountCard()
  {
    _look = UiLook.Now;
    _card.Mount(
      new ElementBackend(new ElementTheme(UiFonts.Choose(_font), _reduceMotion())),
      new MoveView(_model),
      null,
      MoveView.Width,
      followsContent: true
    );
    // A row opening or a failure line showing changes the card's height: the card follows at once.
    if (_card.Host?.Root != null)
      _card.Host.Root.ContentSizeChanged += size => Fit(new Vector2(size.Width, size.Height));
  }

  public void Close()
  {
    if (_root == null)
      return;
    EventSystem.current?.SetSelectedGameObject(null);
    _card.Dispose();
    _card = null;
    _model.Dispose();
    _model = null;
    _root.SetActive(false);
    RectPeer.DestroyObject(_root);
    _root = null;
    if (_ownedEvents != null)
      RectPeer.DestroyObject(_ownedEvents);
    _ownedEvents = null;
    if (UnityEngine.Application.isPlaying)
      UiInputCapture.End();
  }

  /// <summary>Each frame while open: the install's progress, Enter, Esc and the screen size.</summary>
  public void Tick()
  {
    if (_root == null)
      return;
    _model.Sync();
    _card.Sync();
    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
      _model.Primary();
    else if (Input.GetKeyDown(KeyCode.Escape))
      _model.Secondary();
    FollowLook();
    if (_root != null && (_width != Screen.width || _height != Screen.height))
      Resize(Screen.width, Screen.height);
    UiInputCapture.RestoreCursor();
  }

  /// <summary>Fits the card to a screen of <paramref name="pixelWidth"/> × <paramref name="pixelHeight"/>, as the settings window scales.</summary>
  internal void Resize(int pixelWidth, int pixelHeight)
  {
    if (_root == null)
      return;
    _width = pixelWidth;
    _height = pixelHeight;
    Fit(_card.Refit(MoveView.Width, followsContent: true));
  }

  // The card at its content's size, scaled as the settings window is; a small window shrinks it rather than cutting it.
  private void Fit(Vector2 size)
  {
    if (_root == null || _card == null || _width <= 0 || _height <= 0 || size.x <= 0 || size.y <= 0)
      return;
    float scale = Mathf.Clamp(_height / 1000f, 1f, 2f);
    scale = Mathf.Min(scale, (_width - 32) / size.x, (_height - 32) / size.y);
    _canvas.scaleFactor = Mathf.Max(.1f, scale);
    _card.Root.sizeDelta = size;
    _card.Root.anchoredPosition = Vector2.zero;
  }

  // What went wrong, with Element's version and the system, for the player to paste where they ask.
  private void Copy(string details) => GUIUtility.systemCopyBuffer = details + "\n" + _about;

  private void EnsureEventSystem()
  {
    if (EventSystem.current != null)
      return;
    _ownedEvents = new GameObject("Element UI Events", typeof(EventSystem), typeof(StandaloneInputModule));
    Object.DontDestroyOnLoad(_ownedEvents);
  }

  public void Dispose() => Close();
}
