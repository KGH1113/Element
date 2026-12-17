namespace Element.Presentation.ElementNoteMod;

/// <summary>What one of the window's buttons does; each step shows at most one other button and one main one.</summary>
internal enum MoveAction
{
  None,
  Later,
  Install,
  Cancel,
  Close,
  Continue,
  Retry,
  Resume,
  Redownload,
  Quit,
  Resave,
}
