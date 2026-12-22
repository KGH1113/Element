# 화면 문구와 언어

Element는 얼불춤의 언어 설정을 따릅니다. 한국어면 한국어로, 다른 언어면 모두 영어로 보여 줍니다. 게임 중에 언어를 바꾸면 화면도 따라 바뀝니다.

화면에 보이는 말은 코드에 쓰지 않습니다. `Element/Locales`에 언어마다 한 벌씩 있고, 빌드가 이것을 `Strings`의 멤버로 만듭니다. 빠진 번역, 틀린 키, 빼먹은 값은 빌드 오류가 됩니다. 어떤 말을 쓸지는 [ui-text.md](ui-text.md)에 있습니다.

## 문구 더하기

1. 화면이 속한 파일을 두 언어 모두 고칩니다: `Element/Locales/ko/profiles.json`, `Element/Locales/en/profiles.json`.

   ```json
   {
     "title": "프로필",
     "count": "프로필 {{count}}개",
     "deleted": "‘{{name}}’ 프로필을 삭제했어요."
   }
   ```

   ```json
   {
     "title": "Profiles",
     "count_one": "{{count}} profile",
     "count_other": "{{count}} profiles",
     "deleted": "Deleted “{{name}}”."
   }
   ```

2. 코드에서 이름으로 부릅니다. 파일 하나가 `Strings`의 클래스 하나이고, 묶음은 그 안의 클래스입니다.

   ```csharp
   using T = Element.Presentation.Localization.Strings.Profiles;

   Text(T.Title)
   Text(() => T.Count(VM.Count))
   Message = T.Deleted(name: profile.Name);
   ```

여러 화면이 같이 쓰는 말(취소, 완료, 불투명도…)은 `common.json`에 있습니다: `Strings.Common.Cancel`.

## 형식

| 쓰는 법 | 뜻 |
| --- | --- |
| `{{name}}` | 글자가 들어갈 자리. C#에서는 `string name` |
| `{{count}}`, `{{limit, number}}` | 정수가 들어갈 자리. C#에서는 `int` |
| `key_one`, `key_other` | 영어의 단수와 복수. `{{count}}`가 정하고, 한국어는 `key` 하나만 씀 |
| `{{name}}{{name\|을/를}}` | 앞말에 맞는 조사. 받침 있을 때/없을 때 순서로 씀 |
| `"nameById": { "tile-bpm": … }` | 정해진 id로 찾는 말. `T.NameById(id)`가 되고, 없는 id는 `null` |

- 값이 둘 이상이면 이름을 붙여 넘깁니다: `T.Switched(from: a, to: b)`. 인자 순서는 이름순이라 문장을 고쳐도 바뀌지 않습니다.
- 문장은 통째로 한 문구입니다. 조각을 이어 붙이지 않습니다. 언어마다 어순이 다르기 때문입니다.
- 문구가 보이는 언어는 부르는 순간에 정해집니다. 정적 필드나 설정에 담아 두지 마세요.

## 저장하지 않기

설정에는 언어가 드러나는 말을 저장하지 않습니다. Element가 붙인 이름은 비워 두거나 id로 저장하고, 보여 줄 때 지금 언어로 씁니다. 저장되는 이름은 사용자가 만든 것뿐입니다.

## 다른 모드의 말

ElementKit을 쓰는 모드는 이름을 한국어·영어로 함께 넘기고(`[Element("key", "한국어", "English")]`) 화면에서는 `e.L("한국어", "English")`를 씁니다. Element의 `Locales`와는 관계없습니다.

## 어디에서 검사하나

- `scripts/tasks/generate/strings.mjs`: 두 언어의 키와 자리표시, 복수형, 조사, 말투(`합니다` 금지), 영어 문구에 섞인 한글. 모드 빌드와 `ui-check`가 함께 씁니다.
- `scripts/tasks/validate/strings.mjs`: 코드에 남은 문구와 쓰이지 않는 키. `mod-check`가 실행합니다.
