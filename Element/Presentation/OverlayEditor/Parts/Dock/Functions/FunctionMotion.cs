using System;
using System.Collections.Generic;
using Element.Presentation.OverlayEditor.Parts.Dock.Keypad;
using ElementUI;
using UnityEngine;

namespace Element.Presentation.OverlayEditor.Parts.Dock.Functions;

/// <summary>
/// One clock for a dock's cards, focus ring and the opening between rows.
/// Keep the closed card edges and the current and previous poses. Each move
/// starts at the on-screen position and velocity, even halfway through a turn.
/// </summary>
internal sealed class FunctionMotion : IDisposable
{
  private readonly struct Pose
  {
    public Pose(Vector4 edges, Vector4 velocity = default)
    {
      Edges = edges;
      Velocity = velocity;
    }

    public readonly Vector4 Edges;
    public readonly Vector4 Velocity;
  }

  // A function's real inputs have nonnegative indices.
  public const int Focus = -1,
    Opening = -2,
    Heading = -3,
    Fork = -4,
    Grid = -5;
  public const int Preview = -6,
    Result = -7,
    Direction = -8,
    Marker = -9;
  public const int Stem = -10,
    LeftDrop = -11,
    RightDrop = -12,
    Check = -13,
    Cross = -14;

  public static int Bar(int slot) => -15 - slot;

  public static int Label(int slot) => -15 - FunctionFormViewModel.MostSlots - slot;

  private const int FirstKey = -100;

  public static int Key(char character) => FirstKey - character;

  // Resting card edges before opening a gap, for the return journey.
  private readonly Dictionary<SlotIdentity, Pose> _whole = new();
  private float _fromOpen;
  private bool _open;

  private Dictionary<SlotIdentity, Pose> _previous = new();
  private Dictionary<SlotIdentity, Pose> _drawn = new();
  private readonly AnimatedFloat _clock;
  private float _duration;
  private readonly State<float> _time = new(1);
  public readonly State<bool> Closing = new(false);
  public readonly State<bool> HasOperatorRow = new(false);

  public FunctionMotion()
  {
    _clock = new AnimatedFloat(Advance);
    _clock.Snap(1);
  }

  public bool Running => _clock.Value < 1;

  public bool TryFrame(SlotIdentity id, out Frame frame)
  {
    if (_drawn.TryGetValue(id, out Pose pose))
    {
      Vector4 e = pose.Edges;
      frame = new Frame(e.x, e.y, e.z - e.x, e.w - e.y);
      return true;
    }
    frame = default;
    return false;
  }

  public float Time
  {
    [Pure]
    get => _time.Value;
  }

  public readonly State<float> Progress = new(1);
  public readonly State<float> Expansion = new(0);
  public readonly State<float> KeyOpacity = new(0);
  public readonly State<float>[] KeyRows = { new(1), new(1), new(1), new(1), new(1) };
  private float _travel,
    _gridHeight;
  private bool _continuing;

  public void Begin(bool animate, bool across, bool opening, bool closing)
  {
    if (!animate)
      _whole.Clear();
    else if (opening && !_open && !Closing.Value)
    {
      _whole.Clear();
      foreach (var pair in _drawn)
        if (pair.Key.Slot >= 0)
          _whole.Add(pair.Key, pair.Value);
    }
    _travel = 0;
    _continuing = opening && _open;
    _fromOpen = Expansion.Value;
    _open = opening;
    if (animate)
    {
      // Several selections can arrive before the next layout.
      if (_drawn.Count != 0)
        (_previous, _drawn) = (_drawn, _previous);
      _drawn.Clear();
      _duration = across ? .28f : .36f;
      Closing.Value = closing;
      _clock.Snap(0);
    }
    else
    {
      _previous.Clear();
      _drawn.Clear();
      if (_clock.Value == 1)
        Advance(1);
      else
        _clock.Snap(1);
    }
  }

  private void Advance(float time)
  {
    _time.Value = time;
    float u = 1 - time;
    float progress = 1 - (5 - 4 * u) * u * u * u * u;
    Progress.Value = progress;
    Expansion.Value = Mathf.LerpUnclamped(_fromOpen, _open ? 1 : 0, progress);
    KeyOpacity.Value = Mathf.SmoothStep(0, 1, (Expansion.Value - .55f) / .4f);
    RevealRows(progress);
    if (time >= 1)
    {
      _previous.Clear();
      if (!_open)
        _whole.Clear();
      // Only controls that participate in the final layout belong to the
      // next transition. Discard any retiring or hidden copies.
      _drawn.Clear();
      Closing.Value = false;
    }
  }

  // When a row passes through the keyboard, the keys pass behind it in
  // sequence. Moving to another field on the same row leaves every key lit.
  private void RevealRows(float progress)
  {
    float height = _gridHeight;
    float key = KeypadView.GridKeyHeightIn(height);
    float top = _travel > 0 ? height - (height + _travel) * progress : _travel + (height - _travel) * progress;
    float bottom = top + Mathf.Abs(_travel);
    for (int i = 0; i < KeyRows.Length; i++)
    {
      float y = i == 0 ? 0 : KeypadView.ShortHeight + KeypadView.Gap + (i - 1) * (key + KeypadView.Gap);
      float distance = Mathf.Max(top - y - (i == 0 ? KeypadView.ShortHeight : key), y - bottom);
      KeyRows[i].Value = _travel == 0 || progress >= 1 ? 1 : Mathf.SmoothStep(0, 1, (distance + 6) / 8);
    }
  }

  public Frame Draw(SlotIdentity id, Frame target, int selected)
  {
    Vector4 end = new(target.X, target.Y, target.Right, target.Bottom);
    if (!Running)
    {
      _drawn[id] = new Pose(end);
      return target;
    }

    // The first flush also advances animations. Start at placement, after
    // that step, so an arbitrarily long previous frame can't skip the start.
    if (_clock.Target == 0)
      _clock.Set(1, ElementUI.Motion.Linear(_duration));
    bool window = id.Slot == Opening || id.Slot == Heading || id.Slot <= FirstKey;
    SlotIdentity selectedId = new(id.Function, selected);
    if (id.Slot == Grid && _continuing && _previous.TryGetValue(id, out Pose grid))
    {
      _gridHeight = target.Height;
      _travel = target.Y - grid.Edges.y;
    }
    if (!_previous.TryGetValue(id, out Pose start))
    {
      bool anchor = _previous.TryGetValue(selectedId, out Pose slot);
      if ((window || id.Slot == Grid) && _open && !_continuing)
        start = new Pose(Shut(id.Slot, end, anchor ? slot.Edges.w + FunctionMorphView.Spacing : target.Y));
      else if (id.Slot == Focus && anchor)
        start = slot;
      else
        start = new Pose(end);
    }

    if (
      id.Slot == Focus
      && _previous.TryGetValue(selectedId, out Pose pressed)
      && (!_continuing || Mathf.Abs(pressed.Edges.y - start.Edges.y) > 45)
    )
      start = pressed;
    if (window && Closing.Value && selected >= 0)
    {
      float anchor = _whole.TryGetValue(selectedId, out Pose origin)
        ? origin.Edges.w + FunctionMorphView.Spacing
        : target.Bottom;
      end = Shut(id.Slot, end, anchor);
    }

    Pose pose = Interpolate(start, end, _clock.Value, _duration);
    if (id.Slot == Focus || id.Slot <= FirstKey)
      pose = Arc(id.Slot, start, end, pose, _clock.Value, _duration);
    _drawn[id] = pose;
    // Its keys are individually placed. The grid itself remains the layout reference.
    if (id.Slot == Grid)
      return target;
    Vector4 p = pose.Edges;
    return new Frame(p.x, p.y, Mathf.Max(0, p.z - p.x), Mathf.Max(0, p.w - p.y));
  }

  // Reveal real controls through a widening space instead of stretching their type.
  private static Vector4 Shut(int part, Vector4 bounds, float anchor)
  {
    return part == Heading ? bounds - new Vector4(0, 12, 0, 12) : new Vector4(bounds.x, anchor, bounds.z, anchor);
  }

  // Let the leading edge of a selection get there before the trailing
  // edge. Operators turn a corner from a row into a column, narrowing on
  // the bend so they don't cover each other. The bend and its speed are
  // both zero at the ends, and the speed is carried through a retarget.
  private static Pose Arc(int part, Pose from, Vector4 to, Pose pose, float t, float duration)
  {
    float dx = Mathf.Abs(to.x + to.z - from.Edges.x - from.Edges.z) * .5f;
    if (dx < 1)
      return pose;
    float lead = part == Focus ? 0 : dx * .22f;
    float squeeze = part == Focus ? -Mathf.Min(56, dx * .32f) : Mathf.Min(23, dx * .23f);
    Vector4 bend = new(lead + squeeze, 0, lead - squeeze, 0);
    float u = 1 - t;
    float p = 1 - (1 + 4 * t) * u * u * u * u;
    float rate = 20 * t * u * u * u / duration;
    float both = p * (1 - p);
    return new Pose(pose.Edges + bend * (16 * both * both), pose.Velocity + bend * (32 * both * (1 - 2 * p) * rate));
  }

  // The Hermite curve has zero speed and acceleration at rest. Its second
  // basis carries the incoming velocity. Limit the coast on a sudden reversal.
  private static Pose Interpolate(Pose from, Vector4 end, float t, float seconds)
  {
    float u = 1 - t;
    float cube = u * u * u;
    Vector4 distance = end - from.Edges;
    Vector4 tangent = from.Velocity * seconds;
    for (int i = 0; i < 4; i++)
    {
      float d = distance[i];
      tangent[i] = Mathf.Clamp(tangent[i], Mathf.Min(-80, 5 * d), Mathf.Max(80, 5 * d));
    }
    return new Pose(
      end - distance * ((1 + 4 * t) * u * cube) + tangent * (t * u * cube),
      (distance * (20 * t) + tangent * (1 - 5 * t)) * (cube / seconds)
    );
  }

  public void Dispose() => _clock.Dispose();
}
