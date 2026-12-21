using Element.Presentation.Ui.Theme;
using ElementUI;
using static ElementUI.UI;
using Font = ElementUI.Font;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// One of the window's three rows: its mark, what it does and, on the right,
/// where it is. The download row opens onto the route while the package comes
/// in; a row that stopped says under it what the player can do.
/// </summary>
internal sealed class MoveRowView : View<MoveViewModel>
{
  /// <summary>The open route's height: its top gap, the stops and their names.</summary>
  public const float RouteHeight = 72;

  // The row's words start after its mark and the gap.
  private const float Indent = 34;

  private readonly int _row;

  public MoveRowView(MoveViewModel vm, int row)
    : base(vm) => _row = row;

  public override View Body
  {
    get
    {
      int row = _row;
      return VStack(
          spacing: 0,
          HStack(
              spacing: 12,
              new MoveStatusIcon(() => VM.RowIcon(row), () => VM.Row(row)).Frame(width: 22, alignment: Alignment.Leading),
              Text(() => VM.RowText(row))
                .Font(Font.Callout)
                .Foreground(() => VM.Row(row) == MoveRowState.Idle ? Colors.Muted : Colors.Foreground)
                .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
              Text(() => VM.RowTrail(row))
                .Font(Font.Caption)
                .Foreground(Colors.Muted)
                .LineLimit(1)
                .Opacity(() => VM.RowTrailOpacity(row))
            )
            .Frame(minHeight: 22),
          row == MoveLook.Download ? Route() : Spacer(0).Frame(height: 0),
          If(
            () => VM.HasFix(row),
            () =>
              Text(() => VM.RowFix(row))
                .Font(Font.Caption)
                .Foreground(Colors.Muted)
                .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading)
                .Padding(new Insets(8, Indent, 0, 0))
          )
        )
        .Padding(new Insets(11, 14, 11, 14));
    }
  }

  // The route opens and closes with the download, eased; what is outside it while it moves is cut off.
  private View Route() =>
    VStack(
        spacing: 5,
        new MoveRouteView(() => VM.Route, () => VM.Pulse, () => VM.Shake).Frame(height: MoveRouteView.Height),
        HStack(spacing: 0, Name(MoveLook.GitHub, Alignment.Leading), Name(MoveLook.Internet, Alignment.Center), Name(MoveLook.Computer, Alignment.Trailing))
      )
      // Room on the right for the cross on the last stop's corner, which the clip would cut.
      .Padding(new Insets(12, Indent, 0, 6))
      .Frame(height: RouteHeight, alignment: Alignment.Top)
      .Opacity(() => VM.RouteOpen ? 1f : 0f)
      .Frame(height: () => VM.RouteOpen ? RouteHeight : 0f, alignment: Alignment.Top)
      .ClipShape(Rectangle())
      .Animation(Motion.CriticallyDamped(.32f, 26), () => VM.RouteOpen);

  // A stop's name under it, in the error color where it broke.
  private View Name(int node, Alignment alignment) =>
    Text(() => VM.NodeLabel(node))
      .Font(Font.Caption.Sized(12))
      .Foreground(() => VM.NodeBad(node) ? (UiColor)UiPalette.Error : Colors.Muted)
      .LineLimit(1)
      .Frame(maxWidth: float.PositiveInfinity, alignment: alignment);
}
