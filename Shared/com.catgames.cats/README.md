# com.catgames.cats

고양이 캐릭터 정의 (`CatDefinition`) 와 로스터의 에셋. 표정·음성·스킨·애니메이션 규격은 예정

사용 규칙은 루트 CLAUDE.md를 따릅니다.

## 쓰는 법

- 게임 고유의 값(능력치, 선물 취향, 대사)은 게임의 ScriptableObject 가 `CatDefinition` (`CatGames.Cats`) 을 참조해 갖습니다. `CatDefinition` 에 게임의 값을 넣지 않습니다.
- 로스터의 고양이 에셋은 `Runtime/Roster/SO_Cat_<Name>.asset` 에 있습니다. 게임은 불러와 쓰기만 하고 고치지 않습니다.
- 고양이를 더하거나 고치는 순서: `Docs/cat-roster.md` → `Editor/CatRosterBuilder.cs` 의 표 → 메뉴 `CatGames/Cats/Rebuild Roster Definitions (overwrites)` 실행.
