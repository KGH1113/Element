# ElementKit

[한국어](../ko/README.md)

`ElementKit` is a library for other ADOFAI mods to add values and overlay elements to Element.

- **Values.** Players put the numbers, times and text your mod works out into Element's texts. Your mod puts `[Value]` on a static field and only assigns to it.
- **Overlay elements.** Players add, move, align and scale the elements your mod draws, like Element's own. Element takes care of layout, undo and saving to profiles.
- **Toolbars and editing screens.** Your mod lays out the toolbar that shows when its element is selected, and the element's editing screen, as it likes. Element gives parts such as its bar, the Edit element button, Grow from, the preview and the property column, and keeps editing actions such as Cancel, Done and Undo.

Everything players see is written with [ElementUI](https://github.com/KGH1113/ElementUI). `ApiVersion` is 4. Use [`Kit.Current` and `Kit.Watch`](reference.md#reading-and-watching-applied-settings) to read the profile and settings applied in the game and hear when they change.

## Read in order

1. [Setup](1-setup.md): reference ElementKit. Your mod still turns on as usual without Element.
2. [Add values](2-values.md): `[ValueGroup]` and `[Value]`, key rules.
3. [Overlay elements](3-elements.md): the settings class, what players see (`Body`), what an element reads.
4. [Toolbar](4-toolbar.md): your own layout for the bar that shows when the element is selected.
5. [Editing screen](5-editing-screen.md): your own layout for the element's whole editing screen.
6. [Draw separately over the game screen](6-screen-surface.md): elements that use their own window or a native layer, and keeping settings changed in code.

[Reference](reference.md) lists every public member, where the parts work, the log messages and changes by API version.
