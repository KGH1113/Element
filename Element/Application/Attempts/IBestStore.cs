using Element.Domain.Attempts;

namespace Element.Application.Attempts;

/// <summary>Keeps best progress across game launches.</summary>
internal interface IBestStore
{
  BestBook Load();

  /// <summary>Saves the book as it is now; the write may finish later.</summary>
  void Save(BestBook book);

  /// <summary>Waits for saves that are still being written.</summary>
  void Flush();
}
