using System;
using System.Threading;
using ElementKit.Hosting;
using ElementUI;

namespace ElementKit.Values;

/// <summary>
/// One value a mod shows in Element, read once a frame from its
/// <see cref="ValueAttribute"/> field (<see cref="Pull"/>). Element reads the
/// revision to tell what changed; a frame with nothing new compares one number.
/// </summary>
internal abstract class Value : Observable
{
  private readonly object _sync = new();
  private bool _has;
  private double _number = double.NaN;
  private string _text;
  private int _revision;
  private int _published;

  private protected Value(ValueGroup group, string key, string koreanName, string englishName)
  {
    Group = group;
    Key = key;
    KoreanName = koreanName;
    EnglishName = englishName;
  }

  /// <summary>The heading this value sits under.</summary>
  public ValueGroup Group { get; }

  /// <summary>The key texts save, without your mod's id: lowercase letters, digits and dashes.</summary>
  public string Key { get; }

  /// <summary>The name players see in Korean.</summary>
  public string KoreanName { get; }

  /// <summary>The name players see in English.</summary>
  public string EnglishName { get; }

  /// <summary>The key as texts save it, <c>ModId/key</c>; null until Element found the value.</summary>
  public string FullKey => Group.ModId == null ? null : Group.ModId + "/" + Key;

  /// <summary>Whether the value has data. Without it, texts show nothing where the value goes.</summary>
  public bool HasValue
  {
    get
    {
      Track();
      lock (_sync)
        return _has;
    }
  }

  /// <summary>The number set last; NaN without data.</summary>
  private protected double CurrentNumber
  {
    get
    {
      Track();
      lock (_sync)
        return _has ? _number : double.NaN;
    }
  }

  /// <summary>The words set last; null without data.</summary>
  private protected string CurrentText
  {
    get
    {
      Track();
      lock (_sync)
        return _has ? _text : null;
    }
  }

  // A body reading the value follows it; a read from your own threads is only a read.
  private void Track()
  {
    if (KitThread.IsMain)
      Reading();
  }

  /// <summary>Once a frame, on the main thread: bodies that read a value that changed follow it.</summary>
  internal void Publish()
  {
    int revision = Revision;
    if (revision == _published)
      return;
    _published = revision;
    Changed();
  }

  /// <summary>Reads the mod's field again; set by the scanner. Main thread, once a frame.</summary>
  internal Action Pull { get; set; }

  /// <summary>Takes the value's data away.</summary>
  public void Clear()
  {
    lock (_sync)
    {
      if (!_has)
        return;
      _has = false;
      _number = double.NaN;
      _text = null;
      _revision++;
    }
  }

  internal abstract ValueKind Kind { get; }

  // False when Attach found a problem with the value; it is left out.
  internal bool Accepted { get; set; } = true;

  /// <summary>Advances on every change; reading it needs no lock.</summary>
  internal int Revision => Volatile.Read(ref _revision);

  /// <summary>The value as it is now, read together.</summary>
  internal int Read(out bool has, out double number, out string text)
  {
    lock (_sync)
    {
      has = _has;
      number = _number;
      text = _text;
      return _revision;
    }
  }

  private protected void SetNumber(double number)
  {
    if (double.IsNaN(number) || double.IsInfinity(number))
    {
      Clear();
      return;
    }
    lock (_sync)
    {
      if (_has && _number == number)
        return;
      _has = true;
      _number = number;
      _revision++;
    }
  }

  private protected void SetText(string text)
  {
    if (text == null)
    {
      Clear();
      return;
    }
    lock (_sync)
    {
      if (_has && _text == text)
        return;
      _has = true;
      _text = text;
      _revision++;
    }
  }
}

internal enum ValueKind
{
  Number,
  Time,
  Text,
}

/// <summary>A number players can show and calculate with, such as a key count.</summary>
/// <remarks>Leave units out: players type <c>%</c> or <c>키</c> themselves.</remarks>
internal sealed class NumberValue : Value
{
  internal NumberValue(ValueGroup group, string key, string koreanName, string englishName, double sample)
    : base(group, key, koreanName, englishName) => Sample = sample;

  /// <summary>What the editor shows before your mod has set the value.</summary>
  public double Sample { get; }

  internal override ValueKind Kind => ValueKind.Number;

  /// <summary>Shows <paramref name="number"/>. NaN or infinity clears the value.</summary>
  public void Set(double number) => SetNumber(number);

  /// <summary>The number set last, NaN without data; reading it in a body follows it.</summary>
  public double Number => CurrentNumber;
}

/// <summary>A length of time, shown as m:ss and calculated in seconds.</summary>
internal sealed class TimeValue : Value
{
  internal TimeValue(ValueGroup group, string key, string koreanName, string englishName, double sampleSeconds)
    : base(group, key, koreanName, englishName) => SampleSeconds = sampleSeconds;

  /// <summary>What the editor shows before your mod has set the value, in seconds.</summary>
  public double SampleSeconds { get; }

  internal override ValueKind Kind => ValueKind.Time;

  /// <summary>Shows <paramref name="seconds"/> as m:ss. NaN or infinity clears the value.</summary>
  public void Set(double seconds) => SetNumber(seconds);

  /// <summary>Shows <paramref name="time"/> as m:ss.</summary>
  public void Set(TimeSpan time) => SetNumber(time.TotalSeconds);

  /// <summary>The seconds set last, NaN without data; reading it in a body follows it.</summary>
  public double Seconds => CurrentNumber;
}

/// <summary>Words, such as a pattern name. Players can show them but not calculate with them.</summary>
internal sealed class TextValue : Value
{
  internal TextValue(ValueGroup group, string key, string koreanName, string englishName, string sample)
    : base(group, key, koreanName, englishName) => Sample = sample;

  /// <summary>What the editor shows before your mod has set the value.</summary>
  public string Sample { get; }

  internal override ValueKind Kind => ValueKind.Text;

  /// <summary>Shows <paramref name="text"/> as it is; markup isn't read. Null clears the value.</summary>
  public void Set(string text) => SetText(text);

  /// <summary>The words set last, null without data; reading it in a body follows it.</summary>
  public string Text => CurrentText;
}
