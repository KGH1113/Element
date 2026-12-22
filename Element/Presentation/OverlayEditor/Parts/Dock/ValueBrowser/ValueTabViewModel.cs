using System;
using ElementUI;

namespace Element.Presentation.OverlayEditor.Parts.Dock.ValueBrowser;

/// <summary>
/// One entry of the values' sidebar: its name and how many of its values
/// fit where values go now. One with none is dimmed and can't be pressed.
/// </summary>
internal sealed class ValueTabViewModel : ViewModel
{
  public ValueTabViewModel(ValueTab tab, string label, Action<ValueTab> choose)
  {
    Tab = tab;
    Label = label;
    Name = "Values tab " + tab;
    Choose = Command(() => choose(tab));
  }

  public readonly ValueTab Tab;

  /// <summary>The name written on the entry.</summary>
  public readonly string Label;

  /// <summary>Names the drawn entry, for the checks: "Values tab Functions".</summary>
  public readonly string Name;

  /// <summary>How many of its values fit where values go now.</summary>
  public readonly State<int> Count = new(0);

  /// <summary><see cref="Count"/> as written beside its name.</summary>
  public readonly State<string> CountText = new("0");

  /// <summary>Now <paramref name="count"/> of its values fit.</summary>
  public void SetCount(int count)
  {
    if (Count.Value == count)
      return;
    Count.Value = count;
    CountText.Value = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
  }

  /// <summary>Its values are the ones shown.</summary>
  public readonly State<bool> On = new(false);

  public Command Choose { get; }
}
