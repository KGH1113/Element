using System.Collections.Generic;
using System.IO;
using Element.Domain.Attempts;

namespace Element.Infrastructure.Storage;

/// <summary>
/// Bests.dat: "ELBP", a format version, then each map's digest and its
/// (start tile, speed, progress) entries.
/// </summary>
internal static class BestBookCodec
{
  private const uint Magic = 0x50424C45; // "ELBP" in little-endian bytes
  private const byte Version = 1;

  public static byte[] Encode(BestBook book)
  {
    using MemoryStream stream = new();
    using (BinaryWriter writer = new(stream))
    {
      writer.Write(Magic);
      writer.Write(Version);
      writer.Write(book.Maps.Count);
      foreach (KeyValuePair<MapId, Dictionary<AttemptKey, float>> map in book.Maps)
      {
        writer.Write(map.Key.High);
        writer.Write(map.Key.Low);
        writer.Write(map.Value.Count);
        foreach (KeyValuePair<AttemptKey, float> start in map.Value)
        {
          writer.Write(start.Key.StartFloor);
          writer.Write(start.Key.Speed);
          writer.Write(start.Value);
        }
      }
    }
    return stream.ToArray();
  }

  /// <exception cref="InvalidDataException">The data is not a best file this version can read.</exception>
  /// <exception cref="EndOfStreamException">The file ends early.</exception>
  public static BestBook Decode(byte[] data)
  {
    using BinaryReader reader = new(new MemoryStream(data, false));
    if (reader.ReadUInt32() != Magic)
      throw new InvalidDataException("This is not a best progress file.");
    byte version = reader.ReadByte();
    if (version != Version)
      throw new InvalidDataException("Best progress format " + version + " is not supported.");

    BestBook book = new();
    int maps = ReadCount(reader);
    for (int i = 0; i < maps; i++)
    {
      MapId map = new(reader.ReadUInt64(), reader.ReadUInt64());
      int starts = ReadCount(reader);
      for (int j = 0; j < starts; j++)
        book.Raise(map, new AttemptKey(reader.ReadInt32(), reader.ReadSingle()), reader.ReadSingle());
    }
    return book;
  }

  private static int ReadCount(BinaryReader reader)
  {
    int count = reader.ReadInt32();
    if (count < 0)
      throw new InvalidDataException("A best progress entry count is negative.");
    return count;
  }
}
