using System;
using Element.Application.ElementNoteMod;
using ElementUI;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The move window, one step at a time: the question, the install in bytes, the
/// restart, or what went wrong. Enter presses the step's main button; Esc its other one.
/// </summary>
internal sealed class MoveViewModel : ViewModel
{
  private readonly IElementNoteModInstall _install;
  private readonly State<ElementNoteModStep> _step;
  private readonly State<long> _received = new(0),
    _total = new(0);

  /// <param name="close">Closes the window; the next start asks again unless ElementNoteMod is installed.</param>
  /// <param name="quit">Saves the settings and closes the game.</param>
  public MoveViewModel(IElementNoteModInstall install, Action close, Action quit)
  {
    _install = install ?? throw new ArgumentNullException(nameof(install));
    _step = new State<ElementNoteModStep>(install.Step);
    Close = Command(() => close());
    Install = Command(() =>
    {
      _install.Install();
      Sync();
    });
    Quit = Command(() => quit());
  }

  public ElementNoteModStep Step
  {
    [Pure]
    get => _step.Value;
  }

  public long Received
  {
    [Pure]
    get => _received.Value;
  }

  public long Total
  {
    [Pure]
    get => _total.Value;
  }

  /// <summary>How much of the package arrived, 0 to 1.</summary>
  public float Fraction
  {
    [Pure]
    get => _total.Value <= 0 ? 0 : Math.Min(1f, (float)_received.Value / _total.Value);
  }

  /// <summary>Later, or Close after a failure.</summary>
  public Command Close { get; }

  /// <summary>Install, or Try again after a failure.</summary>
  public Command Install { get; }

  /// <summary>Quit ADOFAI, once installed.</summary>
  public Command Quit { get; }

  /// <summary>Each frame: the install's step and bytes. Changes only when they do.</summary>
  public void Sync()
  {
    _install.Tick();
    if (_step.Value != _install.Step)
      _step.Value = _install.Step;
    long received = _install.Received,
      total = _install.Total;
    if (_received.Value != received)
      _received.Value = received;
    if (_total.Value != total)
      _total.Value = total;
  }

  /// <summary>Enter: the step's main button. Nothing while installing.</summary>
  public void Primary()
  {
    switch (Step)
    {
      case ElementNoteModStep.Ask:
      case ElementNoteModStep.Failed:
        Install.TryExecute();
        break;
      case ElementNoteModStep.Installed:
        Quit.TryExecute();
        break;
    }
  }

  /// <summary>Esc: Later or Close. The install can't be left halfway.</summary>
  public void Secondary()
  {
    if (Step != ElementNoteModStep.Installing)
      Close.TryExecute();
  }
}
