using System;
using System.IO;
using Element.Application.ElementNoteMod;
using Element.Configuration;
using Element.Presentation.ElementNoteMod;
using Element.Presentation.Localization;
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
      public Func<string[]> Words;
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
        Frame("ask", i => { }, () => new[] { Strings.ElementNoteMod.Titles.Ask, Strings.ElementNoteMod.Steps.Download, Strings.ElementNoteMod.Steps.Viewers, Strings.ElementNoteMod.Status.HandAndFoot, Strings.ElementNoteMod.Buttons.Later, Strings.ElementNoteMod.Buttons.Install }),
        Frame("connecting", i => Installing(i, ElementNoteModStage.Connecting, 0), () => new[] { Strings.ElementNoteMod.Titles.Installing, Strings.ElementNoteMod.Status.Connecting, "GitHub", Strings.ElementNoteMod.Places.Internet, Strings.ElementNoteMod.Places.ThisComputer, Strings.Common.Cancel }),
        Frame("downloading", i => Installing(i, ElementNoteModStage.Downloading, .624), () => new[] { Strings.ElementNoteMod.Status.Received(received: "24.1", total: "38.6"), Strings.Common.Cancel }),
        Frame("reconnecting", i => { Installing(i, ElementNoteModStage.Reconnecting, .624); i.Attempt = 1; }, () => new[] { Strings.ElementNoteMod.Status.Reconnecting(1) }),
        Frame("retrying", i => { Installing(i, ElementNoteModStage.Downloading, .624); i.Again = true; }, () => new[] { Strings.ElementNoteMod.Status.ReceivedAgain(received: "24.1", total: "38.6") }),
        Frame("unpacking", i => Installing(i, ElementNoteModStage.Unpacking, 1), () => new[] { Strings.ElementNoteMod.Status.Unpacking }),
        Frame("installed", i => { i.Step = ElementNoteModStep.Installed; i.Received = Package; }, () => new[] { Strings.ElementNoteMod.Titles.Restart, Strings.ElementNoteMod.Status.Size("38.6"), Strings.ElementNoteMod.Buttons.Continue, Strings.ElementNoteMod.Buttons.Quit }),
        Failed("offline", ElementNoteModProblem.Offline, 0, ElementNoteModStage.Connecting, () => new[] { Strings.ElementNoteMod.Failures.Offline, Strings.ElementNoteMod.Advice.Offline, Strings.ElementNoteMod.Places.NoNetwork, Strings.Common.Close }),
        Failed("blocked", ElementNoteModProblem.SiteBlocked, 0, ElementNoteModStage.Connecting, () => new[] { Strings.ElementNoteMod.Failures.SiteBlocked, Strings.ElementNoteMod.Advice.SiteBlocked, Strings.ElementNoteMod.Buttons.Retry }),
        Failed("clock", ElementNoteModProblem.ClockWrong, 0, ElementNoteModStage.Connecting, () => new[] { Strings.ElementNoteMod.Failures.ClockWrong, Strings.ElementNoteMod.Advice.ClockWrong, Strings.ElementNoteMod.Places.Clock }),
        Failed("interrupted", ElementNoteModProblem.Interrupted, .624, ElementNoteModStage.Downloading, () => new[] { Strings.ElementNoteMod.Failures.Interrupted, Strings.ElementNoteMod.Advice.Interrupted("24.1"), Strings.ElementNoteMod.Buttons.Resume }),
        Frame("trouble", i => Fail(i, new ElementNoteModFailure(ElementNoteModProblem.SiteTrouble) { RetryAt = DateTime.UtcNow.AddSeconds(160.5), Stage = ElementNoteModStage.Connecting }, 0), () => new[] { Strings.ElementNoteMod.Failures.SiteTrouble, Strings.ElementNoteMod.Times.MinutesAndSeconds(minutes: 2, seconds: 41), Strings.ElementNoteMod.Buttons.RetryIn("2:41") }),
        Failed("missing", ElementNoteModProblem.NotPublished, 0, ElementNoteModStage.Connecting, () => new[] { Strings.ElementNoteMod.Failures.NotPublished, Strings.ElementNoteMod.Advice.NotPublished, Strings.Common.Close }),
        Failed("mismatch", ElementNoteModProblem.NoMatchingVersion, 0, ElementNoteModStage.Connecting, () => new[] { Strings.ElementNoteMod.Failures.NoMatchingVersion, Strings.ElementNoteMod.Advice.NoMatchingVersion }),
        Failed("old", ElementNoteModProblem.ElementTooOld, 0, ElementNoteModStage.Connecting, () => new[] { Strings.ElementNoteMod.Failures.ElementTooOld, Strings.ElementNoteMod.Advice.ElementTooOld, Strings.ElementNoteMod.Buttons.Quit }),
        Failed("damaged", ElementNoteModProblem.Damaged, 1, ElementNoteModStage.Checking, () => new[] { Strings.ElementNoteMod.Failures.Damaged, Strings.ElementNoteMod.Places.DownloadedFile, Strings.ElementNoteMod.Buttons.Redownload }),
        Frame("disk", i => Fail(i, new ElementNoteModFailure(ElementNoteModProblem.DiskFull) { NeededBytes = 120L * 1024 * 1024, Drive = "C", Stage = ElementNoteModStage.Connecting }, 0), () => new[] { Strings.ElementNoteMod.Failures.DiskFull, Strings.ElementNoteMod.Advice.DiskFullDrive(amount: "120", drive: "C"), Strings.ElementNoteMod.Places.Drive("C") }),
        Failed("locked", ElementNoteModProblem.FolderLocked, 0, ElementNoteModStage.Connecting, () => new[] { Strings.ElementNoteMod.Failures.FolderLocked, Strings.ElementNoteMod.Advice.FolderLockedWindows, Strings.ElementNoteMod.Places.ModsFolder }),
        Failed("antivirus", ElementNoteModProblem.AntivirusRemoved, 1, ElementNoteModStage.Unpacking, () => new[] { Strings.ElementNoteMod.Failures.AntivirusRemoved, Strings.ElementNoteMod.Advice.AntivirusRemoved, Strings.ElementNoteMod.Places.Antivirus }),
        Failed("layout", ElementNoteModProblem.LayoutNotSaved, 1, ElementNoteModStage.Unpacking, () => new[] { Strings.ElementNoteMod.Titles.Installed, Strings.ElementNoteMod.Failures.LayoutNotSaved, Strings.ElementNoteMod.Advice.LayoutNotSaved, Strings.ElementNoteMod.Buttons.Continue, Strings.ElementNoteMod.Buttons.Resave }),
        Frame("other", i => Fail(i, new ElementNoteModFailure(ElementNoteModProblem.Unknown) { Details = "Downloading: IOException: The pipe broke.", Stage = ElementNoteModStage.Downloading }, .3), () => new[] { Strings.ElementNoteMod.Failures.Unknown, Strings.ElementNoteMod.Advice.Unknown }),
      };

    private static MoveFrame Frame(string name, Action<PreviewInstall> set, Func<string[]> words) =>
      new MoveFrame { Name = name, Set = set, Words = words };

    private static MoveFrame Failed(string name, ElementNoteModProblem problem, double fraction, ElementNoteModStage stage, Func<string[]> words) =>
      Frame(name, i => Fail(i, new ElementNoteModFailure(problem) { Stage = stage }, fraction), words);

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
      foreach (string expected in frame.Words())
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
