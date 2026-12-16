using System;
using System.Collections.Generic;
using Element.Presentation.Ui.Graphics;
using Element.Presentation.Ui.Theme;
using Element.Presentation.Ui.Widgets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Presentation.OverlayEditor.KeyViewerEditor;

/// <summary>
/// The canvas's navigation card at the bottom left: fit, plus, minus, the zoom,
/// the grid's switch, and under them a small overview of the whole viewer with
/// the view in it. One compact dark rounded card; it swallows every click on
/// it, so nothing behind it is pressed. The overview is dragged and clicked by
/// the panel's own pointer (it has no events of its own), through
/// <see cref="OverviewRect"/>.
/// </summary>
internal sealed class KeyViewerNavigation
{
  public const float Margin = 8,
    Width = 140,
    Height = 110;

  private const float Pad = 4,
    Row = 22,
    GlyphSize = 14,
    PercentWidth = 44,
    OverviewHeight = 76;

  private RectTransform _card;
  private TextMeshProUGUI _percent;
  private UiIconInteraction _gridFeedback;
  private KeyViewerOverviewGraphic _overview;
  private int _shownPercent = -1;
  private int _shownGrid = -1;

  public Button Fit { get; private set; }

  public Button ZoomIn { get; private set; }

  public Button ZoomOut { get; private set; }

  public Button Percent { get; private set; }

  public Button Grid { get; private set; }

  /// <summary>The zoom-out button's icon, to see that it is there.</summary>
  public UiIcon ZoomOutIcon => ZoomOut != null ? ZoomOut.GetComponentInChildren<UiIcon>() : null;

  public Vector2 OverviewSize => new(Width - Pad * 2, OverviewHeight);

  public void Build(
    UiFactory ui,
    RectTransform area,
    Action fit,
    Action zoomIn,
    Action zoomOut,
    Action reset,
    Action grid
  )
  {
    // A hairline border around the card, as the editor's other floating cards have.
    Image card = ui.Panel("Navigation", area, 0, 0, Width, Height, UiPalette.Wash(UiPalette.Toolbar, .12f));
    card.raycastTarget = true;
    _card = card.rectTransform;
    _card.anchorMin = _card.anchorMax = _card.pivot = Vector2.zero;
    _card.anchoredPosition = new Vector2(Margin, Margin);
    ui.Panel("Navigation surface", _card, 1, 1, Width - 2, Height - 2, UiPalette.Toolbar);

    Fit = Glyph(ui, "Fit", 0, fit, null);
    ZoomIn = Glyph(ui, "Zoom in", 1, zoomIn, UiIconKind.Plus);
    ZoomOut = Glyph(ui, "Zoom out", 2, zoomOut, UiIconKind.Minus);
    Grid = Glyph(ui, "Grid", 0, grid, UiIconKind.Snap);
    UiFactory.Place(((RectTransform)Grid.transform), Width - Pad - Row, Pad, Row, Row);
    _gridFeedback = Grid.GetComponent<UiIconInteraction>();
    BuildPercent(ui, reset);

    ui.Panel("Overview", _card, Pad, Pad + Row + Pad, Width - Pad * 2, OverviewHeight, UiPalette.Background);
    RectTransform map = ui.Rect("Overview map", _card, Pad, Pad + Row + Pad, Width - Pad * 2, OverviewHeight);
    _overview = map.gameObject.AddComponent<KeyViewerOverviewGraphic>();
    _overview.raycastTarget = false;
  }

  // The zoom: plain text on the card that sets 100% when pressed, lit like the glyphs.
  private void BuildPercent(UiFactory ui, Action reset)
  {
    Percent = ui.Button("100%", _card, Pad + Row * 3, Pad, PercentWidth, Row, reset, themed: false);
    Percent.name = "Zoom";
    Percent.targetGraphic.color = Color.clear;
    Percent.transition = Selectable.Transition.None;
    _percent = Percent.GetComponentInChildren<TextMeshProUGUI>();
    UiFactory.Stretch(_percent.rectTransform, 0, 0, 0, 0);
    _percent.fontSize = 12;
    _percent.alignment = TextAlignmentOptions.Midline;
    _percent.overflowMode = TextOverflowModes.Overflow;
    _percent.textWrappingMode = TextWrappingModes.NoWrap;
    UiIconInteraction feedback = Percent.gameObject.AddComponent<UiIconInteraction>();
    feedback.Initialize(Percent, _percent, ui.ReduceMotion);
    feedback.SetPalette(UiPalette.Muted, UiPalette.Foreground);
  }

  // A glyph that is its own button: hover and press change the glyph, no second surface lights up in the card.
  private Button Glyph(UiFactory ui, string name, int slot, Action click, UiIconKind? icon)
  {
    Button button = ui.Button("", _card, Pad + Row * slot, Pad, Row, Row, click, themed: false);
    button.name = name;
    button.targetGraphic.color = Color.clear;
    button.transition = Selectable.Transition.None;
    button.GetComponentInChildren<TextMeshProUGUI>().gameObject.SetActive(false);
    float inset = (Row - GlyphSize) * .5f;
    RectTransform place = ui.Rect(name + " glyph", button.transform, inset, inset, GlyphSize, GlyphSize);
    Graphic glyph;
    if (icon.HasValue)
    {
      UiIcon vector = place.gameObject.AddComponent<UiIcon>();
      vector.Kind = icon.Value;
      glyph = vector;
    }
    else
      glyph = place.gameObject.AddComponent<KeyViewerFitGraphic>();
    glyph.raycastTarget = false;
    Outline focus = glyph.gameObject.AddComponent<Outline>();
    focus.effectDistance = new Vector2(1.25f, -1.25f);
    focus.enabled = false;
    button.GetComponent<UiFocusRing>().Initialize(focus);
    ui.Bind(() => focus.effectColor = ui.SoftAccent);
    UiIconInteraction feedback = button.gameObject.AddComponent<UiIconInteraction>();
    feedback.Initialize(button, glyph, ui.ReduceMotion);
    feedback.SetPalette(UiPalette.Muted, UiPalette.Foreground);
    return button;
  }

  /// <summary>The card in the area (from its top left, y down), for an area <paramref name="areaHeight"/> high.</summary>
  public Rect Card(float areaHeight) => new(Margin, areaHeight - Margin - Height, Width, Height);

  /// <summary>The overview's rect, in the same terms.</summary>
  public Rect OverviewRect(float areaHeight)
  {
    Rect card = Card(areaHeight);
    return new Rect(card.x + Pad, card.y + Pad + Row + Pad, Width - Pad * 2, OverviewHeight);
  }

  /// <summary>Whether a point is on the card; a press there is the card's, never the canvas's.</summary>
  public bool Contains(Vector2 point, float areaHeight) => _card != null && Card(areaHeight).Contains(point);

  public bool OverviewContains(Vector2 point, float areaHeight) =>
    _card != null && OverviewRect(areaHeight).Contains(point);

  /// <summary>Shows the zoom and the grid's state; touches nothing when they are as shown.</summary>
  public void Show(float zoom, bool gridOn)
  {
    if (_card == null)
      return;
    int percent = Mathf.RoundToInt(zoom * 100);
    if (percent != _shownPercent)
    {
      _shownPercent = percent;
      _percent.text = percent + "%";
    }
    int grid = gridOn ? 1 : 0;
    if (grid != _shownGrid)
    {
      _shownGrid = grid;
      _gridFeedback.SetPalette(
        gridOn ? UiPalette.SoftAccent : UiPalette.Muted,
        gridOn ? UiPalette.SoftAccent : UiPalette.Foreground
      );
    }
  }

  /// <summary>Draws the overview again: the boxes, and the view's frame, in canvas units.</summary>
  public void ShowOverview(KeyViewerOverviewMap map, IReadOnlyList<KeyViewerOverviewBox> boxes, Rect view)
  {
    if (_overview == null)
      return;
    _overview.color = UiPalette.SoftAccent;
    _overview.Show(map, boxes, view);
  }

  public void Dispose()
  {
    if (_card != null)
      UiFactory.Destroy(_card.gameObject);
    _card = null;
  }
}
