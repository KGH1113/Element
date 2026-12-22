// The rules a locale file must follow, and what a text becomes in C#.
//   node --test scripts/tasks/generate/strings.test.mjs
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { after, test } from 'node:test';
import { generate, LocaleProblems, readLocales } from './strings.mjs';

const made = [];
after(() => made.forEach(folder => fs.rmSync(folder, { recursive: true })));

/** A locale folder with one area, written as given in each language. */
function locales(ko, en) {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'locales-'));
  made.push(folder);
  for (const [language, texts] of Object.entries({ ko, en })) {
    fs.mkdirSync(path.join(folder, language));
    fs.writeFileSync(path.join(folder, language, 'area.json'), typeof texts === 'string' ? texts : JSON.stringify(texts));
  }
  return folder;
}

const code = (ko, en) => generate(readLocales(locales(ko, en)));

function refused(ko, en, message) {
  assert.throws(
    () => readLocales(locales(ko, en)),
    problem => problem instanceof LocaleProblems && problem.problems.some(line => line.includes(message)),
    message
  );
}

test('a text is a member that answers in the language shown', () => {
  const made = code({ title: '프로필' }, { title: 'Profiles' });
  assert.match(made, /internal static class Area/);
  assert.match(made, /public static string Title =>\s+Locale\.Korean \? "프로필" : "Profiles";/);
});

test('places become arguments by name, whatever their order in a sentence', () => {
  const made = code({ moved: '{{to}}에서 {{from}}' }, { moved: 'From {{from}} to {{to}}' });
  assert.match(made, /Moved\(string from, string to\)/);
});

test('a count picks the English singular or plural', () => {
  const made = code({ files: '파일 {{count}}개' }, { files_one: '{{count}} file', files_other: '{{count}} files' });
  assert.match(made, /Files\(int count\)/);
  assert.match(made, /"파일 " \+ count \+ "개" : count == 1 \? "" \+ count \+ " file" : "" \+ count \+ " files"/);
});

test('a singular may leave the number out', () => {
  assert.match(code({ a: '{{count}}개' }, { a_one: 'one file', a_other: '{{count}} files' }), /count == 1 \? "one file"/);
});

test('a particle fits the value before it', () => {
  const made = code({ gone: '{{name}}{{name|을/를}} 삭제했어요' }, { gone: 'Deleted {{name}}' });
  assert.match(made, /name \+ Particle\.For\(name, "을", "를"\) \+ " 삭제했어요"/);
});

test('texts found by an id answer null for an unknown one', () => {
  const made = code({ nameById: { 'tile-bpm': '타일 BPM' } }, { nameById: { 'tile-bpm': 'Tile BPM' } });
  assert.match(made, /NameById\(string id\)/);
  assert.match(made, /"tile-bpm" => Locale\.Korean \? "타일 BPM" : "Tile BPM",/);
  assert.match(made, /_ => null,/);
});

test('quotes, line breaks and C# words are written safely', () => {
  const made = code({ a: '“{{value}}”\n"끝"' }, { a: '“{{value}}”\n"end"' });
  assert.match(made, /A\(string @value\)/);
  assert.match(made, /\\n\\"end\\"/);
});

test('both languages have the same texts with the same places', () => {
  refused({ a: '가', b: '나' }, { a: 'A' }, '"b" is missing in en');
  refused({ a: '{{name}}' }, { a: '{{nam}}' }, '"a" has no {{name}} in en');
  refused({ a: '가' }, { a: { b: 'B' } }, 'a text in one language and a group in the other');
  refused({ a: '{{count}}개' }, { a_one: '{{count}} file' }, 'needs both a_one and a_other');
  refused({ a_one: '가', a_other: '나' }, { a: 'A' }, 'Korean has no plural');
  refused({ a: '{{count}}개' }, { a_one: '{{count}} picked', a_other: '{{count}} picked' }, 'reads the same for one and for many');
});

test('a text follows the way Element speaks', () => {
  refused({ a: '저장합니다' }, { a: 'Saves' }, '해요체');
  refused({ a: '가' }, { a: '가 in English' }, 'Korean in an English text');
  refused({ a: '가' }, { a: 'judgement' }, 'write judgment');
  refused({ a: '사용 중: ' }, { a: 'In use:' }, 'a space at an end');
  refused({ a: '읽는 중...' }, { a: 'Reading…' }, 'write …');
});

test('a mistake in a file is named with its place', () => {
  refused('{\n  "a": "가",\n  "a": "나"\n}', { a: 'A' }, 'ko/area.json(3,3): error LOCALE: "a" is here twice');
  refused('{\n  "a": "가"\n  "b": "나"\n}', { a: 'A', b: 'B' }, 'expected "," or "}"');
  refused({ 'Not a key': '가' }, { 'Not a key': 'A' }, 'is not a camelCase key');
});
