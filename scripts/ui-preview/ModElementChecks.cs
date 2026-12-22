using Element.Presentation.Localization;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.OverlayEditor.Parts;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using Element.Presentation.OverlayEditor.Parts.EditorBar;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.OverlayEditor.Parts.Grow;
using Element.Presentation.OverlayEditor.Parts.Inspector;
using Element.Presentation.OverlayEditor.Parts.Property;
using System;
using System.Collections.Generic;
using System.Linq;
using Element.Application.Mods;
using Element.Domain.Layout;
using Element.Presentation.Localization;
using Element.Presentation.OverlayEditor.Canvas;
using Element.Configuration.Overlay;
using Element.Infrastructure.Mods;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Covers;
using Element.Presentation.Settings;
using Element.Presentation.Settings.Window;
using Element.Presentation.Ui.Declarative;
using Element.Presentation.Ui.Declarative.Controls;
using Element.Presentation.Ui.Popovers;
using ElementKit;
using ElementKit.Hosting;
using Element.Presentation.Overlay.Shape;
using ElementUI;
using ElementUI.Ugui;
using TMPro;
using UnityEngine;
using UI = ElementUI.UI;

namespace Element.Editor
{
  [Serializable]
  public sealed class PreviewCardSettings
  {
    public string Title = "Card";
    public Color Fill = new Color(.12f, .12f, .14f, .9f);
    public Paint Accent = Paint.Solid(new Color(1f, .62f, .26f));
    public float Progress = .6f;
    public bool Rounded = true;
    public int Style;
    public Anchor TitleAt = Anchor.TopLeft;
    public string Font = "";
    public int Unit;
    public List<bool> Show = new List<bool> { true, false, true };
    public float Width = 360;
    public float Height = 120;
    public int Bars = 1;
    public float From = 10;
    public float To = 80;
    public ElementKit.Shortcut Hide;
    public bool Always;
  }

  // A card written as a mod developer would, with nothing but ElementUI and
  // Element's parts: its body a background, a title and a progress bar that
  // follow the settings; its editing screen in three tabs. A line of words
  // over the tabs, cards and sections, a checkbox with a hint, a line between
  // groups, and a button that puts several settings back at once.
  [ElementKit.Element("card", "미리보기 카드", "Preview card", Scales = true, ScreenSurface = true)]
  public sealed class PreviewCard : OverlayElement<PreviewCardSettings>
  {
    private static readonly Paint White = Paint.Solid(Color.white);

    public ElementContext<PreviewCardSettings> Context { get; private set; }
    public bool LayerShown { get; private set; }
    public int ScreenChanges { get; private set; }
    public ScreenPlace LastPlace { get; private set; }

    protected override ElementUI.View Body(ElementContext<PreviewCardSettings> e)
    {
      Context = e;
      e.Poll(() => LayerShown = e.Shown);
      e.OnScreenChanged(place =>
      {
        ScreenChanges++;
        LastPlace = place;
      });
      return Card(e);
    }

    private static ElementUI.View Card(ElementContext<PreviewCardSettings> e) =>
      UI.ZStack(
        Alignment.TopLeading,
        UI.If(
          () => e.Settings.Rounded,
          () => UI.RoundedRectangle(14).Fill(() => e.Settings.Fill),
          () => UI.Rectangle().Fill(() => e.Settings.Fill)
        ),
        UI.VStack(
          0,
          UI.If(
            () => e.Settings.TitleAt == Anchor.Top,
            () => Title(e).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Top),
            () => Title(e).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
          ),
          UI.Spacer(),
          UI.ZStack(
              Alignment.Leading,
              UI.Capsule().Fill(new Color(1, 1, 1, .15f)),
              UI.Capsule().Fill(() => e.Settings.Accent).Frame(width: () => (e.Settings.Width - 40) * e.Settings.Progress)
            )
            .Frame(height: 12)
        )
        .Padding(new Insets(14, 20, 22, 20))
      )
      .Frame(width: () => e.Settings.Width, height: () => e.Settings.Height);

    private static ElementUI.View Title(ElementContext<PreviewCardSettings> e) =>
      UI.Text(() => e.Settings.Title)
        .Font(() => ElementUI.Font.Custom(e.Settings.Font, 28))
        .Foreground(() => e.Settings.Style == 1 ? e.Settings.Accent : White)
        .LineLimit(1);

    protected override ElementUI.View Toolbar(EditorViewModel<PreviewCardSettings> vm) =>
      EditorParts.Bar(
        EditorParts.Grip(),
        UI.Picker("", new[] { vm.L("흰색", "White"), vm.L("강조", "Accent") }, UI.Bind(() => vm.Settings.Style)),
        UI.Button(vm.L("처음 모양으로", "Start over"), () =>
        {
          vm.Settings.Title = "Card";
          vm.Settings.Rounded = true;
        }).Named("Reset preview card"),
        EditorParts.Separator(),
        EditorParts.EditButton()
      );

    protected override ElementUI.View Editor(EditorViewModel<PreviewCardSettings> vm) =>
      EditorParts.StandardEditor(UI.VStack(
        12,
        UI.Text(vm.L("카드 한 장과 진행도 막대예요.", "A card with a progress bar.")).Font(ElementUI.Font.Caption).Foreground(ElementUI.Colors.Muted),
        UI.Tabs(
          UI.Tab("look", vm.L("모양", "Look"), () =>
            UI.VStack(
              12,
              UI.Card(
                vm.L("색", "Colors"),
                UI.VStack(
                  10,
                  EditorParts.ColorPicker(vm.L("배경", "Background"), UI.Bind(() => vm.Settings.Fill)),
                  EditorParts.ColorPicker(vm.L("강조 색", "Accent"), UI.Bind(() => vm.Settings.Accent))
                )
              ),
              UI.Slider(vm.L("진행도", "Progress"), UI.Bind(() => vm.Settings.Progress), 0, 1),
              UI.Toggle(vm.L("둥근 모서리", "Rounded"), UI.Bind(() => vm.Settings.Rounded)),
              UI.Picker(vm.L("제목 색", "Title color"), new[] { vm.L("흰색", "White"), vm.L("강조", "Accent") }, UI.Bind(() => vm.Settings.Style)),
              EditorParts.AnchorPicker(vm.L("제목 위치", "Title at"), UI.Bind(() => vm.Settings.TitleAt))
            )),
          UI.Tab("content", vm.L("내용", "Content"), () =>
            UI.VStack(
              12,
              UI.TextField(vm.L("제목", "Title"), UI.Bind(() => vm.Settings.Title)),
              EditorParts.FontPicker(vm.L("제목 폰트", "Title font"), UI.Bind(() => vm.Settings.Font)),
              UI.Picker(vm.L("단위", "Unit"), new[] { "px", "%", "BPM", vm.L("키", "keys"), vm.L("초", "s") }, UI.Bind(() => vm.Settings.Unit), PickerAppearance.Dropdown),
              UI.MultiPicker(vm.L("보일 것", "Show"), new[] { vm.L("제목", "Title"), vm.L("막대", "Bar"), vm.L("숫자", "Number") }, UI.Bind(() => vm.Settings.Show))
            )),
          UI.Tab("more", vm.L("고급", "More"), () =>
            UI.VStack(
              12,
              UI.Section(vm.L("크기", "Size")),
              UI.NumberField(vm.L("너비", "Width"), UI.Bind(() => vm.Settings.Width), 120, 960),
              UI.NumberField(vm.L("높이", "Height"), UI.Bind(() => vm.Settings.Height), 60, 400),
              UI.Stepper(vm.L("막대 수", "Bars"), UI.Bind(() => vm.Settings.Bars), 1, 8),
              UI.RangeSlider(vm.L("표시 구간", "Range"), UI.Bind(() => vm.Settings.From), UI.Bind(() => vm.Settings.To), 0, 100, step: 1),
              UI.Divider(),
              EditorParts.ShortcutField(vm.L("숨기기 키", "Hide key"), UI.Bind(() => vm.Settings.Hide)),
              UI.Toggle(vm.L("레벨 밖에서도 보이기", "Show outside levels"), UI.Bind(() => vm.Settings.Always), ToggleAppearance.Checkbox)
                .Hint(vm.L("메뉴에서도 카드를 보여요", "Shows the card in menus too")),
              UI.Button(vm.L("처음 모양으로", "Start over"), () =>
              {
                PreviewCardSettings fresh = new PreviewCardSettings();
                vm.Settings.Title = fresh.Title;
                vm.Settings.Rounded = fresh.Rounded;
              })
            ))
        )
      ));
  }

  [Serializable]
  public sealed class PreviewMeterSettings
  {
    public Color Fill = new Color(.36f, .72f, 1f);
    public float Width = 240;
    public bool Rounded = true;
    public int Ticks = 4;
    public float Height = 32;
    public int Look;
    public string Label = "Meter";
    public string Font = "";
    public Anchor LabelAt = Anchor.TopLeft;
    public int Unit;
    public List<bool> Show = new List<bool> { true, true, false };
    public bool Glow;
    public Paint GlowColor = Paint.Solid(new Color(1f, .62f, .26f));
    public float From = 10;
    public float To = 80;
    public ElementKit.Shortcut Hide;
  }

  // The same kind of element with its screen in cards: every kind of control
  // there is, bound to its settings, with Element's own pickers, a hint, a
  // control that is off until a switch turns it on, and one that shows only
  // then. The mod writes plain ElementUI; the editor draws it as its
  // property column.
  [ElementKit.Element("meter", "미리보기 미터", "Preview meter")]
  public sealed class PreviewMeter : OverlayElement<PreviewMeterSettings>
  {
    protected override ElementUI.View Body(ElementContext<PreviewMeterSettings> e) =>
      UI.VStack(
          4,
          UI.If(
            () => e.Settings.LabelAt == Anchor.Top,
            () => Label(e).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Top),
            () => Label(e).Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.TopLeading)
          ),
          UI.If(
              () => e.Settings.Rounded,
              () => UI.Capsule().Fill(() => e.Settings.Fill),
              () => UI.Rectangle().Fill(() => e.Settings.Fill)
            )
            .Frame(height: () => e.Settings.Height)
        )
        .Frame(width: () => e.Settings.Width);

    private static ElementUI.View Label(ElementContext<PreviewMeterSettings> e) =>
      UI.Text(() => e.Settings.Label).Font(() => ElementUI.Font.Custom(e.Settings.Font, 20)).LineLimit(1);

    protected override ElementUI.View Editor(EditorViewModel<PreviewMeterSettings> vm) =>
      EditorParts.StandardEditor(UI.VStack(
        12,
        UI.Card(
          vm.L("막대", "Bar"),
          UI.VStack(
            10,
            EditorParts.ColorPicker(vm.L("채우기", "Fill"), UI.Bind(() => vm.Settings.Fill)),
            UI.Toggle(vm.L("둥근 모서리", "Rounded"), UI.Bind(() => vm.Settings.Rounded))
              .Hint(vm.L("막대 양 끝을 둥글게 깎아요.", "Rounds both ends of the bar.")),
            UI.Slider(vm.L("너비", "Width"), UI.Bind(() => vm.Settings.Width), 80, 480, step: 1),
            UI.Stepper(vm.L("눈금", "Ticks"), UI.Bind(() => vm.Settings.Ticks), 0, 10),
            UI.NumberField(vm.L("높이", "Height"), UI.Bind(() => vm.Settings.Height), 8, 64),
            UI.Picker(vm.L("모양", "Look"), new[] { vm.L("채움", "Solid"), vm.L("점", "Dots") }, UI.Bind(() => vm.Settings.Look))
          )
        ),
        UI.Card(
          vm.L("이름", "Label"),
          UI.VStack(
            10,
            UI.TextField(vm.L("이름", "Label"), UI.Bind(() => vm.Settings.Label)),
            EditorParts.FontPicker(vm.L("폰트", "Font"), UI.Bind(() => vm.Settings.Font)),
            EditorParts.AnchorPicker(vm.L("이름 위치", "Label at"), UI.Bind(() => vm.Settings.LabelAt)),
            UI.Picker(vm.L("단위", "Unit"), new[] { "px", "%", "BPM", vm.L("키", "keys"), vm.L("초", "s") }, UI.Bind(() => vm.Settings.Unit), PickerAppearance.Dropdown),
            UI.MultiPicker(vm.L("보일 것", "Show"), new[] { vm.L("이름", "Name"), vm.L("숫자", "Number"), vm.L("최대", "Max") }, UI.Bind(() => vm.Settings.Show))
          )
        ),
        UI.Card(
          vm.L("더 보기", "More"),
          UI.VStack(
            10,
            UI.Toggle(vm.L("빛", "Glow"), UI.Bind(() => vm.Settings.Glow)),
            EditorParts.ColorPicker(vm.L("빛 색", "Glow color"), UI.Bind(() => vm.Settings.GlowColor)).Disabled(() => !vm.Settings.Glow),
            UI.Slider(vm.L("빛 세기", "Glow strength"), UI.Bind(() => vm.Settings.Height), 8, 64, step: 1).Disabled(() => !vm.Settings.Glow),
            UI.If(() => vm.Settings.Glow, () => UI.Text(vm.L("빛은 막대 뒤에 번져요.", "The glow spreads behind the bar.")).Font(ElementUI.Font.Caption).Foreground(ElementUI.Colors.Muted)),
            UI.RangeSlider(vm.L("표시 구간", "Range"), UI.Bind(() => vm.Settings.From), UI.Bind(() => vm.Settings.To), 0, 100, step: 1),
            EditorParts.ShortcutField(vm.L("숨기기 키", "Hide key"), UI.Bind(() => vm.Settings.Hide))
          )
        )
      ));
  }

  [Serializable]
  public sealed class PreviewFreeSettings
  {
    public string Label = "Free";
    public Color Tint = new Color(.45f, .8f, 1f);
    public float Size = 32;
  }

  // A screen the mod lays out itself: its own top row with Element's title,
  // undo and redo, Cancel and Done; the preview on the left; a color, a
  // slider and Grow from on the right, outside any column. No toolbar of its
  // own, so Element gives it the grip and Edit.
  [ElementKit.Element("free", "미리보기 자유 화면", "Preview free screen")]
  public sealed class PreviewFree : OverlayElement<PreviewFreeSettings>
  {
    protected override ElementUI.View Body(ElementContext<PreviewFreeSettings> e) =>
      UI.Text(() => e.Settings.Label)
        .Font(() => ElementUI.Font.Custom("", e.Settings.Size))
        .Foreground(() => e.Settings.Tint);

    protected override ElementUI.View Editor(EditorViewModel<PreviewFreeSettings> vm) =>
      UI.VStack(
          16,
          UI.HStack(
            12,
            EditorParts.Title(),
            UI.Spacer(),
            EditorParts.UndoButton(),
            EditorParts.RedoButton(),
            EditorParts.CancelButton(),
            EditorParts.DoneButton()
          ),
          UI.HStack(
            24,
            EditorParts.Preview(),
            UI.VStack(
                12,
                EditorParts.ColorPicker(vm.L("색", "Color"), UI.Bind(() => vm.Settings.Tint)),
                UI.Slider(vm.L("크기", "Size"), UI.Bind(() => vm.Settings.Size), 12, 96, step: 1),
                EditorParts.GrowFromButton(),
                UI.HStack(
                  8,
                  UI.Button(vm.Preview(s => s.Label = "Alpha").Frame(width: 150, height: 60), () => vm.Settings.Label = "Alpha").Named("Pick Alpha"),
                  UI.Button(vm.Preview(s => s.Label = "Beta").Frame(width: 150, height: 60), () => vm.Settings.Label = "Beta").Named("Pick Beta")
                ),
                UI.Button("Say", () => vm.Notice("Free notice")).Named("Free say")
              )
              .Frame(width: 320)
          )
        )
        .Padding(new Insets(24, 32, 32, 32));
  }

  [Serializable]
  public sealed class PreviewChipSettings
  {
    public int Pick;
    public Color Tint = Color.white;
  }

  // An element with nothing but a toolbar: a choice, Grow from, and Edit,
  // which draws nothing since there is no editing screen.
  [ElementKit.Element("chip", "미리보기 칩", "Preview chip", Scales = true)]
  public sealed class PreviewChip : OverlayElement<PreviewChipSettings>
  {
    protected override ElementUI.View Body(ElementContext<PreviewChipSettings> e) =>
      UI.Capsule().Fill(() => e.Settings.Pick == 0 ? Color.white : new Color(1f, .62f, .26f)).Frame(width: 120, height: 40);

    /// <summary>The mod's own state the toolbar follows (vm.Poll).</summary>
    public static string Status = "One";

    protected override ElementUI.View Toolbar(EditorViewModel<PreviewChipSettings> vm)
    {
      Polled<string> status = vm.Poll(() => Status);
      return EditorParts.Bar(
        EditorParts.Grip(),
        UI.Picker("", new[] { "A", "B" }, UI.Bind(() => vm.Settings.Pick)),
        EditorParts.ColorPicker("", UI.Bind(() => vm.Settings.Tint)),
        UI.Text(() => status.Value).Named("Chip status"),
        UI.Button("Say", () => vm.Notice("Preview notice")).Named("Chip say"),
        EditorParts.Separator(),
        EditorParts.GrowFromButton(),
        EditorParts.EditButton()
      );
    }
  }

  // Elements other mods draw: Add Element → More, the editing screen they
  // write with ElementUI in the property column where the text editor keeps
  // its own, the preview following each change, undo, Done, and the box
  // shown while the mod is missing.
  public static partial class SettingsPreview
  {
    private static void CheckModElements(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name, int width, int height)
    {
      PreviewModAssemblies mods = new PreviewModAssemblies();
      List<string> warnings = new List<string>();
      mods.Add(new ModAssembly("Preview", typeof(PreviewCard).Assembly, () => true));
      host.ModElements = new ModElements(mods, warnings.Add);
      // What ElementUI reports while the editing screens run: none is expected.
      Action<Exception> report = _modScreenErrors.Add;
      _modScreenErrors.Clear();
      ElementUI.Runtime.ErrorReported += report;
      try
      {
        Call(editor, "ToggleAddMenu");
        RectTransform menu = AddMenu(editor);
        Settle();
        Pressable[] rows = Rows(menu);
        Assert(rows.Length == 4 && rows[3].name == "Add Extension" && rows[3].IsInteractable(), "Add Element gains More once a mod declares an element");
        Assert(warnings.Count == 0, "the preview elements are found without problems: " + string.Join(" | ", warnings));
        Press(rows[3]);
        RectTransform list = Field<ListMenu>(Kind<ModKind>(editor), "_menu").Root;
        Assert(list != null && Rows(list).Select(button => button.name).OrderBy(row => row, StringComparer.Ordinal)
            .SequenceEqual(new[] { "Add Preview/card", "Add Preview/chip", "Add Preview/free", "Add Preview/meter" }),
          "More lists each element other mods declare: " + string.Join(",", Rows(list).Select(button => button.name)));
        Assert(list.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text == "Preview"),
          "each element says which mod it comes from");
        SaveFrame(camera, texture, canvases, name + "-mod-types");

        Press(Rows(list).First(row => row.name == "Add Preview/card"));
        ModOverlayElement element = host.LayoutTargets.OfType<ModOverlayElement>().Last();
        ModEditorScreen mods2 = (ModEditorScreen)Kind<ModKind>(editor).Editor;
        Assert(element.Enabled && element.Drawn && mods2.IsOpen && mods2.Screen != null && mods2.Column != null,
          "a new element opens its editing screen at once: enabled " + element.Enabled + ", drawn " + element.Drawn
            + ", open " + mods2.IsOpen + ", column " + (mods2.Column != null) + ", " + string.Join(" | ", warnings)
            + string.Join(" | ", _modScreenErrors.Select(error => error.ToString())));
        Settle();
        RectTransform cardBody = Body(element);
        Assert(cardBody != null && Mathf.Abs(cardBody.sizeDelta.x - 360) < 1 && Mathf.Abs(cardBody.sizeDelta.y - 120) < 1,
          "the element is as big as its body: " + (cardBody != null ? cardBody.sizeDelta.ToString() : "none"));
        Assert(cardBody.GetComponentsInChildren<TextMeshProUGUI>(false).Any(text => text.text == "Card" && text.font != null),
          "its words are drawn in the overlay's font");
        Assert(cardBody.GetComponentsInChildren<ShapeGraphic>(false).Length == 1,
          "a paint fills its shape the way Element's own shapes are drawn");
        Assert(Words(PreviewBody(mods2)).Contains("Card"), "the editing screen previews the same body");
        string Working() => Field<string>(mods2, "_working");
        ModEditorColumn Column() => mods2.Column;
        // A row of the column, found by the name the column gives it, shown now.
        Pressable Find(string prefix) => Column().Root.GetComponentsInChildren<Pressable>(false).First(button => button.name.StartsWith(prefix));
        // A button the mod made, found by its words.
        Pressable Labeled(string text) => Column().Root.GetComponentsInChildren<Pressable>(false)
          .First(button => button.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text == text));
        Pressable Option(string label) => Column().Root.GetComponentsInChildren<Pressable>(false).First(button => button.name == "Option " + label);
        Pressable ToolOption(string label) => Column().ToolRoot.GetComponentsInChildren<Pressable>(false).First(button => button.name == "Option " + label);
        // What the editor does at the start of the next frame: a tool closed, the rows laid out again.
        void Next()
        {
          Call(mods2, "ApplyPending");
          Settle();
        }

        // Tab 1: colors in a card, a slider, a switch, a choice and the nine points.
        CheckModColumn(mods2, Column(), "card look");
        Assert(warnings.Count == 0, "its parts are laid out without problems: " + string.Join(" | ", warnings));
        CheckVisibleRows(mods2, "look");
        SaveFrame(camera, texture, canvases, name + "-mod-editor");

        // Grow from on its bar, over the preview: its popover hangs under it.
        CheckEditorTopLine(mods2, "Mod element editor", Strings.ModEditor.Title(name: L("미리보기 카드", "Preview card")));
        PropertyButtonViewModel modGrow = Field<PropertyButtonViewModel>(mods2, "_growButton");
        OverlayGrowth growth = Field<OverlayGrowth>(mods2, "_growth");
        Assert(modGrow.Value == GrowPickerViewModel.ShortName(growth), "the bar's Grow from names the element's point: " + modGrow.Value);
        Rect barRect = ScreenRectOf(EditorBarRoot(mods2)), previewRect = ModPreviewRect(mods2);
        Assert(barRect.xMax <= ScreenRectOf(Column().Root).xMin && Mathf.Abs(barRect.center.x - previewRect.center.x) < 2,
          "Grow from sits over the preview, left of the column: " + barRect + " / " + previewRect);
        PressBar(mods2, modGrow);
        Call(mods2, "FitPreview");
        GrowPopoverPanel modGrowPopover = Field<GrowPopoverPanel>(mods2, "_grow");
        Assert(modGrowPopover.Visible && modGrow.Active && ScreenRectOf(modGrowPopover.Root).yMax <= BarButtonRect(mods2, modGrow).yMin
          && InsideScreen(ScreenRectOf(modGrowPopover.Root)), "Grow from opens its popover under its button, lit while it is open");
        Settle();
        Press(modGrowPopover.Root.GetComponentsInChildren<Pressable>(true).Single(point => point.name == "Grow from " + OverlayGrowth.BottomRight));
        Call(mods2, "FitPreview");
        Assert(Field<OverlayGrowth>(mods2, "_growth") == OverlayGrowth.BottomRight && modGrow.Value == GrowPickerViewModel.ShortName(OverlayGrowth.BottomRight)
          && modGrowPopover.ViewModel.Caption.Value.Contains(Strings.EditorParts.Grow.Point.BottomRight), "a point picks where the element grows from");
        mods2.Escape();
        Call(mods2, "FitPreview");
        Assert(mods2.IsOpen && !modGrowPopover.Visible && !modGrow.Active, "Esc closes the popover before the editor");
        Call(mods2, "PickGrowth", growth);
        Press(Find("Switch " + L("둥근 모서리", "Rounded")));
        Assert(Working().Contains("\"Rounded\":false"), "a switch row changes the setting: " + Working());
        ByName<SliderDrag>(Column().Root, "Slider " + L("진행도", "Progress")).Moved(.25f, true);
        Assert(Working().Contains("\"Progress\":0.25"), "a slider changes the setting as it moves: " + Working());
        Press(Option(L("강조", "Accent")));
        Assert(Working().Contains("\"Style\":1"), "two choices that fit sit side by side in their row, and pick the setting");
        Press(Find("Anchor " + L("제목 위치", "Title at")));
        AssertModTool(mods2, Column(), L("제목 위치", "Title at"));
        Press(Column().ToolRoot.GetComponentsInChildren<Pressable>(true).Single(point => point.name == "Grow from " + OverlayGrowth.Top));
        Assert(Working().Contains("\"TitleAt\":1"), "the nine points open in the column and pick the setting");
        SaveFrame(camera, texture, canvases, name + "-mod-editor-anchor");
        PressToolBack(mods2, Column());
        Assert(Find("Anchor " + L("제목 위치", "Title at")).GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.text == GrowPickerViewModel.ShortName(OverlayGrowth.Top)),
          "and the row names the point picked");
        var previewPlace = Field<ModPreview>(mods2, "_preview").Place;
        Rect beforePaint = ScreenRectOf(previewPlace);
        Rect beforeContent = ModPreviewRect(mods2);
        Press(Find("Paint "));
        Settle();
        RectTransform paint = ByName<RectTransform>(Column().ToolRoot, "Color picker");
        AssertModTool(mods2, Column(), L("강조 색", "Accent"));
        Assert(Shown(paint) && ByName<RectTransform>(paint, "Gradient kinds") != null && InsideScreen(ScreenRectOf(paint))
          && Mathf.Abs(ScreenRectOf(paint).xMax - ScreenRectOf(Column().Root).xMax) < 1,
          "a paint opens the full picker in the column, gradients included, as the text editor's Text color does");
        SettlePreview(mods2);
        Rect planeRect = ScreenRectOf(ByName<RectTransform>(paint, "Color square"));
        Rect hexRect = ScreenRectOf(ByName<RectTransform>(paint, "HEX color"));
        Rect viewRect = ScreenRectOf(Column().ToolRoot.GetComponentInChildren<UnityEngine.UI.ScrollRect>().viewport);
        Assert(ScreenRectOf(previewPlace) == beforePaint && ModPreviewRect(mods2) == beforeContent
          && ModPreviewRect(mods2).xMax <= ScreenRectOf(paint).xMin + .5f,
          "the gradient inspector keeps the preview and its space fixed");
        Assert(planeRect.yMin > hexRect.yMax && viewRect.Contains(planeRect.center) && viewRect.Contains(hexRect.center)
          && Mathf.Abs(ScreenRectOf(paint).width - ScreenRectOf(Column().Root).width) < 1,
          "the color square, sliders and fields stack in the visible column");
        SaveFrame(camera, texture, canvases, name + "-mod-editor-paint");
        Assert(ByName<RectTransform>(Column().ToolRoot, "Color position").GetComponentInParent<UnityEngine.UI.Mask>() == null,
          "the color square's ring isn't cut at the square's edge");
        var createGradient = ByName<Pressable>(Column().ToolRoot, "Make gradient");
        Assert(Shown(createGradient.transform) && viewRect.Contains(ScreenRectOf((RectTransform)createGradient.transform).center),
          "the inspector can start a gradient without a formula dock");
        Press(createGradient);
        Settle();
        // A mod's picker has no position pill: the delete button still stands over the picked color.
        RectTransform paintBar = ByName<RectTransform>(Column().ToolRoot, "Color bar");
        Assert(Shown(paintBar), "a solid paint becomes a gradient before the bar receives input");
        ByName<Element.Presentation.Ui.Widgets.UiPointerArea>(Column().ToolRoot, "Color bar input").Down(Pointer(BarPoint(paintBar, .6f)));
        Settle();
        RectTransform removeStop = ByName<RectTransform>(Column().ToolRoot, "Remove color stop");
        Rect removeRect = ScreenRectOf(removeStop), paintBarRect = ScreenRectOf(paintBar);
        Assert(Shown(paintBar) && viewRect.Contains(paintBarRect.center)
          && viewRect.xMin <= paintBarRect.xMin + .5f && paintBarRect.xMax <= viewRect.xMax + .5f
          && ScreenRectOf(previewPlace) == beforePaint,
          "adding a gradient stop stays in the inspector and preserves the preview width");
        SaveFrame(camera, texture, canvases, name + "-mod-editor-gradient");
        Assert(Shown(removeStop) && removeRect.yMin >= paintBarRect.yMax - .5f && removeRect.xMin >= paintBarRect.xMin - .5f
          && removeRect.xMax <= paintBarRect.xMax + .5f
          && Mathf.Abs(removeRect.center.x - BarPoint(paintBar, .6f).x) < removeRect.width,
          "the delete button stands over the color it deletes: " + removeRect + " / " + paintBarRect);
        Assert(!removeRect.Overlaps(ScreenRectOf(ByName<RectTransform>(Column().ToolRoot, "Tool back"))), "and clear of the back row");
        removeStop.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Settle();
        Assert(Shown(paintBar), "two gradient stops remain after removing the added one");
        removeStop.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Settle();
        Assert(Shown(ByName<Pressable>(Column().ToolRoot, "Make gradient").transform) && ScreenRectOf(previewPlace) == beforePaint,
          "removing the second stop returns to a single color without moving the preview");
        mods2.Escape();
        Next();
        Assert(mods2.IsOpen && Column().OpenTool == null && Shown(Column().Root), "Esc closes the tool before the editor, and the rows come back");
        SettlePreview(mods2);

        // Tab 2: words, a font, a list of choices and several choices.
        Press(Option(L("내용", "Content")));
        Settle();
        CheckVisibleRows(mods2, "content");
        SaveFrame(camera, texture, canvases, name + "-mod-editor-content");
        TMP_InputField title = ByName<TMP_InputField>(Column().Root, "Text " + L("제목", "Title"));
        title.text = "Hello";
        Assert(Working().Contains("\"Title\":\"Hello\""), "a text field changes the setting as it is typed");
        Settle();
        Assert(Words(PreviewBody(mods2)).Contains("Hello"), "the preview's body follows the setting as it is typed");
        Pressable unit = Find("Choice " + L("단위", "Unit"));
        Press(unit);
        AssertModTool(mods2, Column(), L("단위", "Unit"));
        Pressable[] options = Column().ToolRoot.GetComponentsInChildren<Pressable>(false).Where(row => row.name.StartsWith("Option ")).ToArray();
        Assert(options.Length == 5 && options.All(row => InsideScreen(ScreenRectOf((RectTransform)row.transform))),
          "a list of choices opens in the column, a row each: " + options.Length);
        SaveFrame(camera, texture, canvases, name + "-mod-editor-dropdown");
        Press(ToolOption("BPM"));
        Settle();
        Assert(Working().Contains("\"Unit\":2") && Column().OpenTool != null, "picking an option saves it; the list stays to try another");
        PressToolBack(mods2, Column());
        Assert(Find("Choice " + L("단위", "Unit")).GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.text == "BPM"), "the row shows the option picked");
        Press(Find("Choices " + L("보일 것", "Show")));
        AssertModTool(mods2, Column(), L("보일 것", "Show"));
        Press(ToolOption(L("제목", "Title")));
        Assert(Working().Contains("\"Show\":[false,false,true]"), "several choices open a switch each: " + Working());
        SaveFrame(camera, texture, canvases, name + "-mod-editor-choices");
        PressToolBack(mods2, Column());
        Assert(Find("Choices " + L("보일 것", "Show")).GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.text == L("숫자", "Number")),
          "the row says what is on");
        Rect beforeFont = ScreenRectOf(previewPlace);
        Press(Find("Font "));
        Settle();
        RectTransform fonts = ByName<RectTransform>(Column().ToolRoot, "Font popover");
        AssertModTool(mods2, Column(), L("제목 폰트", "Title font"));
        Assert(Shown(fonts) && InsideScreen(ScreenRectOf(fonts)), "a font part opens Element's font list in the column");
        Rect withFont = ScreenRectOf(previewPlace);
        Assert(withFont.width < beforeFont.width && withFont.xMax < ScreenRectOf(Column().ToolRoot).xMin,
          "a wider tool claims its own space from the flexible preview");
        SaveFrame(camera, texture, canvases, name + "-mod-editor-font");
        Call(mods2, "ClosePopovers");
        Next();
        SettlePreview(mods2);
        Assert(ScreenRectOf(previewPlace) == beforeFont, "closing a wider tool restores all preview space");

        // Tab 3: a section, numbers, a stepper, a range, a line, a shortcut, a checkbox with a hint, a button.
        Press(Option(L("고급", "More")));
        Settle();
        CheckVisibleRows(mods2, "more");
        SaveFrame(camera, texture, canvases, name + "-mod-editor-more");
        TMP_InputField widthField = ByName<TMP_InputField>(Column().Root, "Number " + L("너비", "Width"));
        CheckInputCaret(widthField, "mod number", "", "480", "960");
        widthField.text = "500";
        Assert(Working().Contains("\"Width\":500"), "a number shows as it is typed");
        widthField.text = "5000";
        widthField.onEndEdit.Invoke(widthField.text);
        Settle();
        Assert(Working().Contains("\"Width\":960") && widthField.text == "960", "and is kept within its limits when typing is done: " + widthField.text);
        Press(Find("Step up "));
        Assert(Working().Contains("\"Bars\":2"), "a stepper steps");
        SliderDrag range = ByName<SliderDrag>(Column().Root, "Range slider " + L("표시 구간", "Range"));
        range.Moved(.9f, true);
        Assert(Working().Contains("\"From\":10") && Working().Contains("\"To\":90"), "a range moves its nearer handle: " + Working());
        range.Moved(.05f, true);
        Assert(Working().Contains("\"From\":5"), "and the other");
        Press(Find("Shortcut "));
        AssertModTool(mods2, Column(), L("숨기기 키", "Hide key"));
        Press(ByName<Pressable>(Column().ToolRoot, "Shortcut field " + L("숨기기 키", "Hide key")));
        Assert(mods2.Typing, "a shortcut row records the next key");
        ShortcutFieldViewModel shortcut = Field<List<ShortcutFieldViewModel>>(Field<ModPickerContext>(mods2, "_pickers"), "_shortcuts").Single();
        shortcut.TryAssign(KeyCode.H, KeyCode.None);
        Assert(!mods2.Typing && Working().Contains("\"Hide\":{\"Key\":104"), "the key it records is the setting, and recording stops: " + Working());
        SaveFrame(camera, texture, canvases, name + "-mod-editor-shortcut");
        SaveHovered(camera, texture, canvases, name + "-mod-editor-shortcut", "Shortcut field " + L("숨기기 키", "Hide key"));
        PressToolBack(mods2, Column());
        Pressable box = Find("Checkbox ");
        Press(box);
        Assert(Working().Contains("\"Always\":true"), "a checkbox ticks");
        PointerArea hover = box.GetComponentInParent<PointerArea>();
        hover.OnPointerEnter(null);
        TextMeshProUGUI tip = ByName<TextMeshProUGUI>(ByName<RectTransform>(Column().Root, "ElementUI hint"), "Text");
        Assert(Shown(tip) && tip.text == (Korean(name) ? "메뉴에서도 카드를 보여요" : "Shows the card in menus too"),
          "a row's hint shows on hover");
        string misplaced = HintProblem(hover);
        Assert(misplaced == null, "a row's hint shows beside its row: " + misplaced);
        hover.OnPointerExit(null);
        Press(Labeled(L("처음 모양으로", "Start over")));
        Assert(Working().Contains("\"Rounded\":true") && Working().Contains("\"Title\":\"Card\""), "a button runs the mod's action");
        Next();

        // Undo keeps the picked tab.
        Call(mods2, "Undo");
        Settle();
        Assert(Working().Contains("\"Rounded\":false") && Working().Contains("\"Title\":\"Hello\""), "undo takes the whole button back, as one step: " + Working());
        Assert(Shown(ByName<SliderDrag>(Column().Root, "Range slider " + L("표시 구간", "Range"))), "after undo the same tab is still picked");

        mods2.Close(true, true);
        Assert(!mods2.IsOpen && element.Settings.Mod.Data.Contains("\"Style\":1") && element.Settings.Mod.Data.Contains("\"Unit\":2"),
          "Done saves the settings with the element");
        Settle();
        Assert(Words(Body(element)).Contains("Hello"), "and the element on the overlay shows them: " + string.Join(",", Words(Body(element))));
        RectTransform placedRect = (RectTransform)typeof(Element.Presentation.Overlay.Elements.OverlayElementTarget)
          .GetProperty("Rect", Private).GetValue(element);
        Assert(placedRect.sizeDelta == Body(element).sizeDelta && Mathf.Abs(placedRect.sizeDelta.x - 960) < 1,
          "the element takes its body's new size as soon as the body is laid out: " + placedRect.sizeDelta + " / " + Body(element).sizeDelta);
        Select(editor, IndexOf(editor, element));
        SaveFrame(camera, texture, canvases, name + "-mod-placed");
        Assert(ElementBar(editor).Visible && ElementBar(editor).Model.Target == element && SegmentShown(ElementBar(editor).Root) == 1,
          "a selected card shows its own toolbar with Accent picked");
        string initial = element.Settings.Mod.Data;
        int version = Session(editor).History.Version;
        ClickOption(ElementBar(editor).Root, L("흰색", "White"));
        Settle();
        string white = element.Settings.Mod.Data;
        Assert(Session(editor).History.Version == version + 1 && white.Contains("\"Style\":0") && SegmentShown(ElementBar(editor).Root) == 0,
          "the toolbar changes the placed card's title color");
        SaveFrame(camera, texture, canvases, name + "-mod-toolbar");
        Press(ByName<Pressable>(ElementBar(editor).Root, "Reset preview card"));
        Settle();
        Assert(Session(editor).History.Version == version + 2 && Words(Body(element)).Contains("Card") && element.Settings.Mod.Data.Contains("\"Rounded\":true"),
          "a toolbar button changes both settings on the placed card");
        Call(editor, "Undo");
        Call(editor, "UpdateFrames");
        Settle();
        Assert(element.Settings.Mod.Data == white && Words(Body(element)).Contains("Hello"), "one undo restores both fields");
        Call(editor, "Undo");
        Call(editor, "UpdateFrames");
        Settle();
        Assert(element.Settings.Mod.Data == initial && SegmentShown(ElementBar(editor).Root) == 1, "one undo restores the picker");
        Assert(Shown(ScaleField(editor)) && ToolbarButton(editor, "Increase size").IsInteractable()
          && Field<bool>(Session(editor).Frames[IndexOf(editor, element)].Outline, "_handles"),
          "the card has scale controls and handles");
        var canvas = Session(editor);
        var drag = Field<CanvasDragInput>(editor, "_drag");
        int cardIndex = IndexOf(editor, element);
        Rect content = element.Bounds, outline = canvas.ResizeOutline(content);
        Assert(canvas.Frames[cardIndex].Outline.rectTransform.sizeDelta == outline.size
          && outline.width > content.width && outline.height > content.height,
          "the selected frame leaves space for text at the edges");
        Assert(drag.FindTarget(outline.min, out var nw) == cardIndex && nw == LayoutHandle.TopLeft
          && drag.FindTarget(outline.max, out var se) == cardIndex && se == LayoutHandle.BottomRight,
          "the visible handles hit the correct corners of the unpadded element");
        Rect edge = new Rect(0, 0, canvas.ViewWidth, canvas.ViewHeight);
        Assert(canvas.ResizeOutline(edge) == edge, "outlines cannot extend past the viewport");
        Assert(ToolbarModel(editor).CommitScale("75"), "the card can be scaled");
        Call(editor, "UpdateFrames");
        Settle();
        Assert(Mathf.Abs(placedRect.localScale.x - .75f) < .01f, "the body scales with the card");
        SaveFrame(camera, texture, canvases, name + "-mod-scale");
        Press(ByName<Pressable>(ElementBar(editor).Root, "Edit mod element"));
        Assert(mods2.IsOpen && Mathf.Abs(Field<float>(Field<ModPreview>(mods2, "_preview"), "_elementScale") - .75f) < .01f,
          "the editing screen previews the scaled card");
        mods2.Close(false, true);
        Call(editor, "Undo");
        Call(editor, "UpdateFrames");
        Settle();

        CheckScreenSurface(editor, host, element);
        CheckModElementView(editor, host, camera, texture, canvases, name, mods2);
        CheckFreeModScreen(editor, host, camera, texture, canvases, name, mods2, warnings);
        CheckToolbarOnlyElement(editor, host, camera, texture, canvases, name, mods2);

        // The mod goes away: the element keeps its place and settings.
        PreviewCard removedCard = (PreviewCard)element.ToolbarOwner;
        mods.Remove("Preview");
        host.TickLayoutPreview();
        Assert(!removedCard.LayerShown && !removedCard.Context.Shown && host.Surfaces.Elements.Count == 0,
          "unloading a mod hides its last layer and stops tracking it");
        Assert(!element.Drawn && element.Enabled && element.Settings.Mod.Data.Contains("\"Style\":1"), "without its mod the element stays, settings kept");
        Assert(element.Label == (Korean(name) ? "미리보기 카드" : "Preview card"), "it keeps its name: " + element.Label);
        RectTransform elementRect = (RectTransform)typeof(Element.Presentation.Overlay.Elements.OverlayElementTarget)
          .GetProperty("Rect", Private).GetValue(element);
        Select(editor, IndexOf(editor, element));
        Assert(elementRect.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text.Contains("Preview") && label.font != null),
          "the editor names the mod it needs, in the overlay's font");
        SaveFrame(camera, texture, canvases, name + "-mod-missing");
        mods.Add(new ModAssembly("Preview", typeof(PreviewCard).Assembly, () => true));
        host.TickLayoutPreview();
        Assert(element.Drawn, "installing the mod again brings the element back as it was");
        Select(editor, -1);
      }
      finally
      {
        ElementUI.Runtime.ErrorReported -= report;
        host.ModElements = null;
      }
    }

    private static void CheckScreenSurface(OverlayEditorScreen editor, OverlayCanvasHost host, ModOverlayElement element)
    {
      var covers = new KeyViewerCovers(host);
      PreviewCard card = (PreviewCard)element.ToolbarOwner;
      ElementContext<PreviewCardSettings> context = card.Context;
      var panels = editor.NativeExclusions;
      host.Surfaces.SetPanels(panels);
      covers.Tick();
      Assert(context.IsPreview && context.Shown && card.LayerShown && context.ScreenRect.Equals(element.Bounds),
        "the layout editor shows a mod layer at the placed element's screen rectangle");
      int changes = card.ScreenChanges;
      Assert(changes > 0 && card.LastPlace.Shown && card.LastPlace.Rect.Equals(element.Bounds),
        "OnScreenChanged hears where the layer is: " + changes + " " + card.LastPlace.Rect);
      Assert(context.Covers.Count == panels.Count && context.Covers.Any(rect => rect.Contains(editor.ToolbarBounds.center)),
        "the frontmost element leaves the editor's toolbars uncovered");
      IReadOnlyList<Rect> snapshot = context.Covers;
      changes = card.ScreenChanges;
      covers.Tick();
      Assert(ReferenceEquals(snapshot, context.Covers) && card.ScreenChanges == changes,
        "a quiet canvas keeps its cover snapshot, and OnScreenChanged stays quiet");

      Call(editor, "ToggleAddMenu");
      Settle();
      host.Surfaces.SetPanels(editor.NativeExclusions);
      covers.Tick();
      Assert(context.Covers.Any(rect => rect.Contains(PopoverPlacement.ScreenRect(AddMenu(editor)).center)),
        "opening a menu updates the screen layer without moving it");
      Call(editor, "ToggleAddMenu");
      Settle();
      host.Surfaces.SetPanels(editor.NativeExclusions);
      covers.Tick();
      Rect original = element.Bounds;
      var fps = host.LayoutTargets.Single(target => target.Id == "fps");
      Rect moved = new Rect(0, fps.Bounds.center.y - original.height * .5f, original.width, original.height);
      element.SetBounds(moved);
      changes = card.ScreenChanges;
      covers.Tick();
      Assert(context.ScreenRect.Equals(element.Bounds) && !context.ScreenRect.Equals(original)
        && card.ScreenChanges == changes + 1 && card.LastPlace.Rect.Equals(element.Bounds),
        "dragging a mod layer changes its screen position before release, and OnScreenChanged hears it once");
      element.SetBounds(new Rect(0, moved.y, moved.width * .75f, moved.height * .75f));
      covers.Tick();
      Assert(context.ScreenRect.Equals(element.Bounds) && Mathf.Abs(context.ScreenRect.width - original.width * .75f) < 1,
        "scaling a mod layer updates its screen size");
      var layouts = host.LayoutSettings;
      int index = layouts.FindIndex(layout => layout.Id == "fps");
      var text = layouts[index];
      layouts.RemoveAt(index);
      layouts.Add(text);
      host.ApplyOrder();
      Settle();
      covers.Tick();
      Assert(context.Covers.Count > panels.Count && context.Covers.Any(rect => rect.Overlaps(fps.Bounds)),
        "the FPS glyphs cut through a mod layer behind them: " + fps.Bounds + " / " + context.ScreenRect);
      layouts.Remove(text);
      layouts.Insert(index, text);
      host.ApplyOrder();
      element.Apply();
      covers.Tick();
      Assert(context.Covers.Count == panels.Count, "moving text behind a mod layer removes its cutouts");

      // A mod's own change in code (e.Keep) waits while an editor shows the element.
      float scaleBefore = element.Settings.Scale;
      string titleBefore = context.Settings.Title;
      context.Settings.Title = "Kept";
      context.Keep(1.5f);
      element.UpdateSurface(new Rect(1, 1, 10, 10), true, new List<Rect>());
      Assert(element.Settings.Scale == scaleBefore && !element.Settings.Mod.Data.Contains("Kept"),
        "a mod's own settings and scale wait while the layout editor shows its element");

      host.SetVisible(true);
      host.SetLayoutPreview(false);
      covers.Tick();
      Assert(context.Shown && !context.IsPreview && context.Covers.Count == 0, "play has no editor panels");
      element.UpdateSurface(new Rect(2, 2, 10, 10), true, new List<Rect>());
      Assert(Mathf.Approximately(element.Settings.Scale, 1.5f) && element.Settings.Mod.Data.Contains("Kept")
        && Mathf.Approximately(element.EffectiveScale, 1.5f),
        "out of the editor, a mod's own settings and scale go into the layout and the element grows");
      context.Settings.Title = titleBefore;
      context.Keep(scaleBefore);
      element.UpdateSurface(new Rect(3, 3, 10, 10), true, new List<Rect>());
      Assert(element.Settings.Scale == scaleBefore && !element.Settings.Mod.Data.Contains("Kept"), "and back again");
      var settings = new Element.Configuration.ElementSettings { ReduceUiMotion = true };
      var features = new SettingsFeatures
      {
        Updates = new PreviewUpdates(),
        Profiles = PreviewProfiles(settings, new PreviewDialogs()),
        OverlayFonts = () => host.Fonts
      };
      using (var window = new SettingsWindowScreen(settings, Session(editor).Font, () => {}, () => true,
        () => {}, host.Surfaces.SetSettingsOpen, features))
      {
        window.Open();
        covers.Tick();
        Assert(!context.Shown && !card.LayerShown, "the settings window hides the mod layer");
        window.Close();
        covers.Tick();
        Assert(context.Shown && card.LayerShown, "closing settings returns the layer");
      }
      host.SetVisible(false);
      Assert(!context.Shown && !card.LayerShown, "hiding the overlay reaches a layer even without another canvas frame");
      host.SetLayoutPreview(true);
      host.Surfaces.SetPanels(editor.NativeExclusions);
      covers.Tick();
      Assert(context.IsPreview && context.Shown && card.LayerShown, "the layout editor shows the layer outside play");
      element.SetEnabled(false);
      covers.Tick();
      Assert(!context.Shown && !card.LayerShown, "an element switched off hides its layer");
      element.SetEnabled(true);
      covers.Tick();
      Assert(context.Shown && card.LayerShown, "turning an element on restores its layer");
    }

    private static readonly List<Exception> _modScreenErrors = new List<Exception>();

    private static void AssertNoScreenErrors(string what) =>
      Assert(_modScreenErrors.Count == 0, what + " without errors: " + string.Join(" | ", _modScreenErrors.Select(error => error.Message)));

    // An element whose editing screen is written with ElementUI: its views
    // drawn as the column's rows, bound to its settings; each edit an undo
    // step (a drag one step), undo shown on the screen, and Done saving it.
    private static void CheckModElementView(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name, ModEditorScreen mods)
    {
      Select(editor, -1);
      Call(editor, "ToggleAddMenu");
      Settle();
      Press(Rows(AddMenu(editor)).Single(row => row.name == "Add Extension"));
      Press(Rows(Field<ListMenu>(Kind<ModKind>(editor), "_menu").Root).First(row => row.name == "Add Preview/meter"));
      ModOverlayElement meter = host.LayoutTargets.OfType<ModOverlayElement>().Last();
      Assert(mods.IsOpen && mods.Column != null && meter.Class.Info.Key == "meter",
        "the meter opens its own screen");
      Settle();
      string Working() => Field<string>(mods, "_working");
      ModEditorColumn column = mods.Column;
      RectTransform view = column.Root;
      Pressable Row(string name) => ByName<Pressable>(view, name);
      void Next()
      {
        Call(mods, "ApplyPending");
        Settle();
      }
      CheckModColumn(mods, column, "meter");
      AssertNoScreenErrors("the meter's screen shows");
      // Rows past the bottom of the screen scroll into view.
      Rect columnRect = ScreenRectOf(view);
      foreach (Pressable control in view.GetComponentsInChildren<Pressable>(false))
      {
        Rect rect = ScreenRectOf((RectTransform)control.transform);
        Assert(rect.xMin >= columnRect.xMin - .5f && rect.xMax <= columnRect.xMax + .5f && rect.yMax <= columnRect.yMax + .5f,
          "its controls stand in the column: " + control.name + " " + rect);
      }

      // Its cards are the column's headings, its controls the column's rows, 40 tall and 6 apart, the names lined up.
      float scale = Field<EditorFramePanel>(mods, "_frame").Scale;
      TextMeshProUGUI heading = view.GetComponentsInChildren<TextMeshProUGUI>(false).First(label => label.text == L("막대", "Bar"));
      Rect fill = ScreenRectOf((RectTransform)Row("Color " + L("채우기", "Fill")).transform),
        rounded = ScreenRectOf((RectTransform)Row("Switch " + L("둥근 모서리", "Rounded")).transform);
      Assert(Mathf.Abs(fill.height - InspectorRowStyle.Height * scale) < 1 && Mathf.Abs(rounded.height - InspectorRowStyle.Height * scale) < 1
        && Mathf.Abs(fill.yMin - rounded.yMax - InspectorRowStyle.Gap * scale) < 1 && Mathf.Abs(fill.width - ScreenRectOf(view).width) < 1,
        "a card's controls are the column's rows, 40 tall, 6 apart, as wide as the column: " + fill + " / " + rounded);
      Assert(ScreenRectOf(heading.rectTransform).yMin >= fill.yMax - .5f && ScreenRectOf(heading.rectTransform).yMax <= ScreenRectOf(view).yMax + .5f,
        "its title is the heading over them");
      float NameLeft(Pressable row, string label) =>
        ScreenRectOf(row.GetComponentsInChildren<TextMeshProUGUI>().First(text => text.text == label).rectTransform).xMin;
      Assert(Mathf.Abs(NameLeft(Row("Color " + L("채우기", "Fill")), L("채우기", "Fill")) - NameLeft(Row("Switch " + L("둥근 모서리", "Rounded")), L("둥근 모서리", "Rounded"))) < 1,
        "every row's name starts at the same place, with or without what leads it");
      Assert(Shown(Row("Color " + L("채우기", "Fill"))) && Row("Color " + L("채우기", "Fill")).GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.text.StartsWith("#")),
        "Element's color picker is a swatch row with the HEX");
      SaveFrame(camera, texture, canvases, name + "-mod-editor-view");

      SliderDrag slider = ByName<SliderDrag>(view, "Slider " + L("너비", "Width"));
      slider.Dragging(true);
      slider.Moved(.5f, true);
      slider.Moved(.75f, false);
      slider.Dragging(false);
      Assert(Working().Contains("\"Width\":380"), "a slider bound to the settings changes them as it moves: " + Working());
      Press(Row("Switch " + L("둥근 모서리", "Rounded")));
      Assert(Working().Contains("\"Rounded\":false"), "a switch row flips them");
      Press(Row("Step up " + L("눈금", "Ticks")));
      Assert(Working().Contains("\"Ticks\":5"), "a stepper steps them");
      Press(view.GetComponentsInChildren<Pressable>(false).First(option => option.name == "Option " + L("점", "Dots")));
      Assert(Working().Contains("\"Look\":1"), "two choices side by side pick them");
      TMP_InputField heightField = ByName<TMP_InputField>(view, "Number " + L("높이", "Height"));
      heightField.text = "40";
      Assert(Working().Contains("\"Height\":40"), "a number field sets them");
      heightField.DeactivateInputField();

      // A hint by its row.
      PointerArea hover = Row("Switch " + L("둥근 모서리", "Rounded")).GetComponentInParent<PointerArea>();
      hover.OnPointerEnter(null);
      Settle();
      TextMeshProUGUI roundedTip = ByName<TextMeshProUGUI>(ByName<RectTransform>(view, "ElementUI hint"), "Text");
      Assert(Shown(roundedTip) && roundedTip.text == L("막대 양 끝을 둥글게 깎아요.", "Rounds both ends of the bar."),
        "a control's hint shows on hover");
      string misplaced = HintProblem(hover);
      Assert(misplaced == null, "a control's hint shows beside its row, in the column: " + misplaced);
      SaveFrame(camera, texture, canvases, name + "-mod-editor-view-hint");
      hover.OnPointerExit(null);
      Settle();

      // Off until a switch turns it on, then shown.
      Pressable glowColor = Row("Paint " + L("빛 색", "Glow color"));
      TextMeshProUGUI glowName = glowColor.GetComponentsInChildren<TextMeshProUGUI>().First(text => text.text == L("빛 색", "Glow color"));
      Assert(glowName.color.r < .8f, "Element's own row reads muted while it is off: " + glowName.color);
      Assert(!glowColor.IsInteractable() && !Shown(view.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(label => label.text == L("빛은 막대 뒤에 번져요.", "The glow spreads behind the bar."))),
        "a row that is off can't be pressed, and what shows only with the switch on is hidden");
      Press(Row("Switch " + L("빛", "Glow")));
      Settle();
      Assert(glowName.color.r > .9f, "and plain again once on: " + glowName.color);
      Assert(glowColor.IsInteractable() && Shown(view.GetComponentsInChildren<TextMeshProUGUI>(true).First(label => label.text == L("빛은 막대 뒤에 번져요.", "The glow spreads behind the bar."))),
        "turning the switch on lets it be pressed, and shows what goes with it");

      // Element's color picker opens in the column, under a back row naming it, as the text editor's Text color does.
      Press(Row("Color " + L("채우기", "Fill")));
      AssertModTool(mods, column, L("채우기", "Fill"));
      RectTransform color = ByName<RectTransform>(column.ToolRoot, "Color picker");
      Assert(Shown(color) && Mathf.Abs(ScreenRectOf(color).xMax - ScreenRectOf(view).xMax) < 1
        && Mathf.Abs(ScreenRectOf(color).width - Element.Presentation.Ui.ColorPicker.ColorPickerLayout.Column * scale) < 1,
        "a color opens Element's picker ending with the column, as the text editor's color controls do: " + ScreenRectOf(color));
      SaveFrame(camera, texture, canvases, name + "-mod-editor-view-color");
      PressToolBack(mods, column);

      // A list of choices, several choices, the nine points, a font and a shortcut open in the column too.
      Press(Row("Choice " + L("단위", "Unit")));
      AssertModTool(mods, column, L("단위", "Unit"));
      Press(column.ToolRoot.GetComponentsInChildren<Pressable>(false).First(option => option.name == "Option BPM"));
      Assert(Working().Contains("\"Unit\":2"), "a list of choices picks them");
      PressToolBack(mods, column);
      Press(Row("Choices " + L("보일 것", "Show")));
      AssertModTool(mods, column, L("보일 것", "Show"));
      Press(column.ToolRoot.GetComponentsInChildren<Pressable>(false).First(option => option.name == "Option " + L("최대", "Max")));
      Assert(Working().Contains("\"Show\":[true,true,true]"), "several choices turn them on and off: " + Working());
      SaveFrame(camera, texture, canvases, name + "-mod-editor-view-choices");
      PressToolBack(mods, column);
      Assert(Row("Choices " + L("보일 것", "Show")).GetComponentsInChildren<TextMeshProUGUI>().Any(label => label.text == string.Join("·", L("이름", "Name"), L("숫자", "Number"), L("최대", "Max"))),
        "the row says what is on");
      Press(Row("Anchor " + L("이름 위치", "Label at")));
      AssertModTool(mods, column, L("이름 위치", "Label at"));
      Press(column.ToolRoot.GetComponentsInChildren<Pressable>(true).Single(point => point.name == "Grow from " + OverlayGrowth.Top));
      Assert(Working().Contains("\"LabelAt\":1"), "Element's nine-point picker sets them too");
      PressToolBack(mods, column);
      Press(Row("Font " + L("폰트", "Font")));
      AssertModTool(mods, column, L("폰트", "Font"));
      Assert(Shown(ByName<RectTransform>(column.ToolRoot, "Font popover")), "a font opens the font list");
      SaveFrame(camera, texture, canvases, name + "-mod-editor-view-font");
      mods.Escape();
      Next();
      Assert(column.OpenTool == null && mods.IsOpen, "Esc closes the tool first");
      SettlePreview(mods);
      Press(Row("Shortcut " + L("숨기기 키", "Hide key")));
      AssertModTool(mods, column, L("숨기기 키", "Hide key"));
      PressToolBack(mods, column);

      TMP_InputField label = ByName<TMP_InputField>(view, "Text " + L("이름", "Label"));
      label.text = "Hello";
      Assert(Working().Contains("\"Label\":\"Hello\""), "a text field bound to the settings changes them as it is typed");

      // Typing ends before ⌘Z reaches the editor.
      label.DeactivateInputField();
      Settle();
      Call(mods, "Undo");
      Settle();
      PreviewMeter instance = (PreviewMeter)Field<ModPreview>(mods, "_preview").Instance;
      Assert(!Working().Contains("Hello") && instance.Settings.Label == "Meter", "undo puts the settings back: " + Working());
      Assert(label.text == "Meter", "and the screen shows them: " + label.text);
      for (int i = 0; i < 8; i++)
        Call(mods, "Undo");
      Settle();
      Assert(Working().Contains("\"Rounded\":true") && Working().Contains("\"Width\":380"), "each click is its own step: " + Working());
      Call(mods, "Undo");
      Settle();
      Assert(instance.Settings.Width == 240 && instance.Settings.Rounded, "a whole drag is one step: " + instance.Settings.Width);
      Call(mods, "Redo");
      mods.Close(true, true);
      Assert(!mods.IsOpen && meter.Settings.Mod.Data.Contains("\"Width\":380"), "Done saves what the screen changed");
      Select(editor, IndexOf(editor, meter));
      Settle();
      Assert(ElementBar(editor).Visible && Shown(ByName<Pressable>(ElementBar(editor).Root, "Edit mod element"))
        && Shown(ByName<RectTransform>(ElementBar(editor).Root, "Drag element toolbar"))
        && !Shown(ToolbarButton(editor, "Edit element")) && !ToolbarButton(editor, "Increase size").IsInteractable()
        && !Field<bool>(Session(editor).Frames[IndexOf(editor, meter)].Outline, "_handles"),
        "a mod element with a screen and no toolbar of its own gets Element's grip and Edit; the main toolbar has no Edit, its scale waits, no handles");
      // The layout goes on as the checks after these expect it.
      Select(editor, IndexOf(editor, meter));
      Call(editor, "DeleteSelected");
      Select(editor, -1);
    }

    // A screen the mod laid out itself: Element's title, undo, Cancel and
    // Done where it put them; the preview in its part's room; a picker outside
    // a column opening its tool beside it; notices at the top with no header.
    private static void CheckFreeModScreen(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name, ModEditorScreen mods, List<string> warnings)
    {
      Select(editor, -1);
      Call(editor, "ToggleAddMenu");
      Settle();
      Press(Rows(AddMenu(editor)).Single(row => row.name == "Add Extension"));
      Press(Rows(Field<ListMenu>(Kind<ModKind>(editor), "_menu").Root).First(row => row.name == "Add Preview/free"));
      ModOverlayElement free = host.LayoutTargets.OfType<ModOverlayElement>().Last();
      string Working() => Field<string>(mods, "_working");
      Assert(mods.IsOpen && mods.Screen != null && mods.Column == null && free.Class?.Info.Key == "free",
        "a screen the mod laid out opens, with no column: open " + mods.IsOpen + ", screen " + (mods.Screen != null)
          + ", column " + (mods.Column != null) + ", key " + free.Class?.Info.Key + ", drawn " + free.Drawn
          + " | " + string.Join(" | ", _modScreenErrors.Select(error => error.Message)) + " | " + string.Join(" | ", warnings));
      Call(mods, "ApplyPending");
      Settle();
      SettlePreview(mods);
      AssertNoScreenErrors("the free screen shows");
      RectTransform root = mods.Screen.Root;
      float scale = Field<EditorFramePanel>(mods, "_frame").Scale;
      TextMeshProUGUI title = ByName<TextMeshProUGUI>(root, "Editor title");
      Pressable done = ByName<Pressable>(root, "Mod element editor done"), cancel = ByName<Pressable>(root, "Mod element editor cancel"),
        undo = ByName<Pressable>(root, "Undo"), redo = ByName<Pressable>(root, "Redo");
      Assert(title != null && title.text == Strings.ModEditor.Title(name: L("미리보기 자유 화면", "Preview free screen")) && Shown(done) && Shown(cancel) && Shown(undo) && Shown(redo),
        "the mod's own row holds Element's title, undo and redo, Cancel and Done: " + title?.text);
      Assert(!undo.IsInteractable() && !redo.IsInteractable(), "undo and redo wait for a change");
      Rect titleRect = ScreenRectOf(title.rectTransform), doneRect = ScreenRectOf((RectTransform)done.transform);
      Assert(Mathf.Abs(titleRect.xMin - 32 * scale) < 2 && Mathf.Abs(doneRect.xMax - (Screen.width - 32 * scale)) < 2
        && Mathf.Abs(Screen.height - doneRect.yMax - 24 * scale) < 2, "the screen stands where the mod laid it out: " + titleRect + " / " + doneRect);
      Pressable color = ByName<Pressable>(root, "Color " + L("색", "Color"));
      RectTransform holder = Field<RectTransform>(Field<ModPreview>(mods, "_preview"), "_holder");
      Assert(holder != null && color != null, "the preview and the color row are drawn: preview " + (holder != null) + ", controls "
        + string.Join(",", root.GetComponentsInChildren<UnityEngine.UI.Selectable>(false).Select(control => control.name)));
      Rect preview = ModPreviewRect(mods);
      Assert(Shown(color) && preview.xMax <= ScreenRectOf((RectTransform)color.transform).xMin && InsideScreen(preview)
        && Words(PreviewBody(mods)).Contains("Free"), "the preview is drawn in its part's room, left of the controls: " + preview);
      SaveFrame(camera, texture, canvases, name + "-mod-free");

      Press(color);
      Settle();
      Assert(mods.Screen.Host.Root.HasOverlay && Shown(ByName<RectTransform>(root, "Color picker")),
        "a picker outside a column opens its tool in a popover beside it");
      SaveFrame(camera, texture, canvases, name + "-mod-free-color");
      mods.Escape();
      Settle();
      Assert(mods.IsOpen && !mods.Screen.Host.Root.HasOverlay, "Esc closes the popover before the editor");

      // Outside a column a slider is ElementUI's own, drawn in Element's editor look.
      SliderDrag drag = root.GetComponentsInChildren<SliderDrag>(false).FirstOrDefault();
      UnityEngine.UI.Slider plain = root.GetComponentsInChildren<UnityEngine.UI.Slider>(false).FirstOrDefault();
      Assert(drag != null || plain != null, "the screen's slider is drawn: "
        + string.Join(",", root.GetComponentsInChildren<UnityEngine.UI.Selectable>(false).Select(control => control.name)));
      if (drag != null)
        drag.Moved(.5f, true);
      else
        plain.normalizedValue = .5f;
      Settle();
      Assert(Working().Contains("\"Size\":54") && undo.IsInteractable(), "a slider on the screen edits, and undo wakes: " + Working());
      Press(undo);
      Settle();
      Assert(!Working().Contains("\"Size\":54") && redo.IsInteractable(), "Undo takes it back, and Redo wakes: " + Working());
      Press(redo);
      Settle();
      Assert(Working().Contains("\"Size\":54"), "Redo puts it back");

      Press(ByName<Pressable>(root, "Free say"));
      Settle();
      TextMeshProUGUI notice = Field<ScreenPanel>(mods, "_notice").Root.GetComponentsInChildren<TextMeshProUGUI>(false)
        .FirstOrDefault(label => label.text == "Free notice");
      Assert(notice != null && Shown(notice) && InsideScreen(ScreenRectOf(notice.rectTransform)),
        "vm.Notice from the screen shows at its top when it has no header");

      // Previews of other settings: each draws the element as its settings say, and picking one is an edit.
      Call(mods, "ApplyPending");
      Settle();
      string[] drawn = root.GetComponentsInChildren<TextMeshProUGUI>(false).Select(label => label.text).ToArray();
      Assert(Field<System.Collections.IList>(mods, "_variants").Count == 2 && drawn.Contains("Alpha") && drawn.Contains("Beta"),
        "vm.Preview draws the element with other settings: " + string.Join(",", drawn));
      SaveFrame(camera, texture, canvases, name + "-mod-free-variants");
      Press(ByName<Pressable>(root, "Pick Beta"));
      Settle();
      Assert(Working().Contains("\"Label\":\"Beta\"") && Words(PreviewBody(mods)).Contains("Beta"),
        "picking one sets the settings, and the preview follows: " + Working());
      Call(mods, "Undo");
      Settle();
      Assert(!Working().Contains("Beta"), "and it is one undo step");

      Press(ByName<Pressable>(root, "Grow from"));
      Call(mods, "FitPreview");
      GrowPopoverPanel grow = Field<GrowPopoverPanel>(mods, "_grow");
      Assert(grow.Visible && InsideScreen(ScreenRectOf(grow.Root)), "Grow from opens its points wherever the mod put it");
      SaveFrame(camera, texture, canvases, name + "-mod-free-grow");
      mods.Escape();
      Call(mods, "FitPreview");
      Assert(mods.IsOpen && !grow.Visible, "and Esc closes them first");
      Press(done);
      Assert(!mods.IsOpen && free.Settings.Mod.Data.Contains("\"Size\":54"), "Done saves what the screen changed");

      Select(editor, IndexOf(editor, free));
      Settle();
      Assert(ElementBar(editor).Visible && Shown(ByName<Pressable>(ElementBar(editor).Root, "Edit mod element")),
        "an element with a screen and no toolbar of its own gets Element's grip and Edit");
      SaveFrame(camera, texture, canvases, name + "-mod-free-toolbar");
      Call(editor, "DeleteSelected");
      Select(editor, -1);
    }

    // An element with no editing screen: placed at once, its toolbar the
    // mod's with Grow from and no Edit, and nothing opens on Edit.
    private static void CheckToolbarOnlyElement(OverlayEditorScreen editor, OverlayCanvasHost host, Camera camera, RenderTexture texture,
      Canvas[] canvases, string name, ModEditorScreen mods)
    {
      Select(editor, -1);
      Call(editor, "ToggleAddMenu");
      Settle();
      Press(Rows(AddMenu(editor)).Single(row => row.name == "Add Extension"));
      int version = Session(editor).History.Version;
      Press(Rows(Field<ListMenu>(Kind<ModKind>(editor), "_menu").Root).First(row => row.name == "Add Preview/chip"));
      ModOverlayElement chip = host.LayoutTargets.OfType<ModOverlayElement>().Last();
      Assert(!mods.IsOpen && chip.Class.Info.Key == "chip" && Session(editor).History.Version == version + 1,
        "an element without an editing screen is placed at once, one undo step");
      Select(editor, IndexOf(editor, chip));
      Settle();
      RectTransform bar = ElementBar(editor).Root;
      Assert(ElementBar(editor).Visible && ByName<Pressable>(bar, "Edit mod element") == null && Shown(ByName<Pressable>(bar, "Grow from")),
        "its toolbar holds Grow from, and Edit draws nothing without a screen");
      Assert(!Kind<ModKind>(editor).Edit(chip) && !mods.IsOpen, "Edit, a double-click and Enter open nothing");
      SaveFrame(camera, texture, canvases, name + "-mod-chip-toolbar");

      // vm.Poll follows the mod's own state; vm.Notice says something on the status line.
      TextMeshProUGUI status = ByName<TextMeshProUGUI>(bar, "Chip status");
      Assert(status != null && status.text == "One", "the toolbar shows what it polled");
      PreviewChip.Status = "Two";
      Call(editor, "UpdateFrames");
      Settle();
      Assert(ByName<TextMeshProUGUI>(ElementBar(editor).Root, "Chip status").text == "Two", "and follows it");
      PreviewChip.Status = "One";
      Press(ByName<Pressable>(ElementBar(editor).Root, "Chip say"));
      Call(editor, "UpdateFrames");
      Settle();
      Assert(Toolbar(editor).Root.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text == "Preview notice"),
        "vm.Notice from a toolbar shows on the status line");

      // A picker in a toolbar is a small button; its tool opens over the bar, and an edit there is a layout step.
      int beforePick = Session(editor).History.Version;
      Pressable swatch = ByName<Pressable>(ElementBar(editor).Root, "Color ");
      Assert(swatch != null && Shown(swatch) && Mathf.Abs(ScreenRectOf((RectTransform)swatch.transform).height - ScreenRectOf((RectTransform)ByName<Pressable>(ElementBar(editor).Root, "Grow from").transform).height) < 1,
        "a color picker in a toolbar is a button as tall as the bar's");
      Press(swatch);
      Settle();
      ModToolPopover tool = Field<ModToolPopover>(Kind<ModKind>(editor), "_tool");
      Assert(tool.Visible && ByName<RectTransform>(tool.Root, "Color picker") != null && InsideScreen(ScreenRectOf(tool.Root))
        && ScreenRectOf(tool.Root).yMin >= ScreenRectOf(ElementBar(editor).Root).yMax - 1,
        "its tool opens over the bar");
      SaveFrame(camera, texture, canvases, name + "-mod-chip-color");
      TMP_InputField hex = tool.Root.GetComponentsInChildren<TMP_InputField>(false).FirstOrDefault();
      Assert(hex != null, "the color tool has its HEX field");
      hex.text = "FF0000";
      hex.onEndEdit.Invoke(hex.text);
      Settle();
      Assert(chip.Settings.Mod.Data.Contains("\"Tint\"") && chip.Settings.Mod.Data.Contains("\"g\":0.0")
        && Session(editor).History.Version == beforePick + 1,
        "a color picked over the bar changes the element, one undo step: " + chip.Settings.Mod.Data);
      tool.Hide();
      Select(editor, IndexOf(editor, chip));
      Settle();
      bar = ElementBar(editor).Root;
      int before = Session(editor).History.Version;
      Press(ByName<Pressable>(bar, "Grow from"));
      Settle();
      ListMenu points = Field<ListMenu>(Kind<ModKind>(editor), "_grow");
      Assert(points.Visible && InsideScreen(ScreenRectOf(points.Root)), "Grow from opens the nine points by the toolbar");
      SaveFrame(camera, texture, canvases, name + "-mod-chip-grow");
      Pressable corner = points.Root.GetComponentsInChildren<Pressable>(true).Single(point => point.name == "Grow from " + OverlayGrowth.BottomRight);
      bool pressable = corner.IsInteractable();
      Press(corner);
      Settle();
      Assert(chip.Settings.GrowFrom == OverlayGrowth.BottomRight && Session(editor).History.Version == before + 1,
        "a point is where the element grows from, one undo step: " + chip.Settings.GrowFrom + ", version " + before + " → "
          + Session(editor).History.Version + ", pressable " + pressable + ", shown " + points.Visible);
      points.Hide();
      Select(editor, IndexOf(editor, chip));
      Call(editor, "DeleteSelected");
      Select(editor, -1);
    }

    // What is wrong with where the hint of a hovered view (its .Hint area)
    // shows; null when it is centred on the view (or kept on its canvas),
    // right above or below it, and on the canvas.
    internal static string HintProblem(PointerArea area)
    {
      Canvas canvas = area.GetComponentInParent<Canvas>().rootCanvas;
      RectTransform hint = canvas.GetComponentsInChildren<RectTransform>(false).FirstOrDefault(rect => rect.name == "ElementUI hint");
      if (hint == null)
        return "no hint shows";
      Rect room = ScreenRectOf((RectTransform)canvas.transform), view = ScreenRectOf((RectTransform)area.transform), shown = ScreenRectOf(hint);
      // Screen pixels per unit of the screen the hint is in: 6 between hint and view, 4 from the canvas's edges.
      float unit = shown.height / hint.rect.height;
      float centred = Mathf.Clamp(view.center.x - shown.width / 2, room.xMin + 4 * unit, room.xMax - 4 * unit - shown.width);
      bool above = Mathf.Abs(shown.yMin - view.yMax - 6 * unit) < unit, below = Mathf.Abs(view.yMin - shown.yMax - 6 * unit) < unit;
      string where = " (view " + view + ", hint " + shown + ", canvas " + room + ")";
      if (Mathf.Abs(shown.xMin - centred) > unit)
        return "not centred on its view" + where;
      if (!above && !below)
        return "not right above or below its view" + where;
      bool inside = shown.xMin >= room.xMin - unit && shown.xMax <= room.xMax + unit && shown.yMin >= room.yMin - unit && shown.yMax <= room.yMax + unit;
      return inside ? null : "off its canvas" + where;
    }

    // Where the column stands: where the text editor keeps its own (the
    // keypad's column), from under the header, the preview left of it.
    private static void CheckModColumn(ModEditorScreen editor, ModEditorColumn column, string what)
    {
      Settle();
      EditorFramePanel screen = Field<EditorFramePanel>(editor, "_frame");
      Rect shown = ScreenRectOf(column.Root), preview = ModPreviewRect(editor);
      float left = (screen.ContentLeft + screen.ContentWidth - KeypadView.Width) * screen.Scale,
        top = Screen.height - (EditorFramePanel.TopBar + InspectorPanel.Gap) * screen.Scale;
      Assert(Mathf.Abs(shown.xMin - left) < 1 && Mathf.Abs(shown.width - KeypadView.Width * screen.Scale) < 1 && Mathf.Abs(shown.yMax - top) < 1
        && InsideScreen(shown), what + ": the column stands where the text editor's does: " + shown);
      Assert(preview.xMax <= shown.xMin - 20 && InsideScreen(preview), what + ": the preview keeps left of it: " + preview + " / " + shown);
    }

    // A tool a row opened, as the column shows it: the rows give way to a
    // back row naming it, and the tool hangs under it, ending with the column.
    private static void AssertModTool(ModEditorScreen editor, ModEditorColumn column, string tool)
    {
      Settle();
      AssertNoScreenErrors(tool + " opens");
      Pressable back = ByName<Pressable>(column.ToolRoot, "Tool back");
      Assert(column.OpenTool == tool && !Shown(column.Root) && back != null && Shown(back)
        && back.GetComponentsInChildren<TextMeshProUGUI>(false).Any(label => label.text == tool), "the column shows a back row naming " + tool);
      Rect backRect = ScreenRectOf((RectTransform)back.transform), toolRect = ScreenRectOf(column.ToolRoot);
      Assert(Mathf.Abs(toolRect.xMax - ScreenRectOf((RectTransform)column.Root.parent).xMax) < 1
        && Mathf.Abs(backRect.yMax - toolRect.yMax) < 1 && InsideScreen(toolRect), tool + " opens in the column under its back row: " + toolRect);
    }

    private static void PressToolBack(ModEditorScreen editor, ModEditorColumn column)
    {
      Press(ByName<Pressable>(column.ToolRoot, "Tool back"));
      Call(editor, "ApplyPending");
      Settle();
      Assert(column.OpenTool == null && Shown(column.Root), "back brings the rows again");
      SettlePreview(editor);
    }

    // The preview glides back beside the column; the fixture's clock stands still, so it arrives at once.
    private static void SettlePreview(ModEditorScreen editor) => Call(editor, "FitPreview");

    private static string PathOf(Transform transform)
    {
      string path = transform.name + (transform.gameObject.activeSelf ? "" : "(off)");
      for (Transform parent = transform.parent; parent != null; parent = parent.parent)
        path = parent.name + (parent.gameObject.activeSelf ? "" : "(off)") + "/" + path;
      return path;
    }

    private static RectTransform Body(ModOverlayElement element) => Field<ModBodyPanel>(element, "_body").Root;

    private static RectTransform PreviewBody(ModEditorScreen editor) =>
      Field<ModBodyPanel>(Field<ModPreview>(editor, "_preview"), "_body").Root;

    private static string[] Words(RectTransform body) =>
      body == null ? new string[0] : body.GetComponentsInChildren<TextMeshProUGUI>(false).Select(text => text.text).ToArray();

    private static Rect ModPreviewRect(ModEditorScreen editor) =>
      ScreenRectOf(Field<RectTransform>(Field<ModPreview>(editor, "_preview"), "_holder"));

    // The rows shown now stand in the column, keep clear of the preview and
    // of each other, and their words fit. A row is what the player presses
    // or types in, outermost: a switch row, a field, a stepper's − and +, a tab.
    private static void CheckVisibleRows(ModEditorScreen editor, string tab)
    {
      Call(editor, "ApplyPending");
      Settle();
      AssertNoScreenErrors("the " + tab + " tab shows");
      RectTransform root = editor.Column.Root;
      Rect column = ScreenRectOf(root), preview = ModPreviewRect(editor);
      bool Outermost(UnityEngine.UI.Selectable control)
      {
        for (Transform parent = control.transform.parent; parent != null && parent != root; parent = parent.parent)
          if (parent.GetComponent<UnityEngine.UI.Selectable>() != null)
            return false;
        return true;
      }
      RectTransform[] rows = root.GetComponentsInChildren<UnityEngine.UI.Selectable>(false).Where(Outermost)
        .Select(control => (RectTransform)control.transform).ToArray();
      Assert(rows.Length >= 3, "the " + tab + " tab shows its rows: " + rows.Length);
      foreach (RectTransform row in rows)
      {
        Rect rect = ScreenRectOf(row);
        Assert(InsideScreen(rect), tab + ": row fits the screen: " + row.name + " " + rect);
        Assert(!rect.Overlaps(preview), tab + ": row leaves the preview clear: " + row.name);
        Assert(rect.xMin >= column.xMin - .5f && rect.xMax <= column.xMax + .5f, tab + ": row stands in the column: " + PathOf(row) + " " + rect + " / " + column);
      }
      // Rows that only touch don't overlap.
      Rect Inset(RectTransform row)
      {
        Rect rect = ScreenRectOf(row);
        return new Rect(rect.x + .5f, rect.y + .5f, rect.width - 1, rect.height - 1);
      }
      for (int i = 0; i < rows.Length; i++)
        for (int j = i + 1; j < rows.Length; j++)
          Assert(!Inset(rows[i]).Overlaps(Inset(rows[j])), tab + ": rows don't overlap: " + rows[i].name + " / " + rows[j].name);
      foreach (TextMeshProUGUI label in root.GetComponentsInChildren<TextMeshProUGUI>(false))
      {
        label.ForceMeshUpdate();
        Assert(!label.isTextTruncated, tab + ": label fits: " + label.text + " width " + label.rectTransform.rect.width + " needs " + label.GetPreferredValues(label.text, 1000, 36).x + " font " + (label.font != null ? label.font.name : "none") + " size " + label.fontSize);
      }
    }
  }

  // The preview lists its element's mod itself, without UMM.
  internal sealed class PreviewModAssemblies : IModAssemblies
  {
    private readonly List<ModAssembly> _mods = new List<ModAssembly>();

    public int Version { get; private set; }

    public IReadOnlyList<ModAssembly> Current => _mods;

    public List<ElementClass> FindElements(ModAssembly mod, Action<string> report) =>
      ElementClasses.Find(mod.Id, mod.Assembly, report);

    public void Add(ModAssembly mod)
    {
      _mods.Add(mod);
      Version++;
    }

    public void Remove(string id)
    {
      if (_mods.RemoveAll(mod => mod.Id == id) > 0)
        Version++;
    }
  }
}
