// Turns the texts in Element/Locales into Strings, the typed members the code
// shows them with: a missing text, a misspelled key or a forgotten argument
// stops the build. The mod's build and the Unity preview both run this.
//
//   node strings.mjs <locales folder> <output.cs>
//
// The files, their format and the rules checked here: docs/process/localization.md.
import fs from 'node:fs';
import path from 'node:path';

export const languages = ['ko', 'en'];
const hangul = /[ᄀ-ᇿ㄰-㆏가-힣]/;
const reserved = new Set(['Equals', 'GetHashCode', 'GetType', 'ToString', 'ReferenceEquals', 'MemberwiseClone', 'Finalize']);

/** Every problem found, each with the file and the place in it. */
export class LocaleProblems extends Error {
  constructor(problems) {
    super(problems.join('\n'));
    this.problems = problems;
  }
}

// ---- Reading a file, keeping where each text stands ----

function readJson(file, report) {
  const text = fs.readFileSync(file, 'utf8');
  let at = 0;
  const place = index => {
    const before = text.slice(0, index).split('\n');
    return { file, line: before.length, column: before[before.length - 1].length + 1 };
  };
  const fail = message => {
    report(place(at), message);
    throw new LocaleProblems([]);
  };
  const space = () => {
    while (/\s/.test(text[at] ?? '')) at++;
  };
  const string = () => {
    const from = at;
    if (text[at] !== '"') fail('expected a text in double quotes');
    at++;
    while (at < text.length && text[at] !== '"') at += text[at] === '\\' ? 2 : 1;
    at++;
    try {
      return JSON.parse(text.slice(from, at));
    } catch {
      at = from;
      return fail('this text is not valid JSON');
    }
  };
  const object = () => {
    const entries = new Map();
    at++;
    for (space(); text[at] !== '}'; space()) {
      const where = place(at);
      const key = string();
      if (entries.has(key)) report(where, `"${key}" is here twice`);
      space();
      if (text[at++] !== ':') fail('expected ":"');
      space();
      const value = text[at] === '{' ? object() : string();
      entries.set(key, { value, where });
      space();
      if (text[at] === ',') at++;
      else if (text[at] !== '}') fail('expected "," or "}"');
    }
    at++;
    return entries;
  };
  space();
  if (text[at] !== '{') fail('a locale file is one object');
  const root = object();
  space();
  if (at < text.length) fail('nothing may follow the object');
  return root;
}

// ---- A text and its places for values ----

// {{name}} a text, {{count}} and {{name, number}} a whole number, {{name|을/를}} the particle that fits the name.
function parts(text, where, report) {
  const found = [];
  let rest = 0;
  for (const match of text.matchAll(/\{\{([^{}]*)\}\}/g)) {
    if (match.index > rest) found.push({ text: text.slice(rest, match.index) });
    rest = match.index + match[0].length;
    const inside = match[1].match(/^([a-z][a-zA-Z0-9]*)(?:(, number)|\|([가-힣]+)\/([가-힣]+))?$/);
    if (!inside) {
      report(where, `${match[0]} is not a place for a value`);
      continue;
    }
    const [, name, number, closed, open] = inside;
    found.push(closed ? { name, particle: [closed, open] } : { name, type: number || name === 'count' ? 'int' : 'string' });
  }
  if (rest < text.length) found.push({ text: text.slice(rest) });
  if (/\{\{|\}\}/.test(found.map(part => part.text ?? '').join('')))
    report(where, 'a place for a value is not closed');
  return found;
}

function argumentsOf(messages) {
  const found = new Map();
  for (const message of messages)
    for (const part of message)
      if (part.name && !part.particle) found.set(part.name, found.get(part.name) === 'int' ? 'int' : part.type);
  // By name, so moving a value inside a sentence never changes the order of the arguments.
  return [...found].sort(([a], [b]) => (a < b ? -1 : 1)).map(([name, type]) => ({ name, type }));
}

function checkWords(language, text, where, report) {
  if (text.length === 0) report(where, 'an empty text');
  if (text !== text.trim()) report(where, 'a space at an end; put the whole sentence in one text');
  if (/ {2}/.test(text)) report(where, 'two spaces in a row');
  if (text.includes('...')) report(where, 'write … instead of ...');
  if (language === 'en') {
    if (hangul.test(text)) report(where, 'Korean in an English text');
    if (/[’‘]/.test(text)) report(where, "write ' in an English text; a name goes in “ ”");
    if (/judgement/i.test(text)) report(where, 'write judgment');
  }
  if (language === 'ko') {
    const formal = text.match(/[가-힣]*(?:니다|십시오)(?![가-힣])/);
    if (formal) report(where, `${formal[0]}: Element speaks in 해요체`);
  }
}

// ---- Both languages together ----

const memberName = key => key[0].toUpperCase() + key.slice(1);

/** The texts of one group in every language, checked against each other. */
function join(groups, name, report) {
  const texts = [];
  const children = [];
  const byId = name.endsWith('ById');
  const keys = new Map();
  for (const language of languages)
    for (const [key, entry] of groups[language]) {
      const plural = typeof entry.value === 'string' && key.match(/^(.+)_(one|other)$/);
      const base = plural ? plural[1] : key;
      if (!keys.has(base)) keys.set(base, {});
      const forms = (keys.get(base)[language] ??= {});
      forms[plural ? plural[2] : 'all'] = entry;
    }
  for (const [key, both] of keys) {
    const where = Object.values(both.ko ?? both.en)[0].where;
    const missing = languages.find(language => !both[language]);
    if (missing) {
      report(where, `"${key}" is missing in ${missing}`);
      continue;
    }
    if (!byId && !/^[a-z][a-zA-Z0-9]*$/.test(key)) {
      report(where, `"${key}" is not a camelCase key`);
      continue;
    }
    const nested = languages.map(language => both[language].all?.value instanceof Map);
    if (nested[0] !== nested[1]) {
      report(where, `"${key}" is a text in one language and a group in the other`);
      continue;
    }
    if (memberName(key) === memberName(name)) report(where, `"${key}" has the name of the group it is in`);
    if (reserved.has(memberName(key))) report(where, `"${key}" is a name C# keeps for itself`);
    if (nested[0]) {
      children.push({
        name: key,
        ...join({ ko: both.ko.all.value, en: both.en.all.value }, key, report),
      });
      continue;
    }
    const forms = {};
    for (const language of languages) {
      forms[language] = {};
      for (const [form, entry] of Object.entries(both[language])) {
        checkWords(language, entry.value, entry.where, report);
        forms[language][form] = { source: entry.value, parts: parts(entry.value, entry.where, report) };
      }
      const written = Object.keys(forms[language]);
      if (written.length > 1 || written[0] !== 'all')
        if (language === 'ko') report(both.ko[written[0]].where, `"${key}": Korean has no plural; write one text`);
        else if (written.sort().join() !== 'one,other')
          report(both.en[written[0]].where, `"${key}" needs both ${key}_one and ${key}_other`);
        else if (forms.en.one.source === forms.en.other.source)
          report(both.en.one.where, `"${key}" reads the same for one and for many; write one text`);
    }
    const values = argumentsOf([...Object.values(forms.ko), ...Object.values(forms.en)].map(form => form.parts));
    for (const language of languages)
      for (const [form, message] of Object.entries(forms[language])) {
        const own = argumentsOf([message.parts]);
        for (const value of values)
          // "1 profile" may say the number in words.
          if (!own.some(other => other.name === value.name) && !(form === 'one' && value.name === 'count'))
            report(both[language][form].where, `"${key}" has no {{${value.name}}} in ${language}`);
        for (const part of message.parts) {
          if (part.particle && language !== 'ko') report(both[language][form].where, 'only Korean has particles');
          if (part.particle && !values.some(value => value.name === part.name))
            report(both[language][form].where, `"${key}": a particle for {{${part.name}}}, which is not in the text`);
        }
      }
    if (forms.en.one && !values.some(value => value.name === 'count'))
      report(where, `"${key}" has a plural but no {{count}}`);
    if (byId && values.length > 0) report(where, `"${key}": a text found by its id has no places for values`);
    texts.push({ key, forms, values });
  }
  return { texts, children, byId };
}

/** Reads every locale file under <paramref>folder</paramref>; throws LocaleProblems when they don't fit together. */
export function readLocales(folder) {
  const problems = [];
  const report = ({ file, line, column }, message) =>
    problems.push(`${path.relative(process.cwd(), file)}(${line},${column}): error LOCALE: ${message}`);
  const names = Object.fromEntries(
    languages.map(language => [
      language,
      fs
        .readdirSync(path.join(folder, language))
        .filter(name => name.endsWith('.json'))
        .sort(),
    ])
  );
  const areas = [];
  for (const name of new Set([...names.ko, ...names.en])) {
    const missing = languages.find(language => !names[language].includes(name));
    if (missing) {
      problems.push(`${path.join(folder, missing, name)}(1,1): error LOCALE: this file is missing`);
      continue;
    }
    const area = path.basename(name, '.json');
    try {
      const groups = Object.fromEntries(
        languages.map(language => [language, readJson(path.join(folder, language, name), report)])
      );
      areas.push({ name: area, ...join(groups, area, report) });
    } catch (problem) {
      if (!(problem instanceof LocaleProblems)) throw problem;
    }
  }
  if (problems.length > 0) throw new LocaleProblems(problems);
  return areas;
}

// ---- C# ----

const literal = text =>
  '"' + text.replace(/\\/g, '\\\\').replace(/"/g, '\\"').replace(/\n/g, '\\n').replace(/\t/g, '\\t') + '"';
const comment = text => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/\s*\n\s*/g, ' ');
const keywords = new Set(['as', 'base', 'default', 'event', 'for', 'in', 'is', 'new', 'object', 'out', 'params', 'ref', 'string', 'this', 'value']);
const identifier = name => (keywords.has(name) ? '@' + name : name);

function expression(message) {
  const pieces = message.parts.map(part =>
    part.text !== undefined
      ? literal(part.text)
      : part.particle
        ? `Particle.For(${identifier(part.name)}, ${literal(part.particle[0])}, ${literal(part.particle[1])})`
        : identifier(part.name)
  );
  // A text of numbers alone must still add up to a text.
  const first = message.parts[0];
  if (first && first.text === undefined && first.type === 'int') pieces.unshift('""');
  return pieces.join(' + ');
}

const inLanguage = (forms, language) =>
  forms[language].all
    ? expression(forms[language].all)
    : `count == 1 ? ${expression(forms.en.one)} : ${expression(forms.en.other)}`;

function write(group, name, depth, lines) {
  const pad = '  '.repeat(depth);
  const line = text => lines.push(text === '' ? '' : pad + text);
  const both = forms => `${(forms.ko.all).source} · ${(forms.en.all ?? forms.en.other).source}`;
  if (group.byId) {
    line(`/// <summary>The text of <paramref name="id"/>, or null when there is none.</summary>`);
    line(`public static string ${memberName(name)}(string id) =>`);
    line('  id switch');
    line('  {');
    for (const { key, forms } of group.texts)
      line(`    ${literal(key)} => Locale.Korean ? ${inLanguage(forms, 'ko')} : ${inLanguage(forms, 'en')},`);
    line('    _ => null,');
    line('  };');
    return;
  }
  line('[ElementUI.Pure]');
  line(`internal static class ${memberName(name)}`);
  line('{');
  let first = true;
  for (const { key, forms, values } of group.texts) {
    if (!first) lines.push('');
    first = false;
    const list = values.map(({ name: value, type }) => `${type} ${identifier(value)}`).join(', ');
    lines.push(`${pad}  /// <summary>${comment(both(forms))}</summary>`);
    lines.push(`${pad}  public static string ${memberName(key)}${values.length > 0 ? `(${list})` : ''} =>`);
    lines.push(`${pad}    Locale.Korean ? ${inLanguage(forms, 'ko')} : ${inLanguage(forms, 'en')};`);
  }
  for (const child of group.children) {
    if (!first) lines.push('');
    first = false;
    write(child, child.name, depth + 1, lines);
  }
  line('}');
}

/** The C# source of Strings. */
export function generate(areas) {
  const lines = [
    '// <auto-generated>From Element/Locales by scripts/tasks/generate/strings.mjs. Change the texts there.</auto-generated>',
    'namespace Element.Presentation.Localization',
    '{',
    '  /// <summary>Everything Element says, in the language it shows now (<see cref="Locale"/>).</summary>',
    '  internal static class Strings',
    '  {',
  ];
  areas.forEach((area, index) => {
    if (index > 0) lines.push('');
    write(area, area.name, 2, lines);
  });
  lines.push('  }', '}', '');
  return lines.join('\n');
}

if (import.meta.filename === fs.realpathSync(process.argv[1] ?? '')) {
  const [folder, output] = process.argv.slice(2);
  try {
    const source = generate(readLocales(folder));
    // The same texts leave the file alone, so an unchanged build stays unchanged.
    if (!fs.existsSync(output) || fs.readFileSync(output, 'utf8') !== source) {
      fs.mkdirSync(path.dirname(output), { recursive: true });
      fs.writeFileSync(output, source);
    }
  } catch (problem) {
    if (!(problem instanceof LocaleProblems)) throw problem;
    console.error(problem.problems.join('\n'));
    process.exitCode = 1;
  }
}
