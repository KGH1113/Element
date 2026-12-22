import fs from 'node:fs';
import path from 'node:path';
import { generate, readLocales } from '../tasks/generate/strings.mjs';

// Copies the sources the UI preview compiles into the Unity fixture, flat:
// every file name is unique across these folders.
const [root, target] = process.argv.slice(2);

// Whole folders: every .cs under each, its subfolders too.
const folders = [
  'Element/Configuration',
  'Element/Domain/Overlay',
  'Element/Domain/Layout',
  'Element/Domain/KeyViewer',
  'Element/Domain/ElementNoteMod',
  // Ports and use cases the settings UI, the layout editor and the overlay use.
  'Element/Application/Updates',
  'Element/Application/Files',
  'Element/Application/Profiles',
  'Element/Application/Settings',
  'Element/Application/Effects',
  'Element/Application/Input',
  'Element/Application/Localization',
  'Element/Application/Fonts',
  'Element/Application/Images',
  'Element/Application/Layout',
  'Element/Application/KeyViewer',
  'Element/Application/Mods',
  // The ElementNoteMod move window and the install it drives.
  'Element/Application/ElementNoteMod',
  'Element/Presentation/ElementNoteMod',
  'Element/Presentation/Localization',
  'Element/Presentation/Ui',
  'Element/Presentation/Settings',
  'Element/Presentation/OverlayEditor',
  'Element/Presentation/Overlay/Canvas',
  'Element/Presentation/Overlay/Covers',
  'Element/Presentation/Overlay/Elements',
  'Element/Presentation/Overlay/Hud',
  'Element/Presentation/Overlay/Text',
  'Element/Presentation/Overlay/Shape',
  'Element/Presentation/Overlay/KeyViewer',
  'Element/Presentation/Overlay/Mods',
  'Element/Presentation/Overlay/Fonts',
  'Element/Presentation/Overlay/Images',
  'Element/Presentation/Overlay/Migration',
];

// Single files from folders whose other files need the running game, the OS
// or ports the preview has no use for.
const files = [
  'Element/Domain/Tweaks/ChatterFilter.cs',
  'Element/Domain/Tweaks/PlanetColorRule.cs',
  'Element/Domain/Judgement/JudgementColors.cs',
  'Element/Domain/Judgement/JudgementLimitPolicy.cs',
  'Element/Domain/Judgement/JudgementLimitRule.cs',
  'Element/Domain/Judgement/JudgementMark.cs',
  'Element/Application/Gameplay/IPlanetPreview.cs',
  // The values texts show; the value writers need the game.
  'Element/Presentation/Overlay/Values/NumberText.cs',
  'Element/Presentation/Overlay/Values/OverlayValues.cs',
  'Element/Presentation/Overlay/Values/ValueNames.cs',
  // The clock, the keys held, the judgment just made and the storages: the editors read and preview them.
  ...['ChangeWatch', 'PreviousWatch', 'ClockValues', 'KeyValues', 'HitValues', 'OverlayStorages', 'StorageNames', 'OverlayKeyLabels']
    .map(name => `Element/Presentation/Overlay/Values/${name}.cs`),
  'Element/Application/Rendering/IRenderVideo.cs',
  'Element/Presentation/Notices/UpdateStatusText.cs',
  'Element/Presentation/Notices/EffectPresetShortcutNotice.cs',
  'Element/Infrastructure/Storage/BundlePlatform.cs',
  'Element/Infrastructure/Storage/KeyViewerRainBundle.cs',
  ...['OverlayFontCatalog', 'OverlayFontFolder', 'InstalledFontList', 'OverlayFontFiles', 'OverlayFontFaces', 'OverlayFontSampling', 'ProfileFileStore', 'OverlayImageFolder']
    .map(name => `Element/Infrastructure/Storage/${name}.cs`),
  ...['IFilePicker', 'FilePickers', 'MacFilePicker', 'WindowsFilePicker']
    .map(name => `Element/Infrastructure/Platform/${name}.cs`),
  'Element/Infrastructure/Mods/ElementClasses.cs',
  'Element/Infrastructure/Game/Play/JudgementMarks.cs',
  ...['PlanetPreviewRenderer', 'PlanetPreviewSource', 'PlanetPreviewSources', 'PlanetPreviewVisual', 'PlanetPreviewObjects']
    .map(name => `Element/Infrastructure/Game/Planets/${name}.cs`),
];

const sources = files.map(file => path.join(root, file));
for (const folder of folders)
  for (const name of fs.readdirSync(path.join(root, folder), { recursive: true }))
    if (name.endsWith('.cs'))
      sources.push(path.join(root, folder, name));
// ElementKit, whole: Kit.cs is only the version now, with nothing of UMM's.
for (const name of fs.readdirSync(path.join(root, 'ElementKit'), { recursive: true }))
  if (name.endsWith('.cs') && !/^(bin|obj)[\\/]/.test(name))
    sources.push(path.join(root, 'ElementKit', name));

const seen = new Map();
for (const source of sources) {
  const name = path.basename(source);
  if (seen.has(name))
    throw new Error(`Two sources named ${name}: ${seen.get(name)} and ${source}`);
  seen.set(name, source);
  let code = fs.readFileSync(source, 'utf8');
  if (/^namespace [\w.]+;$/m.test(code)) code = code.replace(/^namespace ([\w.]+);$/m, 'namespace $1\n{') + '\n}\n';
  fs.writeFileSync(path.join(target, name), code);
}
// The texts, as the mod's build makes them from the locale files.
fs.writeFileSync(path.join(target, 'Strings.g.cs'), generate(readLocales(path.join(root, 'Element/Locales'))));
// Every check file; GameStubs goes with the runtime sources.
for (const check of fs.readdirSync(path.join(root, 'scripts/ui-preview')))
  if (check.endsWith('.cs') && check !== 'GameStubs.cs')
    fs.copyFileSync(path.join(root, 'scripts/ui-preview', check), path.join(target, 'Editor', check));
fs.copyFileSync(path.join(root, 'scripts/ui-preview/GameStubs.cs'), path.join(target, 'GameStubs.cs'));
fs.writeFileSync(path.join(target, 'PreviewAssembly.cs'), '[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]\n');
// ElementUI, which Element's screens are built with: the same pinned DLLs Element ships.
fs.mkdirSync(path.join(target, 'Plugins'), { recursive: true });
for (const dll of ['ElementUI.Core.dll', 'ElementUI.UGUI.dll'])
  fs.copyFileSync(path.join(root, 'vendor/elementui', dll), path.join(target, 'Plugins', dll));
