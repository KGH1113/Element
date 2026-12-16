# 2. Add values

Values are your mod's numbers, times and text that players put into Element's texts and calculations. Your mod only calls `Set` when a value changes.

```csharp
using ElementKit;
using ElementKit.Values;

public static class MyValues
{
    public static readonly ValueGroup Group = new("내 모드", "My mod");   // the heading in the value list
    public static readonly NumberValue Streak = Group.Number("streak", "연속", "Streak", sample: 12);
    public static readonly TimeValue Since = Group.Time("since", "마지막 실수 뒤", "Since miss", sampleSeconds: 75);
    public static readonly TextValue Hand = Group.Text("hand", "지금 손", "Hand", sample: "왼손");
}

public static bool Load(UnityModManager.ModEntry mod)
{
    new Harmony(mod.Info.Id).PatchAll();
    return Kit.Attach(mod);   // to turn on without Element, do as in step 1
}

// where you read the game
MyValues.Streak.Set(streak);
```

## Groups and values

- Keep groups and values in `static readonly` fields. `Kit.Attach` finds them in your mod's assembly.
- The editor's value list gets one row for your mod, under the name UMM shows, and inside it each `ValueGroup` is a heading over its values. However many groups you make, the list has one row.
- Write names in both Korean and English, and keep them short. Leave out units: players add `%` or `keys` themselves.
- `sample` is the example the editor shows while your mod hasn't given a value yet. It can't be empty.

| Kind | Make | Give | Read |
| --- | --- | --- | --- |
| Number | `Group.Number(key, 이름, Name, sample)` | `Set(double)` | `Number` |
| Time (shown as m:ss, calculated in seconds) | `Group.Time(key, 이름, Name, sampleSeconds)` | `Set(double seconds)`, `Set(TimeSpan)` | `Seconds` |
| Text (not in calculations) | `Group.Text(key, 이름, Name, sample)` | `Set(string)` | `Text` |

## Keys

The key (`"streak"`) is saved in players' texts as `ModId/key`.

- Don't change it once it's public. Texts find the value by its key.
- Start with a lowercase letter, and use lowercase letters, digits and `-`, up to 48 characters, such as `"left-keys"`.
- Keys can't repeat within one mod.

A value that breaks these rules is left out, and the reason goes to the mod log ([Reference](reference.md#log-messages)).

## Set and Clear

- `Set` with the same value does nothing. Calling it every frame or on every judgment is fine.
- You can call it from any thread, before `Kit.Attach`, and while Element is turned off. Element shows the latest value on the next frame.
- `Clear()` empties the value. Use it when there is nothing to show, such as when a level ends. An empty value shows nothing in texts. `Set` with NaN, infinity or null empties it too.
- `HasValue` says whether there is a value.

## Reloading

When your mod is reloaded in UMM, `Kit.Attach` attaches again and replaces what it attached before. `Kit.Attach` hooks `Kit.Detach` onto your mod's `OnUnload`, so UMM's Reload button is enabled too. Texts that used the values stay as they are, and look empty until the mod attaches again.

## Reading in an element

Your mod's elements read values directly. They follow on the frame after a value changes.

```csharp
Text(() => MyValues.Hand.Text ?? "")
```

Next: [3. Overlay elements](3-elements.md)
