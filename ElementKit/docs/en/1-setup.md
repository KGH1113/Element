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

## Nothing to call

Element finds the values (`[ValueGroup]`, `[Value]`) and elements (`[Element]`) itself when it loads your mod. There is nothing to call in `Load`, and when you reload the mod in UMM, Element finds them again.

Your mod still turns on as usual without Element. There is one rule: **the rest of your mod doesn't touch your element classes.** Only Element makes them, and the element reads your mod's state (`e.Poll` in [step 3](3-elements.md)). Values are plain static fields, so assigning to them is fine without Element.

## Version

`Kit.ApiVersion` is 1. It goes up only when something is added, and never goes down.

`[Element]` and `[ValueGroup]` record the `ApiVersion` your mod was built with on their own. If your mod was built with a newer ElementKit than Element has, Element doesn't offer those elements and values. It writes that to the log instead, and shows "Update Element to see this element." where a placed element would be. Your mod has nothing to check.

Next: [2. Add values](2-values.md)
