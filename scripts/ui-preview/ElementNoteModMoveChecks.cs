using System;
using System.IO;
using Element.Application.ElementNoteMod;
using Element.Configuration;
using Element.Presentation.ElementNoteMod;
using Element.Presentation.Ui.Theme;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Element.Editor
{
  public static partial class SettingsPreview
  {
    // The install as the window sees it, held at one moment, counting what its buttons asked for.
    private sealed class PreviewInstall : IElementNoteModInstall
    {
      public ElementNoteModStep Step { get; set; }
      public ElementNoteModStage Stage { get; set; }
      public int Attempt { get; set; }
      public bool Again { get; set; }
      public long Received { get; set; }
      public long Total { get; set; } = 40_475_000;
      public ElementNoteModFailure Failure { get; set; }
      public bool CanCancel => Step == ElementNoteModStep.Installing && Stage != ElementNoteModStage.Unpacking;
      public bool HadHand { get; set; } = true;
      public bool HadFoot { get; set; } = true;
      public int Installs, Resumes, Cancels, Resaves, Quits;
      public void Install() { Installs++; Step = ElementNoteModStep.Installing; Stage = ElementNoteModStage.Connecting; Failure = null; }
      public void Resume() { Resumes++; Step = ElementNoteModStep.Installing; Stage = ElementNoteModStage.Downloading; Failure = null; }
      public void Cancel() { if (CanCancel) { Cancels++; Step = ElementNoteModStep.Ask; } }
      public void Resave() { Resaves++; }
      public void Quit() { Quits++; }
      public void Tick() { }
    }

    // One moment of the window, as the mock-up's gallery names it.
    private sealed class MoveFrame
    {
      public string Name;
      public Action<PreviewInstall> Set;
      public string[] Korean, English;
    }

    private const long Package = 40_475_000;

    // The move window at every step and every failure, Korean and English, over a dark
    // game: the approved prototype (https://claude.ai/artifact/9apPaBVhK2MpAXH2hjav9n,
    // docs/plans/native-key-viewer/elementnotemod-install-window.html) to compare by eye.
    private static void CheckElementNoteModMove()
    {
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      UiTheme.SetHighlight(new ElementSettings().HighlightColor);
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        bool korean = language == SystemLanguage.Korean;
        foreach (MoveFrame frame in MoveFrames())
          RenderMove(font, language, frame, 1280, 720, "elementnotemod-" + frame.Name + "-" + (korean ? "ko" : "en"));
      }
      MoveFrame[] frames = MoveFrames();
      RenderMove(font, SystemLanguage.English, frames[0], 1920, 1080, "elementnotemod-ask-en-1080");
      RenderMove(font, SystemLanguage.Korean, frames[0], 480, 360, "elementnotemod-ask-ko-small");
      RenderMove(font, SystemLanguage.Korean, Array.Find(frames, f => f.Name == "interrupted"), 480, 360, "elementnotemod-interrupted-ko-small");
      CheckMoveKeys(font);
    }

    private static MoveFrame[] MoveFrames() =>
      new[]
      {
        Frame("ask", i => { }, new[] { "ElementNote 키뷰어가", "ElementNoteMod 받기", "키뷰어를 쓰던 자리에", "손 · 발", "나중에", "ElementNoteMod 설치" }, new[] { "moved to ElementNoteMod", "Later", "Install ElementNoteMod" }),
        Frame("connecting", i => Installing(i, ElementNoteModStage.Connecting, 0), new[] { "ElementNoteMod 설치 중", "연결 중", "GitHub", "인터넷", "이 컴퓨터", "취소" }, new[] { "Connecting", "Internet", "This computer", "Cancel" }),
        Frame("downloading", i => Installing(i, ElementNoteModStage.Downloading, .624), new[] { "24.1 / 38.6 MB", "취소" }, new[] { "24.1 / 38.6 MB" }),
        Frame("reconnecting", i => { Installing(i, ElementNoteModStage.Reconnecting, .624); i.Attempt = 1; }, new[] { "다시 연결 중 1/2" }, new[] { "Reconnecting 1/2" }),
        Frame("unpacking", i => Installing(i, ElementNoteModStage.Unpacking, 1), new[] { "넣는 중" }, new[] { "Unpacking" }),
        Frame("installed", i => { i.Step = ElementNoteModStep.Installed; i.Received = Package; }, new[] { "얼불춤을 다시 켜주세요", "38.6 MB", "계속하기", "얼불춤 끄기" }, new[] { "Please restart ADOFAI", "Continue", "Quit ADOFAI" }),
        Failed("offline", ElementNoteModProblem.Offline, 0, ElementNoteModStage.Connecting, new[] { "인터넷이 끊겨 있어요", "연결되면 바로 이어서 받아요", "연결 없음", "닫기" }, new[] { "You're offline", "No network" }),
        Failed("blocked", ElementNoteModProblem.SiteBlocked, 0, ElementNoteModStage.Connecting, new[] { "GitHub에 들어가지 못했어요", "다시 시도" }, new[] { "Couldn't reach GitHub", "Try again" }),
        Failed("clock", ElementNoteModProblem.ClockWrong, 0, ElementNoteModStage.Connecting, new[] { "컴퓨터 시계가 맞지 않아요", "시계" }, new[] { "Your computer's clock is off", "Clock" }),
        Failed("interrupted", ElementNoteModProblem.Interrupted, .624, ElementNoteModStage.Downloading, new[] { "받는 중에 연결이 끊겼어요", "24.1 MB까지 받아 두었어요", "이어 받기" }, new[] { "The download was cut off", "24.1 MB is saved", "Resume" }),
        Frame("trouble", i => Fail(i, new ElementNoteModFailure(ElementNoteModProblem.SiteTrouble) { RetryAt = DateTime.UtcNow.AddSeconds(160.5), Stage = ElementNoteModStage.Connecting }, 0), new[] { "GitHub에 잠깐 문제가 생겼어요", "2분 41초 뒤에 다시 받을 수 있어요", "다시 시도 2:41" }, new[] { "GitHub is having trouble", "Try again 2:41" }),
        Failed("missing", ElementNoteModProblem.NotPublished, 0, ElementNoteModStage.Connecting, new[] { "아직 ElementNoteMod가 올라오지 않았어요", "닫기" }, new[] { "ElementNoteMod isn't out yet", "Close" }),
        Failed("mismatch", ElementNoteModProblem.NoMatchingVersion, 0, ElementNoteModStage.Connecting, new[] { "이 Element에 맞는 파일이 아직 없어요" }, new[] { "No ElementNoteMod fits this Element yet" }),
        Failed("old", ElementNoteModProblem.ElementTooOld, 0, ElementNoteModStage.Connecting, new[] { "Element를 업데이트하면 받을 수 있어요", "얼불춤 끄기" }, new[] { "Update Element to get it", "Quit ADOFAI" }),
        Failed("damaged", ElementNoteModProblem.Damaged, 1, ElementNoteModStage.Checking, new[] { "받은 파일이 망가져 있었어요", "받은 파일", "다시 받기" }, new[] { "The download arrived broken", "Download again" }),
        Frame("disk", i => Fail(i, new ElementNoteModFailure(ElementNoteModProblem.DiskFull) { NeededBytes = 120L * 1024 * 1024, Drive = "C", Stage = ElementNoteModStage.Connecting }, 0), new[] { "저장 공간이 모자라요", "C 드라이브를 120 MB 비우면 설치할 수 있어요", "C 드라이브" }, new[] { "Not enough space", "Free up 120 MB on drive C to install", "Drive C" }),
        Failed("locked", ElementNoteModProblem.FolderLocked, 0, ElementNoteModStage.Connecting, new[] { "Mods 폴더에 파일을 넣을 수 없어요", "Mods 폴더" }, new[] { "Files can't go into the Mods folder", "Mods folder" }),
        Failed("antivirus", ElementNoteModProblem.AntivirusRemoved, 1, ElementNoteModStage.Unpacking, new[] { "백신이 ElementNoteMod 파일을 지웠어요", "백신" }, new[] { "Your antivirus removed ElementNoteMod", "Antivirus" }),
        Failed("layout", ElementNoteModProblem.LayoutNotSaved, 1, ElementNoteModStage.Unpacking, new[] { "ElementNoteMod를 설치했어요", "키뷰어 위치를 저장하지 못했어요", "위치만 다시 저장할 수 있어요", "계속하기", "위치 다시 저장" }, new[] { "ElementNoteMod is installed", "Save again" }),
        Frame("other", i => Fail(i, new ElementNoteModFailure(ElementNoteModProblem.Unknown) { Details = "Downloading: IOException: The pipe broke.", Stage = ElementNoteModStage.Downloading }, .3), new[] { "ElementNoteMod를 설치하지 못했어요", "오류 내용을 복사해서 물어볼 수 있어요" }, new[] { "Couldn't install ElementNoteMod" }),
      };

    private static MoveFrame Frame(string name, Action<PreviewInstall> set, string[] korean, string[] english) =>
      new MoveFrame { Name = name, Set = set, Korean = korean, English = english };

    private static MoveFrame Failed(string name, ElementNoteModProblem problem, double fraction, ElementNoteModStage stage, string[] korean, string[] english) =>
      Frame(name, i => Fail(i, new ElementNoteModFailure(problem) { Stage = stage }, fraction), korean, english);

    private static void Installing(PreviewInstall install, ElementNoteModStage stage, double fraction)
    {
      install.Step = ElementNoteModStep.Installing;
      install.Stage = stage;
      install.Received = (long)(Package * fraction);
    }

    private static void Fail(PreviewInstall install, ElementNoteModFailure failure, double fraction)
    {
      failure.Received = (long)(Package * fraction);
      failure.Total = Package;
      install.Step = ElementNoteModStep.Failed;
      install.Failure = failure;
      install.Received = failure.Received;
    }

    private static void RenderMove(TMP_FontAsset font, SystemLanguage language, MoveFrame frame, int width, int height, string name)
    {
      RDString.language = language;
      PreviewInstall install = new PreviewInstall();
      frame.Set(install);
      // Still motion: the route stands where its bytes put it, nothing pulses or shakes.
      MoveScreen screen = new MoveScreen(install, font, () => true, "Element (ui-check)", true);
      screen.Open();
      screen.Model.Sync();
      ElementUI.Runtime.Flush();
      screen.Resize(width, height);
      ElementUI.Runtime.Flush();
      Canvas canvas = screen.Root.GetComponent<Canvas>();
      Assert(canvas.sortingOrder > 32760, "the move window stands above the settings window");
      Assert(screen.Root.GetComponent<GraphicRaycaster>() != null, "the move window takes the clicks, not the game under it");
      RectTransform card = screen.Card;
      Assert(card.rect.width * canvas.scaleFactor <= width - 31 && card.rect.height * canvas.scaleFactor <= height - 31,
        name + ": the card fits the screen");
      string words = "";
      foreach (TextMeshProUGUI text in card.GetComponentsInChildren<TextMeshProUGUI>())
      {
        text.ForceMeshUpdate();
        Assert(!text.isTextTruncated, name + ": the words fit: " + text.text);
        words += text.text + "\n";
      }
      bool korean = language == SystemLanguage.Korean;
      if (korean)
        CheckWordBreaks(card, name);
      foreach (string expected in korean ? frame.Korean : frame.English)
        Assert(words.Contains(expected), name + ": shows \"" + expected + "\": " + words.Replace("\n", " | "));
      CheckMoveButtons(screen, install, name);
      UiTidyAudit.Inspect(name);
      GameObject cameraRoot = new GameObject("Move preview camera", typeof(Camera));
      Camera camera = cameraRoot.GetComponent<Camera>();
      camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.11f, .14f, .2f);
      RenderTexture target = new RenderTexture(width, height, 24);
      camera.targetTexture = target;
      canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
      Canvas.ForceUpdateCanvases();
      camera.Render();
      RenderTexture.active = target;
      Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
      image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
      File.WriteAllBytes(Path.Combine(_output, name + ".png"), image.EncodeToPNG());
      RenderTexture.active = null;
      Object.DestroyImmediate(image); camera.targetTexture = null; Object.DestroyImmediate(target); Object.DestroyImmediate(cameraRoot);
      screen.Close();
      Assert(!screen.IsOpen && screen.Root == null, name + ": closing takes the window apart");
    }

    // Each step shows its buttons and no others: the main one on the right, the copy button only when the error can't be named.
    private static void CheckMoveButtons(MoveScreen screen, PreviewInstall install, string name)
    {
      bool main = Shown(screen, "Main"), other = Shown(screen, "Other"), copy = Shown(screen, "Copy");
      ElementNoteModProblem? problem = install.Step == ElementNoteModStep.Failed ? install.Failure?.Problem : null;
      bool installing = install.Step == ElementNoteModStep.Installing;
      bool unpacking = installing && install.Stage == ElementNoteModStage.Unpacking;
      Assert(main == !(installing || problem == ElementNoteModProblem.Offline),
        name + ": a main button except while installing and while waiting for the network");
      Assert(other == !(unpacking || problem is ElementNoteModProblem.NotPublished or ElementNoteModProblem.NoMatchingVersion),
        name + ": the other button except while unpacking and where closing is the main one");
      Assert(copy == (problem == ElementNoteModProblem.Unknown), name + ": the copy button only for an error the window can't name");
    }

    private static bool Shown(MoveScreen screen, string control)
    {
      foreach (Selectable selectable in screen.Card.GetComponentsInChildren<Selectable>())
        if (selectable.name == control && selectable.gameObject.activeInHierarchy)
          return true;
      return false;
    }

    // Korean lines end at a space, never inside a word, and the game's own text keeps its rule.
    private static void CheckWordBreaks(RectTransform card, string name)
    {
      foreach (TextMeshProUGUI text in card.GetComponentsInChildren<TextMeshProUGUI>())
      {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;
        for (int line = 0; line < info.lineCount - 1; line++)
        {
          int last = info.lineInfo[line].lastCharacterIndex;
          string words = text.text;
          bool atSpace = char.IsWhiteSpace(info.characterInfo[last].character)
            || (last + 1 < words.Length && char.IsWhiteSpace(words[last + 1]));
          Assert(atSpace, name + ": a Korean line breaks between words: …" + words.Substring(System.Math.Max(0, last - 4), System.Math.Min(8, words.Length - System.Math.Max(0, last - 4))) + "…");
        }
      }
      Assert(!TMP_Settings.useModernHangulLineBreakingRules, name + ": the game's own text keeps its line breaking");
    }

    // Enter presses the step's main button, Esc its other one; a download can be cancelled, unpacking can't be left.
    private static void CheckMoveKeys(TMP_FontAsset font)
    {
      RDString.language = SystemLanguage.English;
      PreviewInstall install = new PreviewInstall();
      MoveScreen screen = new MoveScreen(install, font, () => true, "Element (ui-check)", true);
      screen.Open();
      screen.Model.Primary();
      Assert(install.Installs == 1 && install.Step == ElementNoteModStep.Installing, "Enter starts the install");
      install.Stage = ElementNoteModStage.Downloading;
      screen.Model.Sync();
      screen.Model.Secondary();
      Assert(install.Cancels == 1 && install.Step == ElementNoteModStep.Ask && screen.IsOpen, "Esc cancels a download and asks again");
      Installing(install, ElementNoteModStage.Unpacking, 1);
      screen.Model.Sync();
      screen.Model.Secondary();
      Assert(install.Cancels == 1 && screen.IsOpen, "Esc leaves the unpacking alone");
      Fail(install, new ElementNoteModFailure(ElementNoteModProblem.Interrupted), .5);
      screen.Model.Sync();
      screen.Model.Primary();
      Assert(install.Resumes == 1, "Enter after a dropped connection goes on from where it stopped");
      Fail(install, new ElementNoteModFailure(ElementNoteModProblem.SiteTrouble) { RetryAt = DateTime.UtcNow.AddMinutes(2) }, 0);
      screen.Model.Sync();
      screen.Model.Primary();
      Assert(install.Installs == 1, "Enter waits out GitHub's wait");
      Fail(install, new ElementNoteModFailure(ElementNoteModProblem.LayoutNotSaved), 1);
      screen.Model.Sync();
      screen.Model.Primary();
      Assert(install.Resaves == 1, "Enter saves the viewers again");
      install.Step = ElementNoteModStep.Installed;
      install.Failure = null;
      screen.Model.Sync();
      screen.Model.Primary();
      Assert(install.Quits == 1, "Enter on the last step quits the game");
      screen.Model.Secondary();
      Assert(!screen.IsOpen, "Esc on the last step goes back to the game");
      Fail(install, new ElementNoteModFailure(ElementNoteModProblem.NotPublished), 0);
      screen.Open();
      screen.Model.Primary();
      Assert(!screen.IsOpen, "Enter closes a window that has only Close");
      install.Step = ElementNoteModStep.Ask;
      install.Failure = null;
      screen.Open();
      screen.Model.Secondary();
      Assert(!screen.IsOpen, "Esc puts the question off");
    }
  }
}
