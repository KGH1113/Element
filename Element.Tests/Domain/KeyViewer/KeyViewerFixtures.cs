using System;
using System.IO;
using System.Text;

namespace Element.Tests.Domain.KeyViewer;

/// <summary>ElementNote files built into the tests: Fixtures/ and ElementNote's own first-run viewers.</summary>
internal static class KeyViewerFixtures
{
  public static string Read(string name)
  {
    using Stream stream = typeof(KeyViewerFixtures).Assembly.GetManifestResourceStream("KeyViewerFixtures/" + name);
    if (stream == null)
      throw new InvalidOperationException("KeyViewerFixtures/" + name + " is not built into the tests");
    using StreamReader reader = new(stream, Encoding.UTF8);
    return reader.ReadToEnd();
  }
}
