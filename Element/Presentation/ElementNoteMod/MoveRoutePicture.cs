using System;
using Element.Presentation.Ui.Graphics;

namespace Element.Presentation.ElementNoteMod;

/// <summary>
/// The route GitHub → the internet → this computer at one moment: how far
/// the package came along it, where it broke, and each stop's look.
/// </summary>
internal readonly struct MoveRoutePicture : IEquatable<MoveRoutePicture>
{
  public MoveRoutePicture(
    float fill,
    float cut,
    bool head,
    bool headWaits,
    MoveNodeState github,
    MoveNodeState internet,
    MoveNodeState computer,
    UiIconKind githubIcon,
    UiIconKind internetIcon,
    UiIconKind computerIcon
  )
  {
    Fill = fill;
    Cut = cut;
    Head = head;
    HeadWaits = headWaits;
    GitHub = github;
    Internet = internet;
    Computer = computer;
    GitHubIcon = githubIcon;
    InternetIcon = internetIcon;
    ComputerIcon = computerIcon;
  }

  /// <summary>How far the package came, 0 (GitHub) to 1 (this computer).</summary>
  public float Fill { get; }

  /// <summary>Where the line broke, 0 to 1; NaN when it didn't.</summary>
  public float Cut { get; }

  /// <summary>Whether the moving head shows at the end of the fill.</summary>
  public bool Head { get; }

  /// <summary>Whether the head waits there, pulsing, while the install tries again.</summary>
  public bool HeadWaits { get; }

  public MoveNodeState GitHub { get; }

  public MoveNodeState Internet { get; }

  public MoveNodeState Computer { get; }

  public UiIconKind GitHubIcon { get; }

  public UiIconKind InternetIcon { get; }

  public UiIconKind ComputerIcon { get; }

  public MoveNodeState State(int node) =>
    node switch
    {
      0 => GitHub,
      1 => Internet,
      _ => Computer,
    };

  public UiIconKind Icon(int node) =>
    node switch
    {
      0 => GitHubIcon,
      1 => InternetIcon,
      _ => ComputerIcon,
    };

  public bool Equals(MoveRoutePicture other) =>
    Fill.Equals(other.Fill)
    && Cut.Equals(other.Cut)
    && Head == other.Head
    && HeadWaits == other.HeadWaits
    && GitHub == other.GitHub
    && Internet == other.Internet
    && Computer == other.Computer
    && GitHubIcon == other.GitHubIcon
    && InternetIcon == other.InternetIcon
    && ComputerIcon == other.ComputerIcon;

  public override bool Equals(object obj) => obj is MoveRoutePicture other && Equals(other);

  public override int GetHashCode()
  {
    unchecked
    {
      int hash = Fill.GetHashCode() * 397 ^ Cut.GetHashCode();
      hash = hash * 397 ^ (int)GitHub ^ (int)Internet << 2 ^ (int)Computer << 4;
      return hash * 397 ^ (int)GitHubIcon ^ (int)InternetIcon << 8 ^ (int)ComputerIcon << 16;
    }
  }
}
