namespace Element.Presentation.Ui.Graphics;

/// <summary>Every icon <see cref="UiIcon"/> draws. Each one is its own glyph; none is drawn by another's code.</summary>
internal enum UiIconKind
{
  Undo,
  Redo,
  Reset,
  Snap,
  Plus,
  Minus,
  Grip,
  Delete,
  Close,
  Text,
  KeyViewer,
  Shape,
  Square,
  Triangle,
  Circle,
  Backspace,
  Back,
  Forward,
  GrowFrom,
  StrokeWidth,
  AlignLeft,
  AlignCenter,
  AlignRight,
  AlignTop,
  AlignMiddle,
  AlignBottom,
  DistributeHorizontal,
  DistributeVertical,
  Font,
  Animate,

  /// <summary>The six comparisons, drawn alike so none reads as a bracket.</summary>
  Less,
  LessOrSame,
  Same,
  NotSame,
  MoreOrSame,
  More,

  /// <summary>Type marks the UI font has no glyph for: an asterisk for "any type", a boxed point for a place, two angles for a comparison.</summary>
  AnyType,
  PlaceType,
  CompareType,

  /// <summary>A keyboard: where words are typed on the keys.</summary>
  Keyboard,

  /// <summary>A fork: a condition, what is compared over its two answers.</summary>
  Fork,

  /// <summary>
  /// The four operators on the keypad, drawn alike and as heavy as the
  /// comparisons: the UI font's own minus sign is much thinner than its + × ÷.
  /// </summary>
  Add,
  Subtract,
  Multiply,
  Divide,
  Extension,
  Check,
  Up,
  Down,

  /// <summary>The settings window's categories, drawn larger.</summary>
  Overlay,
  Tweaks,
  General,
  Effects,

  /// <summary>A chevron pointing right, on a link that opens a page.</summary>
  PageForward,

  /// <summary>The settings window's Back button.</summary>
  PageBack,

  /// <summary>The close button of a window or a picker.</summary>
  WindowClose,

  /// <summary>Two arrows passing each other: flips a gradient.</summary>
  Flip,

  /// <summary>Most of a circle with an arrow on its end: turns a gradient 90°.</summary>
  Rotate,

  /// <summary>A bin with its lid, beside a gradient's picked color.</summary>
  RemoveStop,

  /// <summary>A second sheet behind the first.</summary>
  Duplicate,

  /// <summary>A pencil.</summary>
  Edit,

  /// <summary>An arrow out of a tray, like the system's share icon.</summary>
  Export,

  /// <summary>A magnifying glass, leading a search field.</summary>
  Search,

  /// <summary>Two sheets stacked, one over the other: the drawing order.</summary>
  Layers,

  /// <summary>Float view: sheets standing apart in depth.</summary>
  Float,

  /// <summary>Two small boxes inside a dashed frame: make one group.</summary>
  Group,

  /// <summary>Two small boxes set apart: take a group apart.</summary>
  Ungroup,
  Image,
  Link,
  Unlink,
  Folder,
  FlipDown,
  Upload,

  /// <summary>An arrow down into a tray: a file brought down from the web.</summary>
  Download,

  /// <summary>A cloud: a website, such as GitHub.</summary>
  Cloud,

  /// <summary>Three waves over a dot: the network.</summary>
  Wifi,

  /// <summary>The waves struck through: no network.</summary>
  WifiOff,

  /// <summary>A screen on a stand: this computer.</summary>
  Monitor,

  /// <summary>An hourglass: wait a while.</summary>
  Hourglass,

  /// <summary>A box seen from its corner: a package.</summary>
  Package,

  /// <summary>A hard drive: where files are kept.</summary>
  Drive,

  /// <summary>A padlock: can't be opened or written.</summary>
  Lock,

  /// <summary>A shield with a mark in it: an antivirus.</summary>
  Shield,

  /// <summary>A sheet with its corner folded and a cross on it: a broken file.</summary>
  BrokenFile,

  /// <summary>A rounded square with an N in it: an app, here Element.</summary>
  App,

  /// <summary>A frame with a corner block: where an element sits on the screen.</summary>
  Spot,

  /// <summary>A small bold cross, on a mark the size of a dot: where something broke.</summary>
  Cross,

  /// <summary>A cursive f: a function, put values in and one comes out.</summary>
  Function,

  /// <summary>x with a small y raised after it: to the power of.</summary>
  Power,

  /// <summary>An eye struck through: not shown.</summary>
  Hidden,
  Eye,

  /// <summary>The mouse's arrow: something here is clicked.</summary>
  Pointer,

  /// <summary>A clock face: a time.</summary>
  Clock,

  /// <summary>Three rows with a dot before each: a list.</summary>
  List,
  PreviewPlay,
  Stat,
  Graph,
  Knob,
  KeyCap,
}
