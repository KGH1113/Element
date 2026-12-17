using System;
using Element.Application.ElementNoteMod;
using Element.Presentation.Ui.Graphics;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The move window: what the install is doing, read once a frame, and what
/// its buttons do. What the window shows for each moment is
/// <see cref="MoveLook"/>'s; this keeps the moment and the motion (the route
/// easing forward, the pulse of a wait, the shake of a failure).
/// Enter presses the step's main button, Esc its other one.
/// </summary>
internal sealed class MoveViewModel : ViewModel
{
  private const float ShakeSeconds = .42f,
    CopiedSeconds = 1.4f,
    PulsePeriod = 1.2f;

  private readonly IElementNoteModInstall _install;
  private readonly Action _close;
  private readonly Action<string> _copy;
  private readonly Func<float> _clock;
  private readonly Func<bool> _reduceMotion;
  private readonly bool _windows;
  private readonly State<MoveSnapshot> _now;
  private readonly State<float> _fill = new(0),
    _pulse = new(1),
    _shake = new(0);
  private readonly State<bool> _copied = new(false);
  private ElementNoteModFailure _failure;
  private float _failedAt = float.NegativeInfinity,
    _copiedAt = float.NegativeInfinity,
    _last;

  /// <param name="close">Closes the window; the next start asks again unless ElementNoteMod is installed.</param>
  /// <param name="copy">Puts words on the clipboard.</param>
  /// <param name="clock">Seconds of unscaled time, for the motion.</param>
  public MoveViewModel(
    IElementNoteModInstall install,
    Action close,
    Action<string> copy,
    Func<float> clock,
    Func<bool> reduceMotion,
    bool windows
  )
  {
    _install = install ?? throw new ArgumentNullException(nameof(install));
    _close = close ?? (() => { });
    _copy = copy ?? (_ => { });
    _clock = clock ?? (() => 0);
    _reduceMotion = reduceMotion ?? (() => false);
    _windows = windows;
    _now = new State<MoveSnapshot>(Read());
    _fill.Value = MoveLook.Fill(_now.Value, Exact());
    _last = _clock();
    Other = Command(() => Do(MoveLook.Other(_now.Value)));
    Main = Command(() => Do(MoveLook.Main(_now.Value)), Computed(() => MainEnabled));
    Copy = Command(CopyError);
  }

  /// <summary>The step's other button: Later, Cancel, Close or Continue.</summary>
  public Command Other { get; }

  /// <summary>The step's main button.</summary>
  public Command Main { get; }

  /// <summary>Copies what went wrong, when the window couldn't name it.</summary>
  public Command Copy { get; }

  public ElementNoteModStep Step
  {
    [Pure]
    get => _now.Value.Step;
  }

  public bool Installed
  {
    [Pure]
    get => MoveLook.Installed(_now.Value);
  }

  public string Title
  {
    [Pure]
    get => MoveLook.Title(_now.Value);
  }

  [Pure]
  public MoveRowState Row(int row) => MoveLook.Row(_now.Value, row);

  [Pure]
  public UiIconKind RowIcon(int row) => MoveLook.RowIcon(_now.Value, row);

  [Pure]
  public string RowText(int row) => MoveLook.RowText(_now.Value, row);

  [Pure]
  public string RowTrail(int row) => MoveLook.RowTrail(_now.Value, row);

  /// <summary>The trail's opacity: it pulses while the row waits on something with no number.</summary>
  [Pure]
  public float RowTrailOpacity(int row) => MoveLook.RowBusy(_now.Value, row) ? _pulse.Value : 1;

  [Pure]
  public string RowFix(int row) => MoveLook.RowFix(_now.Value, row);

  [Pure]
  public bool HasFix(int row) => MoveLook.RowFix(_now.Value, row).Length > 0;

  public bool RouteOpen
  {
    [Pure]
    get => MoveLook.RouteOpen(_now.Value);
  }

  /// <summary>The route, its fill eased toward the bytes received.</summary>
  public MoveRoutePicture Route
  {
    [Pure]
    get => MoveLook.Route(_now.Value, _fill.Value);
  }

  [Pure]
  public string NodeLabel(int node) => MoveLook.NodeLabel(_now.Value, node);

  [Pure]
  public bool NodeBad(int node) => MoveLook.Route(_now.Value, _fill.Value).State(node) == MoveNodeState.Bad;

  /// <summary>The opacity of whatever waits: a stop at work, the head while it reconnects. 1 at rest.</summary>
  public float Pulse
  {
    [Pure]
    get => _pulse.Value;
  }

  /// <summary>How far the failure mark is shaken from its place, in units; 0 at rest.</summary>
  public float Shake
  {
    [Pure]
    get => _shake.Value;
  }

  public MoveAction OtherAction
  {
    [Pure]
    get => MoveLook.Other(_now.Value);
  }

  public MoveAction MainAction
  {
    [Pure]
    get => MoveLook.Main(_now.Value);
  }

  public bool MainEnabled
  {
    [Pure]
    get => MoveLook.MainEnabled(_now.Value);
  }

  public string OtherLabel
  {
    [Pure]
    get => MoveLook.Label(MoveLook.Other(_now.Value), _now.Value);
  }

  public string MainLabel
  {
    [Pure]
    get => MoveLook.Label(MoveLook.Main(_now.Value), _now.Value);
  }

  public bool Copies
  {
    [Pure]
    get => MoveLook.Copies(_now.Value);
  }

  /// <summary>Whether the error was just copied: the copy button shows a check for a moment.</summary>
  public bool Copied
  {
    [Pure]
    get => _copied.Value;
  }

  /// <summary>Each frame: the install's moment, and the motion it sets off. Changes only what did.</summary>
  public void Sync()
  {
    _install.Tick();
    float now = _clock();
    float delta = Mathf.Clamp(now - _last, 0, .1f);
    _last = now;
    MoveSnapshot snapshot = Read();
    if (!snapshot.Equals(_now.Value))
      _now.Value = snapshot;
    bool still = _reduceMotion();
    // The route eases toward the bytes received; a new download starts it over at once.
    float target = MoveLook.Fill(snapshot, Exact());
    float fill = still || target < _fill.Value - .2f ? target : Mathf.Lerp(_fill.Value, target, Mathf.Clamp01(delta * 12));
    if (Mathf.Abs(fill - target) < .001f)
      fill = target;
    if (!fill.Equals(_fill.Value))
      _fill.Value = fill;
    if (_install.Failure != _failure)
    {
      _failure = _install.Failure;
      if (_failure != null)
        _failedAt = now;
    }
    float pulse = still || !Waiting(snapshot) ? 1 : .7f + .3f * Mathf.Cos(now * 2 * Mathf.PI / PulsePeriod);
    if (!pulse.Equals(_pulse.Value))
      _pulse.Value = pulse;
    float since = now - _failedAt;
    float shake = still || since >= ShakeSeconds ? 0 : Mathf.Sin(since * 60) * 3 * (1 - since / ShakeSeconds);
    if (!shake.Equals(_shake.Value))
      _shake.Value = shake;
    if (_copied.Value && now - _copiedAt >= CopiedSeconds)
      _copied.Value = false;
  }

  /// <summary>Enter: the step's main button, when it can be pressed.</summary>
  public void Primary()
  {
    if (MainAction != MoveAction.None && MainEnabled)
      Main.TryExecute();
  }

  /// <summary>Esc: the step's other button, when there is one. A running install past its download can't be left.</summary>
  public void Secondary()
  {
    if (OtherAction != MoveAction.None)
      Other.TryExecute();
  }

  private void Do(MoveAction action)
  {
    switch (action)
    {
      case MoveAction.Later:
      case MoveAction.Close:
      case MoveAction.Continue:
        _install.Cancel();
        _close();
        return;
      case MoveAction.Install:
      case MoveAction.Retry:
      case MoveAction.Redownload:
        if (MainEnabled)
          _install.Install();
        break;
      case MoveAction.Resume:
        _install.Resume();
        break;
      case MoveAction.Cancel:
        _install.Cancel();
        break;
      case MoveAction.Quit:
        _install.Quit();
        break;
      case MoveAction.Resave:
        _install.Resave();
        break;
    }
    Sync();
  }

  private void CopyError()
  {
    ElementNoteModFailure failure = _install.Failure;
    if (failure == null)
      return;
    _copy(failure.Details ?? failure.Problem.ToString());
    _copiedAt = _clock();
    _copied.Value = true;
  }

  // What waits and so pulses: a stop at work, the head reconnecting, a network that may come back.
  private static bool Waiting(in MoveSnapshot now) =>
    (now.Step == ElementNoteModStep.Installing && now.Stage != ElementNoteModStage.Downloading)
    || now.Problem == ElementNoteModProblem.Offline;

  private float Exact() => _install.Total > 0 ? Mathf.Clamp01((float)_install.Received / _install.Total) : 0;

  private MoveSnapshot Read()
  {
    ElementNoteModFailure failure = _install.Step == ElementNoteModStep.Failed ? _install.Failure : null;
    return new MoveSnapshot(
      _install.Step,
      _install.Stage,
      failure,
      _install.Attempt,
      _install.Again,
      _install.Received,
      _install.Total,
      _install.CanCancel,
      _install.HadHand,
      _install.HadFoot,
      SecondsLeft(failure),
      _windows
    );
  }

  private static int SecondsLeft(ElementNoteModFailure failure)
  {
    if (failure?.Problem != ElementNoteModProblem.SiteTrouble || failure.RetryAt == null)
      return 0;
    double seconds = (failure.RetryAt.Value - DateTime.UtcNow).TotalSeconds;
    return seconds > 0 ? (int)Math.Ceiling(seconds) : 0;
  }
}
