using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using ElementKit.Values;

namespace ElementKit.Hosting;

/// <summary>
/// Finds the values a mod keeps in <see cref="ValueAttribute"/> fields of its
/// <see cref="ValueGroupAttribute"/> classes, and makes each a reader of its
/// field. Reading a field runs its class's static initializer, so a value is
/// there before the mod first assigns it and the dock can offer it right away.
/// </summary>
internal static class ValueScanner
{
  private const BindingFlags StaticFields =
    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

  public static List<ValueGroup> Find(Assembly assembly, Action<string> report)
  {
    List<ValueGroup> found = new();
    foreach (Type type in LoadableTypes(assembly, report))
    {
      if (type.ContainsGenericParameters)
        continue;
      ValueGroupAttribute heading;
      FieldInfo[] fields;
      try
      {
        heading = type.GetCustomAttribute<ValueGroupAttribute>(false);
        fields = type.GetFields(StaticFields);
      }
      catch (Exception)
      {
        continue;
      }
      if (heading == null)
      {
        foreach (FieldInfo field in fields)
          if (Marked(field) != null)
          {
            report(
              "[ElementKit] "
                + type.FullName
                + "."
                + field.Name
                + " has [Value] but its class has no [ValueGroup(\"이름\", \"Name\")], so players can't see it. Mark the class."
            );
            break;
          }
        continue;
      }
      if (heading.BuiltWith > Kit.ApiVersion)
      {
        report(
          "[ElementKit] "
            + type.FullName
            + " was built with ElementKit "
            + heading.BuiltWith
            + ", and this Element has "
            + Kit.ApiVersion
            + ". Its values show once Element is updated."
        );
        continue;
      }
      ValueGroup group = new(heading.KoreanName, heading.EnglishName);
      foreach (FieldInfo field in fields.OrderBy(field => field.MetadataToken))
      {
        ValueAttribute marked = Marked(field);
        if (marked != null && !Add(group, type, field, marked, report))
          break;
      }
      if (group.Values.Count > 0 || string.IsNullOrWhiteSpace(heading.KoreanName))
        found.Add(group);
    }
    return found;
  }

  private static ValueAttribute Marked(FieldInfo field)
  {
    try
    {
      return field.GetCustomAttribute<ValueAttribute>(false);
    }
    catch (Exception)
    {
      return null;
    }
  }

  // False when reading the class's fields failed: its other values are skipped too.
  private static bool Add(ValueGroup group, Type type, FieldInfo field, ValueAttribute marked, Action<string> report)
  {
    string name = type.FullName + "." + field.Name;
    Type kind = field.FieldType;
    Value value;
    Action pull;
    if (kind == typeof(string))
    {
      TextValue text = group.Text(marked.Key, marked.KoreanName, marked.EnglishName, marked.Sample as string);
      Func<string> read = Reader<string>(field);
      pull = () => text.Set(read());
      value = text;
    }
    else if (kind == typeof(TimeSpan?))
    {
      TimeValue time = group.Time(marked.Key, marked.KoreanName, marked.EnglishName, Number(marked.Sample));
      Func<TimeSpan?> read = Reader<TimeSpan?>(field);
      pull = () =>
      {
        TimeSpan? span = read();
        time.Set(span.HasValue ? span.Value.TotalSeconds : double.NaN);
      };
      value = time;
    }
    else if (kind == typeof(double) || kind == typeof(float) || kind == typeof(int) || kind == typeof(long))
    {
      NumberValue number = group.Number(marked.Key, marked.KoreanName, marked.EnglishName, Number(marked.Sample));
      Func<double> read = Reader<double>(field);
      pull = () => number.Set(read());
      value = number;
    }
    else
    {
      report(
        "[ElementKit] "
          + name
          + " is "
          + kind.Name
          + ", which a value can't be. Use double, float, int or long for a number, string for words, or TimeSpan? for a length of time. The value was skipped."
      );
      return true;
    }
    try
    {
      pull();
    }
    catch (Exception exception)
    {
      // Reading the field wraps the initializer's own exception, often twice.
      Exception cause = exception;
      while (cause is TargetInvocationException or TypeInitializationException && cause.InnerException != null)
        cause = cause.InnerException;
      group.Remove(value);
      report(
        "[ElementKit] "
          + type.FullName
          + " stopped while making its values ("
          + cause.GetType().Name
          + ": "
          + cause.Message
          + "). Its values were skipped; the rest of the mod still shows."
      );
      return false;
    }
    value.Pull = pull;
    return true;
  }

  // The field read as T without boxing, numbers widened to double.
  private static Func<T> Reader<T>(FieldInfo field)
  {
    Expression read = Expression.Field(null, field);
    if (read.Type != typeof(T))
      read = Expression.Convert(read, typeof(T));
    return Expression.Lambda<Func<T>>(read).Compile();
  }

  private static double Number(object sample)
  {
    try
    {
      return sample is IConvertible convertible and not string
        ? convertible.ToDouble(CultureInfo.InvariantCulture)
        : double.NaN;
    }
    catch (Exception)
    {
      return double.NaN;
    }
  }

  internal static IEnumerable<Type> LoadableTypes(Assembly assembly, Action<string> report)
  {
    if (assembly == null)
      return Array.Empty<Type>();
    try
    {
      return assembly.GetTypes();
    }
    catch (ReflectionTypeLoadException exception)
    {
      report("[ElementKit] Some types in " + assembly.GetName().Name + " couldn't load; what they add was skipped.");
      return exception.Types.Where(type => type != null);
    }
  }
}
