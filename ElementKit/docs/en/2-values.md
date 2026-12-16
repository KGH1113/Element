# 2. Add values

Values are your mod's numbers, times and text that players put into Element's texts and calculations. Your mod puts `[Value]` on a static field and only assigns to it when the value changes.

```csharp
using ElementKit;

[ValueGroup("내 모드", "My mod")]          // the heading in the value list
public static class MyValues
{
    [Value("streak", "연속", "Streak", Sample = 12)]
    public static double Streak = double.NaN;      // NaN means empty

    [Value("since", "마지막 실수 뒤", "Since miss", Sample = 75)]
    public static TimeSpan? Since;                  // null means empty

    [Value("hand", "지금 손", "Hand", Sample = "왼손")]
    public static string Hand;                      // null means empty
}

// where you read the game
MyValues.Streak = streak;
```

## Groups and values

- One static class with `[ValueGroup(Korean, English)]` is one heading in the value list. The `[Value]` fields inside it are the values. They show in the order the fields are written.
- The editor's value list gets one row for your mod, under the name UMM shows, and inside it each group is a heading over its values. However many groups you make, the list has one row.
- Write names in both Korean and English, and keep them short. Leave out units: players add `%` or `keys` themselves.
- `Sample` is the example the editor shows while your mod hasn't given a value yet. It can't be empty.

The field's type is the value's kind.

| Field type | Kind | Empty | `Sample` |
| --- | --- | --- | --- |
| `double`, `float`, `int`, `long` | Number | `double.NaN` (`double`, `float`) | A number |
| `TimeSpan?` | Time: shown as m:ss, calculated in seconds | `null` | Seconds |
| `string` | Text: shown only, not in calculations | `null` | Text |

`int` and `long` can't be empty, so use `double` for a value that needs to be emptied.

## Keys

The key (`"streak"`) is saved in players' texts as `ModId/key`.

- Don't change it once it's public. Texts find the value by its key.
- Start with a lowercase letter, and use lowercase letters, digits and `-`, up to 48 characters, such as `"left-keys"`.
- Keys can't repeat within one mod.

A value that breaks these rules is left out, and the reason goes to the mod log ([Reference](reference.md#log-messages)).

## Assigning

- You can assign from any thread. Element reads the fields once a frame on the main thread, and puts only what changed into texts.
- Assigning the same value again does nothing. Assigning every frame or on every judgment is fine.
- When there is nothing to show (outside a level, before a play starts), empty it: `NaN`, `null`. An empty value shows nothing in texts.
- When you change several values at once, Element isn't guaranteed to read them on the same frame. Each value only needs to be right on its own.

## Turning off and reloading your mod

When your mod is turned off in UMM, its values leave the list and show nothing in texts. When it's turned on again, they come back with their last values. When your mod is reloaded in UMM, Element finds the new fields, and texts that used the values stay as they are.

## Reading in an element

Your mod's elements read the fields with `Poll`. They follow on the frame after a field changes.

```csharp
Polled<double> streak = e.Poll(() => MyValues.Streak);
Text(() => double.IsNaN(streak.Value) ? "" : streak.Value.ToString())
```

Next: [3. Overlay elements](3-elements.md)
