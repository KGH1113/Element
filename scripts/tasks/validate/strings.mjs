// Checks what a compiler can't about the texts in Element/Locales
// (docs/process/localization.md):
// - no Korean and no text shown to the player is left in the C# code;
// - every text is used;
// - a text with two or more values gets them by name, so a sentence may
//   change their order in one language without mixing them up.
import fs from 'node:fs';
import path from 'node:path';
import { LocaleProblems, readLocales } from '../generate/strings.mjs';

const root = path.resolve(process.argv[2] ?? '.');
const element = path.join(root, 'Element');

// Korean in code that is no text of Element's screens, and why.
const saved = 'names earlier versions saved in the settings';
const korean = new Map([
  ['Element/Presentation/Localization/Particle.cs', 'the grammar of Korean particles'],
  ['Element/Domain/Overlay/Defaults/OverlayElementMigration.cs', saved],
  ['Element/Application/Settings/SettingsMigrator.cs', saved],
  ['Element/Infrastructure/Game/Effects/EffectLevelFilter.cs', "a value of ADOFAI's level files"],
  ['Element/Infrastructure/Mods/ElementClasses.cs', 'a log line for mod authors, with an example'],
  ['Element/Domain/ElementNoteMod/ElementNoteModViewer.cs', "another mod's element, named in both languages as mods do"],
]);
// Words that are the same in every language: names of products and units.
const names = /^(?:Element|ElementNote|ElementNoteMod|ADOFAI|GitHub|MapleStory|TUFReplay|DM Note|UMM|BPM|KPS|FPS|JSON|Otto|SFX|RGB|HEX|Hex|px|ms|Esc|Enter|Tab|Ctrl|Cmd|Shift|Alt|[A-Z])$/;

const problems = [];
const report = (file, line, message) => problems.push(`${file}(${line},1): error TEXT: ${message}`);

function filesUnder(dir) {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap(entry => {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) return entry.name === 'bin' || entry.name === 'obj' ? [] : filesUnder(full);
    return entry.name.endsWith('.cs') ? [full] : [];
  });
}

/** The code with its comments blanked and its literals blanked but listed, all in their places. */
function read(file) {
  const text = fs.readFileSync(file, 'utf8');
  const literals = [];
  const blank = part => part.replace(/[^\n]/g, ' ');
  const pattern = /\/\/[^\n]*|\/\*[\s\S]*?\*\/|'(?:[^'\\\n]|\\.)+'|\$?@\$?"(?:[^"]|"")*"|\$?"(?:[^"\\\n]|\\.)*"/g;
  const code = text.replace(pattern, (part, at) => {
    if (part.startsWith('/')) return blank(part);
    if (!part.startsWith("'")) literals.push({ at, text: part.slice(part.indexOf('"') + 1, -1) });
    return part[0] === "'" ? blank(part) : part.slice(0, part.indexOf('"') + 1) + blank(part.slice(part.indexOf('"') + 1, -1)) + '"';
  });
  const line = at => text.slice(0, at).split('\n').length;
  return { name: path.relative(root, file).split(path.sep).join('/'), code, literals, line };
}

// ---- The texts, by the path the code calls them with ----

let areas;
try {
  areas = readLocales(path.join(element, 'Locales'));
} catch (problem) {
  if (!(problem instanceof LocaleProblems)) throw problem;
  console.error(problem.problems.join('\n'));
  process.exit(1);
}
const member = key => key[0].toUpperCase() + key.slice(1);
const texts = new Map();
const collect = (group, at, area) => {
  if (group.byId) texts.set(at, { area, values: [], used: false });
  else {
    for (const { key, values } of group.texts) texts.set(`${at}.${member(key)}`, { area, values, used: false });
    for (const child of group.children) collect(child, `${at}.${member(child.name)}`, area);
  }
};
for (const area of areas) collect(area, member(area.name), area.name);

// ---- The code ----

/** The argument list that opens at <paramref>open</paramref>, split at its top-level commas. */
function argumentsAt(code, open) {
  const found = [];
  let depth = 0;
  let from = open + 1;
  for (let at = open; at < code.length; at++) {
    if ('([{'.includes(code[at])) depth++;
    else if (')]}'.includes(code[at]) && --depth === 0) {
      found.push(code.slice(from, at));
      return found;
    } else if (code[at] === ',' && depth === 1) {
      found.push(code.slice(from, at));
      from = at + 1;
    }
  }
  return found;
}

// What a view or a panel shows when it is handed a text.
const shows = /\b(?:Text|Button|Label|TextField|ShowNote|Tooltip|Placeholder)\(\s*(?:\(\)\s*=>\s*)?\$?@?$/;
const isView = code => /^using static ElementUI\.UI;/m.test(code) || code.includes('GUILayout.');
for (const file of filesUnder(element)) {
  const { name, code, literals, line } = read(file);
  for (const { at, text } of literals) {
    if (/[ᄀ-ᇿ㄰-㆏가-힣]/.test(text)) {
      if (!korean.has(name)) report(name, line(at), `Korean in the code: "${text}". Texts live in Element/Locales`);
      continue;
    }
    const words = text.replace(/^[^A-Za-z]+|[^A-Za-z]+$/g, '');
    if (words.length > 1 && !names.test(words) && isView(code) && shows.test(code.slice(Math.max(0, at - 80), at)))
      report(name, line(at), `a text in the code: "${text}". Texts live in Element/Locales`);
  }

  // T, Common, … and Strings itself: what each name in this file stands for.
  const roots = new Map([['Strings', '']]);
  for (const [, alias, target] of code.matchAll(/^using (\w+) = Element\.Presentation\.Localization\.Strings\.([\w.]+);/gm))
    roots.set(alias, target);
  const calls = new RegExp(`(?<![\\w.])(?:Element\\.Presentation\\.Localization\\.)?(${[...roots.keys()].join('|')})((?:\\s*\\.\\s*\\w+)+)`, 'g');
  for (const match of code.matchAll(calls)) {
    const steps = match[2].replace(/\s/g, '').slice(1).split('.');
    const start = roots.get(match[1]);
    let at = start;
    for (const step of steps) {
      at = at ? `${at}.${step}` : step;
      const found = texts.get(at);
      if (!found) continue;
      found.used = true;
      const open = match.index + match[0].length;
      if (found.values.length > 1 && code[open] === '(')
        for (const argument of argumentsAt(code, open))
          if (!/^\s*\w+\s*:(?!:)/.test(argument))
            report(name, line(open), `${at} has ${found.values.length} values; name them: ${found.values.map(value => value.name + ': …').join(', ')}`);
      break;
    }
  }
}

for (const [at, { area, used }] of texts)
  if (!used) problems.push(`Element/Locales/ko/${area}.json(1,1): error TEXT: Strings.${at} is not used`);

if (problems.length > 0) {
  console.error(problems.join('\n'));
  console.error(`\n${problems.length} problem(s) with texts. The rules: docs/process/localization.md`);
  // Not process.exit: a long list may still be on its way out.
  process.exitCode = 1;
} else console.log(`Texts: ${texts.size} in ${areas.length} areas, in both languages, all used, none left in the code.`);
