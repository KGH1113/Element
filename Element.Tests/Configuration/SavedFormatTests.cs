using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml.Serialization;
using Element.Configuration;
using Element.Configuration.KeyViewer;
using Element.Configuration.Overlay;
using Element.Configuration.Profiles;
using Element.Tests.Support;
using UnityEngine;
using static Element.Tests.Support.Assert;

namespace Element.Tests.Configuration;

/// <summary>
/// A settings file and a profile file, each with every saved field filled, were
/// written by the build before the settings classes moved into feature folders
/// (Fixtures/). They must still read back whole and be written out byte for
/// byte the same, so a class's namespace is never part of a saved file.
/// </summary>
internal static class SavedFormatTests
{
  [Suite("settings and profile files written before still read and write the same")]
  public static void Run()
  {
    SettingsFileKeepsItsFormat();
    ProfileFileKeepsItsFormat();
    SettingsNoLongerKnownAreSkipped();
  }

  private static void SettingsFileKeepsItsFormat()
  {
    string saved = Fixture("settings.xml");
    Check(WriteSettings(Sample<ElementSettings>()) == saved, "settings are written as before");
    using MemoryStream stream = new(Encoding.UTF8.GetBytes(saved));
    ElementSettings read = SettingsXml.Read<ElementSettings>(stream);
    Check(read != null && WriteSettings(read) == saved, "a settings file written before reads back whole");
    Check(NamesNoClass(saved), "a settings file names no class namespace");
  }

  private static void ProfileFileKeepsItsFormat()
  {
    string saved = Fixture("profile.eprofile");
    Check(WriteProfile(SampleProfile()) == saved, "profiles are exported as before");
    string legacy = saved.Replace("</Content>", "</Content><KeyViewers>old app data</KeyViewers>");
    Check(legacy != saved, "include the old app data");
    using MemoryStream stream = new(Encoding.UTF8.GetBytes(legacy));
    ProfileFileResult read = ProfileFileCodec.Read(stream);
    Check(read.Problem == ProfileFileProblem.None, "a profile file written before imports: " + read.Problem);
    Check(WriteProfile(read.File) == saved, "a profile file written before reads back whole");
    Check(NamesNoClass(saved), "a profile file names no class namespace");
  }

  // A file may hold a setting this build doesn't have, empty or filled, as one
  // saved by a build that had more: it is skipped and everything else reads.
  private static void SettingsNoLongerKnownAreSkipped()
  {
    const string unknown =
      "<SettingOfAnotherBuild />\n<ListOfAnotherBuild><Item><Key>v1</Key></Item></ListOfAnotherBuild>\n";
    string saved = Fixture("settings.xml");
    string settings = After(saved, "\n  </OverlayLayouts>\n", unknown);
    using MemoryStream stream = new(Encoding.UTF8.GetBytes(settings));
    ElementSettings read = SettingsXml.Read<ElementSettings>(stream);
    Check(
      read != null && WriteSettings(read) == saved,
      "a settings file with settings nobody knows reads the rest whole"
    );

    string exported = Fixture("profile.eprofile");
    string profile = After(exported, "\n    </OverlayLayouts>\n", unknown);
    using MemoryStream profileStream = new(Encoding.UTF8.GetBytes(profile));
    ProfileFileResult imported = ProfileFileCodec.Read(profileStream);
    Check(
      imported.Problem == ProfileFileProblem.None && WriteProfile(imported.File) == exported,
      "a profile file with settings nobody knows imports the rest whole: " + imported.Problem
    );
  }

  // <paramref name="file"/> with <paramref name="added"/> right after the first <paramref name="mark"/>.
  private static string After(string file, string mark, string added)
  {
    int at = file.IndexOf(mark, StringComparison.Ordinal);
    if (at < 0)
      throw new InvalidOperationException("The fixture has no " + mark.Trim());
    return file.Insert(at + mark.Length, added);
  }

  // Unity Mod Manager saves settings with an XmlSerializer of the settings class.
  private static string WriteSettings(ElementSettings settings)
  {
    using MemoryStream stream = new();
    using (StreamWriter writer = new(stream, new UTF8Encoding(false), 1024, true))
      new XmlSerializer(typeof(ElementSettings)).Serialize(writer, settings);
    return Lines(Encoding.UTF8.GetString(stream.ToArray()));
  }

  private static string WriteProfile(ProfileFile file)
  {
    using MemoryStream stream = new();
    ProfileFileCodec.Write(stream, file);
    return Lines(Encoding.UTF8.GetString(stream.ToArray()));
  }

  private static ProfileFile SampleProfile()
  {
    ProfileContent content = Sample<ProfileContent>();
    // Match the historical profile fixture even when the live settings version advances.
    content.SettingsVersion = 13;
    return new ProfileFile
    {
      Format = ProfileFile.CurrentFormat,
      ModVersion = "1.2.3",
      Name = "Sample",
      Content = content,
    };
  }

  private static bool NamesNoClass(string file) =>
    !file.Contains("Element.", StringComparison.Ordinal) && !file.Contains("xsi:type", StringComparison.Ordinal);

  private static string Fixture(string name)
  {
    using Stream stream = typeof(SavedFormatTests).Assembly.GetManifestResourceStream("Fixtures/" + name);
    if (stream == null)
      throw new InvalidOperationException("Fixtures/" + name + " is not built into the tests");
    using StreamReader reader = new(stream, Encoding.UTF8);
    return Lines(reader.ReadToEnd());
  }

  private static string Lines(string text) => text.Replace("\r\n", "\n").TrimEnd('\n');

  // Fill the fields that existed when the fixtures were written. Later optional sections have their own round trips.
  private static T Sample<T>()
    where T : class, new()
  {
    T value = new();
    Fill(value, 0);
    return value;
  }

  private static void Fill(object target, int depth)
  {
    foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
      if (
        !field.IsInitOnly
        && field.Name != nameof(ElementSettings.OverlayStorages)
        && field.FieldType != typeof(OverlayStoredValue)
        && field.FieldType != typeof(KeyViewerGraph)
        && field.FieldType != typeof(KeyViewerVisual)
        && field.Name != nameof(ElementSettings.KeyViewerOnlyInput)
        && !(target is KeyViewerStat && field.Name == nameof(KeyViewerStat.KeysBelow))
        && !(target is OverlayKeyViewerSettings && field.Name == nameof(OverlayKeyViewerSettings.ReferenceScale))
      )
        field.SetValue(target, Value(field.FieldType, field.Name, depth));
  }

  private static object Value(Type type, string name, int depth)
  {
    if (type == typeof(string))
      return name;
    if (type == typeof(bool))
      return true;
    if (type == typeof(int))
      return 1;
    if (type == typeof(long))
      return 2L;
    if (type == typeof(float))
      return 0.5f;
    if (type == typeof(double))
      return 0.25;
    if (type == typeof(Color))
      return new Color(0.5f, 0.25f, 0.75f, 1f);
    if (type == typeof(KeyViewerColor))
      return new KeyViewerColor(new Color(0.5f, 0.25f, 0.75f, 1f));
    if (type.IsEnum)
    {
      Array values = Enum.GetValues(type);
      return values.GetValue(values.Length - 1);
    }
    if (depth > 10)
      return null;
    if (type.IsArray)
    {
      Array items = Array.CreateInstance(type.GetElementType(), 1);
      items.SetValue(Value(type.GetElementType(), name, depth + 1), 0);
      return items;
    }
    if (type.IsGenericType && typeof(IList).IsAssignableFrom(type))
    {
      IList items = (IList)Activator.CreateInstance(type);
      items.Add(Value(type.GetGenericArguments()[0], name, depth + 1));
      return items;
    }
    if (type.IsClass)
    {
      object value = Activator.CreateInstance(type);
      Fill(value, depth + 1);
      return value;
    }
    throw new InvalidOperationException("No sample value for " + type.Name + " " + name);
  }
}
