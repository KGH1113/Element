# 1. Setup

ElementKit.dll and ElementUI.Core.dll come with Element (`Mods/Element/Runtime/versions/<version>/`). Your mod references them only to compile, and doesn't ship them. If a copy gets into your mod's folder, the types split in two and Element can't find your mod's elements.

## References

```xml
<!-- MyMod.csproj -->
<ItemGroup>
  <Reference Include="ElementKit">
    <HintPath>(ADOFAI folder)/Mods/Element/Runtime/versions/(Element version)/ElementKit.dll</HintPath>
    <Private>false</Private>
  </Reference>
  <!-- if you draw elements -->
  <Reference Include="ElementUI.Core">
    <HintPath>(same folder)/ElementUI.Core.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
```

```json
// Info.json: loads after Element when Element is there. Without Element the mod still turns on.
"LoadAfter": ["Element"]
```

Add the ElementUI analyzer (`ElementUI.Analyzers.dll`) too, and the build points out code the screen can't follow (UI001…).

## Turning on without Element

Without Element, a method that uses ElementKit types fails before it runs. So there are two rules.

- **Only Element makes your element classes.** If the rest of your mod doesn't touch them, your mod turns on as usual without Element. Let the element read your mod's state (`e.Poll` in [step 3](3-elements.md)).
- **Your mod makes the value calls itself.** `Kit.Attach` and `Set` call ElementKit, so put those calls in methods of their own and call them only when Element is there.

```csharp
// The only place that calls ElementKit.
internal static class ElementLink
{
    private static bool _present;

    public static void Attach(UnityModManager.ModEntry mod)
    {
        try
        {
            AttachValues(mod);
            _present = true;
        }
        catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException)
        {
            mod.Logger.Log("Element isn't installed, so the values have nowhere to show.");
        }
    }

    public static void ShowStreak(int streak)
    {
        if (_present)
            SetStreak(streak);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AttachValues(UnityModManager.ModEntry mod) => Kit.Attach(mod);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SetStreak(int streak) => MyValues.Streak.Set(streak);
}
```

## Version

`Kit.ApiVersion` is 1. It goes up only when something is added, and never goes down.

The constant is compiled into your mod, so read the running Element's version by reflection. You need this only when you use something newer than the oldest Element you support.

```csharp
// Read from the ElementKit that Element loaded. 0 means no Element, or an Element from before ApiVersion.
static int RunningApiVersion()
{
    foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        if (assembly.GetName().Name == "ElementKit")
            return assembly.GetType("ElementKit.Kit")?.GetField("ApiVersion")?.GetRawConstantValue() as int? ?? 0;
    return 0;
}
```

Next: [2. Add values](2-values.md)
