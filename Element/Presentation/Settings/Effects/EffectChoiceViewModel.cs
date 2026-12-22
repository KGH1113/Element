using Element.Configuration.Effects;
using ElementUI;
using T = Element.Presentation.Localization.Strings.Effects;

namespace Element.Presentation.Settings.Effects;

/// <summary>One effect in the preset editor: its name, what removing it does, and whether the draft removes it.</summary>
internal sealed class EffectChoiceViewModel : ViewModel
{
  public readonly EffectDefinition Definition;

  // The flag's name, which the locale files list the effect's words under.
  private readonly string _id;

  public string Title
  {
    [ElementUI.Pure]
    get => T.NameById(_id);
  }

  public string Description
  {
    [ElementUI.Pure]
    get => T.DescriptionById(_id);
  }

  /// <summary>The draft removes this effect.</summary>
  public bool Removed;

  public EffectChoiceViewModel(EffectDefinition definition)
  {
    Definition = definition;
    _id = definition.Flag.ToString();
  }
}
