using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Element.Editor
{
  // UI_PREVIEW_ONLY=keyviewer-play ./scripts/run.sh ui-check
  // TMP creates the actual caret only in Play Mode. SessionState carries
  // this request across the domain reload that clears our static fields.
  public static partial class SettingsPreview
  {
    private const string PlayFlag = "Element.UiPreview.PlayCheck", PlayDeadline = "Element.UiPreview.PlayDeadline";
    private const float PlaySeconds = 90;

    private static IEnumerator<int> _playFrames;

    private static IEnumerable<int> PlayViewerFrames()
    {
      foreach (int frame in ViewerColumnFrames(SystemLanguage.Korean, 1920, 1080, "kv-play-ko", true))
        yield return frame;
      foreach (int frame in ViewerColumnFrames(SystemLanguage.English, 1280, 720, "kv-play-en", true))
        yield return frame;
      Assert(_uiErrors.Count == 0, "the Play Mode inspector reported no ElementUI errors");
      Debug.Log("UI_PREVIEW_PARTIAL " + _checks + " assertions, Play Mode key viewer caret");
    }

    public static void StartPlayCheck()
    {
      SessionState.SetBool(PlayFlag, true);
      SessionState.SetFloat(PlayDeadline, (float)EditorApplication.timeSinceStartup + PlaySeconds);
      PlayWatch();
      // Let Unity run its startup callbacks first. On a fresh checkout
      // Search can only create its initial index before play mode begins.
      EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void ResumePlayCheck()
    {
      if (SessionState.GetBool(PlayFlag, false))
        PlayWatch();
    }

    private static void PlayWatch()
    {
      EditorApplication.update -= PlayUpdate;
      EditorApplication.update += PlayUpdate;
    }

    private static void PlayUpdate()
    {
      if (!SessionState.GetBool(PlayFlag, false))
        return;
      if (EditorApplication.timeSinceStartup >= SessionState.GetFloat(PlayDeadline, 0))
      {
        Debug.LogError("UI_PREVIEW_PLAY_TIMEOUT");
        PlayExit(1);
        return;
      }
      if (!UnityEngine.Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
        return;
      int code = 0;
      try
      {
        if (_playFrames == null)
          RenderAll();
        else if (Time.frameCount == _playFrames.Current)
          return;
        Assert(_playFrames != null, "Play Mode requested the key viewer checks");
        if (_playFrames.MoveNext())
        {
          EditorApplication.QueuePlayerLoopUpdate();
          return;
        }
        Debug.Log("UI_PREVIEW_PLAY_OK");
      }
      catch (Exception error)
      {
        Debug.LogException(error);
        Debug.LogError("UI_PREVIEW_PLAY_FAILED " + error.Message);
        code = 1;
      }
      PlayExit(code);
    }

    private static void PlayExit(int code)
    {
      SessionState.SetBool(PlayFlag, false);
      EditorApplication.update -= PlayUpdate;
      _playFrames?.Dispose();
      _playFrames = null;
      EditorApplication.Exit(code);
    }
  }
}
