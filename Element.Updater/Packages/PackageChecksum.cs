using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Element.Updates;

/// <summary>The SHA-256 a published package is checked against before anything in it is used.</summary>
internal static class PackageChecksum
{
  public static string Of(string path)
  {
    using SHA256 sha256 = SHA256.Create();
    using FileStream stream = File.OpenRead(path);
    return string.Concat(sha256.ComputeHash(stream).Select(value => value.ToString("x2")));
  }

  public static void Verify(string path, string expected)
  {
    if (!string.Equals(Of(path), expected, StringComparison.OrdinalIgnoreCase))
      throw new InvalidDataException("The package checksum does not match its manifest.");
  }

  public static bool IsSha256(string value)
  {
    if (value == null || value.Length != 64)
      return false;
    foreach (char character in value)
    {
      if (!Uri.IsHexDigit(character))
        return false;
    }
    return true;
  }
}
