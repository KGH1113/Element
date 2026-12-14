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
    // The install as the window sees it, held at each step.
    private sealed class PreviewInstall : IElementNoteModInstall
    {
      public ElementNoteModStep Step { get; set; }
      public long Received { get; set; }
      public long Total { get; set; }
      public int Installs;
      public void Install() { Installs++; Step = ElementNoteModStep.Installing; }
      public void Tick() { }
    }

    // The move window at each step, Korean and English, over a dark game: the
    // mock-up (docs/plans/native-key-viewer/elementnotemod-move.html) to compare by eye.
    private static void CheckElementNoteModMove()
    {
      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      UiTheme.SetHighlight(new ElementSettings().HighlightColor);
      foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
      {
        string tag = language == SystemLanguage.Korean ? "ko" : "en";
        RenderMove(font, language, ElementNoteModStep.Ask, 1280, 720, "elementnotemod-ask-" + tag);
        RenderMove(font, language, ElementNoteModStep.Installing, 1280, 720, "elementnotemod-installing-" + tag);
        RenderMove(font, language, ElementNoteModStep.Installed, 1280, 720, "elementnotemod-installed-" + tag);
        RenderMove(font, language, ElementNoteModStep.Failed, 1280, 720, "elementnotemod-failed-" + tag);
      }
      RenderMove(font, SystemLanguage.English, ElementNoteModStep.Ask, 1920, 1080, "elementnotemod-ask-en-1080");
      RenderMove(font, SystemLanguage.Korean, ElementNoteModStep.Ask, 480, 360, "elementnotemod-ask-ko-small");
      CheckMoveKeys(font);
    }

    private static void RenderMove(TMP_FontAsset font, SystemLanguage language, ElementNoteModStep step, int width, int height, string name)
    {
      RDString.language = language;
      PreviewInstall install = new PreviewInstall { Step = step, Received = 25_270_000, Total = 40_475_000 };
      MoveScreen screen = new MoveScreen(install, font, () => true, () => { });
      screen.Open();
      screen.Model.Sync();
      ElementUI.Runtime.Flush();
      screen.Resize(width, height);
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
      switch (step)
      {
        case ElementNoteModStep.Ask:
          Assert(words.Contains(korean ? "ElementNote 키뷰어가 별도 모드로 옮겨졌어요" : "ElementNote's key viewer moved to its own mod")
            && words.Contains(korean ? "나중에" : "Later") && words.Contains(korean ? "ElementNoteMod 설치" : "Install ElementNoteMod"),
            name + ": the question and its two buttons, in the mock-up's words");
          break;
        case ElementNoteModStep.Installing:
          Assert(words.Contains("24.1 / 38.6 MB") && !words.Contains(korean ? "나중에" : "Later"),
            name + ": the bytes so far and no buttons while installing: " + words.Replace("\n", " | "));
          break;
        case ElementNoteModStep.Installed:
          Assert(words.Contains(korean ? "얼불춤 끄기" : "Quit ADOFAI"), name + ": the restart and Quit ADOFAI");
          break;
        case ElementNoteModStep.Failed:
          Assert(words.Contains(korean ? "다시 시도" : "Try again") && words.Contains(korean ? "닫기" : "Close"),
            name + ": what went wrong, Close and Try again");
          break;
      }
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

    // Enter presses the step's main button, Esc its other one; a running install can't be left.
    private static void CheckMoveKeys(TMP_FontAsset font)
    {
      RDString.language = SystemLanguage.English;
      PreviewInstall install = new PreviewInstall { Step = ElementNoteModStep.Ask };
      int quits = 0;
      MoveScreen screen = new MoveScreen(install, font, () => true, () => quits++);
      screen.Open();
      screen.Model.Primary();
      screen.Model.Sync();
      Assert(install.Installs == 1 && screen.Model.Step == ElementNoteModStep.Installing, "Enter starts the install");
      screen.Model.Secondary();
      Assert(screen.IsOpen, "Esc leaves a running install alone");
      install.Step = ElementNoteModStep.Installed;
      screen.Model.Sync();
      screen.Model.Primary();
      Assert(quits == 1, "Enter on the last step quits the game");
      screen.Model.Secondary();
      Assert(!screen.IsOpen, "Esc closes the window (Later)");
      install.Step = ElementNoteModStep.Failed;
      screen.Open();
      screen.Model.Primary();
      Assert(install.Installs == 2, "Enter after a failure tries again");
      screen.Close();
    }
  }
}
