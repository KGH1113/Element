using System;
using UnityEngine;
using UnityEngine.UI;

namespace Element.Infrastructure.Game.Hud;

/// <summary>
/// One of the level editor's buttons at the bottom right, Otto or No Fail:
/// its picture is the piece. The game takes them away with the HUD, and
/// while a level plays itself when the editor hides its UI for that.
/// </summary>
internal sealed class EditorButtonPiece : HudPiece
{
  private readonly Func<scnEditor, Image> _picture;

  /// <param name="picture">The button's picture on the editor's screen.</param>
  public EditorButtonPiece(string id, Func<scnEditor, Image> picture)
    : base(id) => _picture = picture;

  private static Image Picture(RectTransform root) => root != null ? root.GetComponent<Image>() : null;

  protected override RectTransform FindRoot()
  {
    scnEditor editor = scnEditor.instance;
    Image picture = editor != null ? _picture(editor) : null;
    return picture != null ? picture.rectTransform : null;
  }

  protected override bool Shows(RectTransform root) => root.gameObject.activeSelf;

  protected override bool DrawnNow(RectTransform root)
  {
    Image picture = Picture(root);
    return picture != null && picture.enabled;
  }

  protected override bool TryGetContent(RectTransform root, out Rect world)
  {
    world = WorldRect(root);
    return true;
  }

  protected override Graphic CopySource(RectTransform root) => Picture(root);
}
