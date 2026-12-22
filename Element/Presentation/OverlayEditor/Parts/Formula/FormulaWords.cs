using Element.Domain.Overlay.Variables;
using Element.Presentation.OverlayEditor.Parts.Grow;
using T = Element.Presentation.Localization.Strings.Functions;

namespace Element.Presentation.OverlayEditor.Parts.Formula;

/// <summary>The words a variable reads with in the editors, in the language shown.</summary>
internal static class FormulaWords
{
  /// <summary>"만약 … 이면 … 아니면", true and false, and the points' names, in the language shown now.</summary>
  public static OverlayVariableWords Current =>
    new(T.Formula.If, T.SlotById("then"), T.SlotById("otherwise"), T.Formula.Yes, T.Formula.No)
    {
      Point = GrowPickerViewModel.ShortName,
      Function = FunctionNames.Name,
      Sign = FunctionNames.Sign,
      And = T.Formula.And,
      Or = T.Formula.Or,
    };
}
