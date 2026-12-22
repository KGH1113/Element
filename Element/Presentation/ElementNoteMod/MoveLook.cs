using Element.Application.ElementNoteMod;
using Element.Presentation.Ui.Graphics;
using Common = Element.Presentation.Localization.Strings.Common;
using T = Element.Presentation.Localization.Strings.ElementNoteMod;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// What the move window shows for a moment of the install: one rule for
/// every step and every failure. The three rows say where the install is;
/// the first row opens onto the route GitHub → the internet → this computer
/// while it downloads, and a failure marks the stop or the stretch of line
/// where it broke, says what happened and offers one fix.
/// </summary>
internal static class MoveLook
{
  public const int Download = 0,
    Viewers = 1,
    Restart = 2;

  public const int GitHub = 0,
    Internet = 1,
    Computer = 2;

  // Where the line breaks when GitHub itself couldn't be reached: between it and the internet.
  private const float BeforeInternet = .25f;

  /// <summary>Whether the badge shows the check: ElementNoteMod is in.</summary>
  public static bool Installed(in MoveSnapshot now) =>
    now.Step == ElementNoteModStep.Installed || now.Problem == ElementNoteModProblem.LayoutNotSaved;

  public static string Title(in MoveSnapshot now) =>
    now.Step switch
    {
      ElementNoteModStep.Installing => T.Titles.Installing,
      ElementNoteModStep.Installed => T.Titles.Restart,
      ElementNoteModStep.Failed => now.Problem == ElementNoteModProblem.LayoutNotSaved
        ? T.Titles.Installed
        : T.Titles.Stopped,
      _ => T.Titles.Ask,
    };

  public static MoveRowState Row(in MoveSnapshot now, int row)
  {
    switch (now.Step)
    {
      case ElementNoteModStep.Installing:
        return row == Download ? MoveRowState.Active : MoveRowState.Idle;
      case ElementNoteModStep.Installed:
        return row == Restart ? MoveRowState.Active : MoveRowState.Done;
      case ElementNoteModStep.Failed:
        if (now.Problem == ElementNoteModProblem.LayoutNotSaved)
          return row == Download ? MoveRowState.Done
            : row == Viewers ? MoveRowState.Bad
            : MoveRowState.Idle;
        return row == Download ? MoveRowState.Bad : MoveRowState.Idle;
      default:
        return MoveRowState.Idle;
    }
  }

  public static UiIconKind RowIcon(in MoveSnapshot now, int row) =>
    Row(now, row) switch
    {
      MoveRowState.Done => UiIconKind.Check,
      MoveRowState.Bad => UiIconKind.Close,
      _ => row == Download ? UiIconKind.Download
      : row == Viewers ? UiIconKind.Spot
      : UiIconKind.Reset,
    };

  public static string RowText(in MoveSnapshot now, int row) =>
    Row(now, row) == MoveRowState.Bad ? MoveWords.Title(now.Problem.Value) : MoveWords.Row(row);

  /// <summary>The row's right side: where it came from, how far it is, or how much it was.</summary>
  public static string RowTrail(in MoveSnapshot now, int row)
  {
    if (row == Restart)
      return "";
    if (row == Viewers)
      return MoveWords.Limbs(now.Hand, now.Foot);
    switch (Row(now, row))
    {
      case MoveRowState.Done:
        return MoveWords.Size(now.Total);
      case MoveRowState.Bad:
        return now.Problem == ElementNoteModProblem.Interrupted ? MoveWords.Size(now.Failure.Received) : "";
      case MoveRowState.Active:
        return now.Stage switch
        {
          ElementNoteModStage.Connecting => T.Status.Connecting,
          ElementNoteModStage.Reconnecting => T.Status.Reconnecting(now.Attempt),
          ElementNoteModStage.Checking => T.Status.Checking,
          ElementNoteModStage.Unpacking => T.Status.Unpacking,
          _ => MoveWords.Bytes(now.Received, now.Total, now.Again),
        };
      default:
        return MoveWords.GitHub;
    }
  }

  /// <summary>Whether the row's right side pulses: it waits on something that has no number.</summary>
  public static bool RowBusy(in MoveSnapshot now, int row) =>
    row == Download && Row(now, row) == MoveRowState.Active && now.Stage != ElementNoteModStage.Downloading;

  /// <summary>What the player can do, under the row that stopped; empty elsewhere.</summary>
  public static string RowFix(in MoveSnapshot now, int row) =>
    Row(now, row) == MoveRowState.Bad && now.Failure != null ? MoveWords.Fix(now.Failure, now.Wait, now.Windows) : "";

  /// <summary>Whether the download row is open onto the route.</summary>
  public static bool RouteOpen(in MoveSnapshot now) =>
    now.Step == ElementNoteModStep.Installing
    || (now.Step == ElementNoteModStep.Failed && now.Problem != ElementNoteModProblem.LayoutNotSaved);

  /// <summary>How far along the route the package is, 0 to 1, before it is eased on screen.</summary>
  public static float Fill(in MoveSnapshot now, float exact)
  {
    if (now.Step == ElementNoteModStep.Installed || now.Problem == ElementNoteModProblem.LayoutNotSaved)
      return 1;
    if (
      now.Step == ElementNoteModStep.Installing
      && now.Stage is ElementNoteModStage.Checking or ElementNoteModStage.Unpacking
    )
      return 1;
    if (now.Step == ElementNoteModStep.Failed && now.Failure != null)
      return now.Failure.Total > 0 ? Clamp((float)now.Failure.Received / now.Failure.Total) : 0;
    return now.Step == ElementNoteModStep.Installing ? exact : 0;
  }

  public static MoveRoutePicture Route(in MoveSnapshot now, float fill)
  {
    MoveNodeState github = fill > 0 ? MoveNodeState.Ok : MoveNodeState.Idle,
      internet = fill >= .5f ? MoveNodeState.Ok : MoveNodeState.Idle,
      computer = fill >= 1 ? MoveNodeState.Ok : MoveNodeState.Idle;
    UiIconKind githubIcon = UiIconKind.Cloud,
      internetIcon = UiIconKind.Wifi,
      computerIcon = UiIconKind.Monitor;
    float cut = float.NaN;
    bool head = false,
      waits = false;
    if (now.Step == ElementNoteModStep.Installing)
    {
      switch (now.Stage)
      {
        case ElementNoteModStage.Connecting:
          github = MoveNodeState.Active;
          break;
        case ElementNoteModStage.Downloading:
          github = MoveNodeState.Ok;
          head = true;
          break;
        case ElementNoteModStage.Reconnecting:
          github = MoveNodeState.Ok;
          head = waits = true;
          break;
        default:
          github = internet = MoveNodeState.Ok;
          computer = MoveNodeState.Active;
          break;
      }
    }
    else if (now.Step == ElementNoteModStep.Failed && now.Problem is { } problem)
    {
      // A stop lights up only where the failure says it went through, whatever the fill passed.
      github = internet = computer = MoveNodeState.Idle;
      switch (problem)
      {
        case ElementNoteModProblem.Offline:
          internet = MoveNodeState.Bad;
          internetIcon = UiIconKind.WifiOff;
          break;
        case ElementNoteModProblem.SiteBlocked:
          cut = BeforeInternet;
          internet = computer = MoveNodeState.Ok;
          break;
        case ElementNoteModProblem.Interrupted:
          cut = fill;
          github = MoveNodeState.Ok;
          break;
        case ElementNoteModProblem.SiteTrouble:
          github = MoveNodeState.Bad;
          githubIcon = UiIconKind.Hourglass;
          internet = computer = MoveNodeState.Ok;
          break;
        case ElementNoteModProblem.NotPublished:
        case ElementNoteModProblem.NoMatchingVersion:
          github = MoveNodeState.Bad;
          githubIcon = UiIconKind.Package;
          internet = computer = MoveNodeState.Ok;
          break;
        case ElementNoteModProblem.LayoutNotSaved:
          github = internet = computer = MoveNodeState.Ok;
          break;
        case ElementNoteModProblem.ElementTooOld:
          // GitHub answered; it is this Element that can't read the answer.
          github = internet = MoveNodeState.Ok;
          computer = MoveNodeState.Bad;
          computerIcon = UiIconKind.App;
          break;
        case ElementNoteModProblem.Unknown when now.Failure?.Stage == ElementNoteModStage.Connecting:
          cut = BeforeInternet;
          break;
        case ElementNoteModProblem.Unknown
          when now.Failure?.Stage is ElementNoteModStage.Downloading or ElementNoteModStage.Reconnecting:
          cut = fill;
          github = MoveNodeState.Ok;
          break;
        case ElementNoteModProblem.Damaged:
        case ElementNoteModProblem.AntivirusRemoved:
          // The package came all the way; it broke here.
          github = internet = MoveNodeState.Ok;
          computer = MoveNodeState.Bad;
          computerIcon = ComputerIcon(problem);
          break;
        case ElementNoteModProblem.Unknown:
          computer = MoveNodeState.Bad;
          github = internet = MoveNodeState.Ok;
          break;
        default:
          // Everything else broke on this computer before anything came: its clock, its room, its Mods folder.
          computer = MoveNodeState.Bad;
          computerIcon = ComputerIcon(problem);
          break;
      }
    }
    return new MoveRoutePicture(
      fill,
      cut,
      head,
      waits,
      github,
      internet,
      computer,
      githubIcon,
      internetIcon,
      computerIcon
    );
  }

  /// <summary>The words under each stop: its name, or what broke there.</summary>
  public static string NodeLabel(in MoveSnapshot now, int node)
  {
    ElementNoteModProblem? problem = now.Problem;
    if (node == Internet)
      return problem == ElementNoteModProblem.Offline ? T.Places.NoNetwork : T.Places.Internet;
    if (node == GitHub)
      return MoveWords.GitHub;
    return problem switch
    {
      ElementNoteModProblem.ClockWrong => T.Places.Clock,
      ElementNoteModProblem.ElementTooOld => MoveWords.Element,
      ElementNoteModProblem.Damaged => T.Places.DownloadedFile,
      ElementNoteModProblem.DiskFull => MoveWords.Drive(now.Failure?.Drive),
      ElementNoteModProblem.FolderLocked => T.Places.ModsFolder,
      ElementNoteModProblem.AntivirusRemoved => T.Places.Antivirus,
      _ => T.Places.ThisComputer,
    };
  }

  /// <summary>The button beside the main one: put it off, stop, or close.</summary>
  public static MoveAction Other(in MoveSnapshot now) =>
    now.Step switch
    {
      ElementNoteModStep.Ask => MoveAction.Later,
      ElementNoteModStep.Installing => now.CanCancel ? MoveAction.Cancel : MoveAction.None,
      ElementNoteModStep.Installed => MoveAction.Continue,
      _ => now.Problem switch
      {
        ElementNoteModProblem.NotPublished or ElementNoteModProblem.NoMatchingVersion => MoveAction.None,
        ElementNoteModProblem.LayoutNotSaved => MoveAction.Continue,
        _ => MoveAction.Close,
      },
    };

  /// <summary>The main button: the one thing that moves the player on.</summary>
  public static MoveAction Main(in MoveSnapshot now) =>
    now.Step switch
    {
      ElementNoteModStep.Ask => MoveAction.Install,
      ElementNoteModStep.Installing => MoveAction.None,
      ElementNoteModStep.Installed => MoveAction.Quit,
      _ => now.Problem switch
      {
        ElementNoteModProblem.Offline => MoveAction.None,
        ElementNoteModProblem.Interrupted => MoveAction.Resume,
        ElementNoteModProblem.NotPublished or ElementNoteModProblem.NoMatchingVersion => MoveAction.Close,
        ElementNoteModProblem.ElementTooOld => MoveAction.Quit,
        ElementNoteModProblem.Damaged => MoveAction.Redownload,
        ElementNoteModProblem.FolderLocked => now.Windows ? MoveAction.Quit : MoveAction.Retry,
        ElementNoteModProblem.LayoutNotSaved => MoveAction.Resave,
        _ => MoveAction.Retry,
      },
    };

  /// <summary>Whether the main button can be pressed: not while GitHub's wait counts down.</summary>
  public static bool MainEnabled(in MoveSnapshot now) =>
    !(now.Problem == ElementNoteModProblem.SiteTrouble && now.Wait > 0);

  public static string Label(MoveAction action, in MoveSnapshot now) =>
    action switch
    {
      MoveAction.Later => T.Buttons.Later,
      MoveAction.Install => T.Buttons.Install,
      MoveAction.Cancel => Common.Cancel,
      MoveAction.Close => Common.Close,
      MoveAction.Continue => T.Buttons.Continue,
      MoveAction.Retry => now.Problem == ElementNoteModProblem.SiteTrouble && now.Wait > 0
        ? MoveWords.RetryIn(now.Wait)
        : T.Buttons.Retry,
      MoveAction.Resume => T.Buttons.Resume,
      MoveAction.Redownload => T.Buttons.Redownload,
      MoveAction.Quit => T.Buttons.Quit,
      MoveAction.Resave => T.Buttons.Resave,
      _ => "",
    };

  /// <summary>Whether the error can be copied: only when the window can't say what happened.</summary>
  public static bool Copies(in MoveSnapshot now) => now.Problem == ElementNoteModProblem.Unknown;

  private static UiIconKind ComputerIcon(ElementNoteModProblem problem) =>
    problem switch
    {
      ElementNoteModProblem.ClockWrong => UiIconKind.Clock,
      ElementNoteModProblem.ElementTooOld => UiIconKind.App,
      ElementNoteModProblem.Damaged => UiIconKind.BrokenFile,
      ElementNoteModProblem.DiskFull => UiIconKind.Drive,
      ElementNoteModProblem.FolderLocked => UiIconKind.Lock,
      ElementNoteModProblem.AntivirusRemoved => UiIconKind.Shield,
      _ => UiIconKind.Monitor,
    };

  private static float Clamp(float value) =>
    value < 0 ? 0
    : value > 1 ? 1
    : value;
}
