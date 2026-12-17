using System.IO;
using Element.Application.ElementNoteMod;
using Element.Updates;

namespace Element.Infrastructure.ElementNoteMod;

/// <summary>Whether a downloaded ElementNoteMod package is the one published: its size, then its checksum.</summary>
internal static class PackageCheck
{
  public static void Verify(ElementNoteModPackage package, string archive)
  {
    long size = File.Exists(archive) ? new FileInfo(archive).Length : -1;
    if (size != package.Bytes)
      throw new ElementNoteModException(
        ElementNoteModProblem.Damaged,
        "The package is " + size + " bytes, not the " + package.Bytes + " published."
      );
    if (package.Sha256 == null)
      return;
    try
    {
      PackageChecksum.Verify(archive, package.Sha256);
    }
    catch (InvalidDataException exception)
    {
      throw new ElementNoteModException(ElementNoteModProblem.Damaged, "The package isn't the one published.", exception);
    }
    catch (IOException exception)
    {
      throw new ElementNoteModException(ElementNoteModProblem.Damaged, "The package couldn't be read back.", exception);
    }
  }
}
