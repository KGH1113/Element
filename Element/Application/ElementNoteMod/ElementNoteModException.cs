using System;

namespace Element.Application.ElementNoteMod;

/// <summary>
/// An install failure whose cause is known, thrown by the package's source and
/// the Mods folder so the window can say what happened and what to do.
/// </summary>
internal sealed class ElementNoteModException : Exception
{
  public ElementNoteModException(ElementNoteModFailure failure, string message, Exception inner = null)
    : base(message, inner) => Failure = failure ?? throw new ArgumentNullException(nameof(failure));

  public ElementNoteModException(ElementNoteModProblem problem, string message, Exception inner = null)
    : this(new ElementNoteModFailure(problem), message, inner) { }

  public ElementNoteModFailure Failure { get; }
}
