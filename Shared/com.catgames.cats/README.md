# com.catgames.cats

고양이 캐릭터 정의 (`CatDefinition`), 로스터의 에셋, 표준 애니메이터 (`CatAnimator`). 표정·음성은 예정

사용 규칙은 루트 CLAUDE.md를 따릅니다.

## 쓰는 법

- 게임 고유의 값(능력치, 선물 취향, 대사)은 게임의 ScriptableObject 가 `CatDefinition` (`CatGames.Cats`) 을 참조해 갖습니다. `CatDefinition` 에 게임의 값을 넣지 않습니다.
- 로스터의 고양이 에셋은 `Runtime/Roster/SO_Cat_<Name>.asset` 에 있습니다. 게임은 불러와 쓰기만 하고 고치지 않습니다.
- 고양이를 더하거나 고치는 순서: `Docs/cat-roster.md` → `Editor/CatRosterBuilder.cs` 의 표 → 메뉴 `CatGames/Cats/Rebuild Roster Definitions (overwrites)` 실행.
- 애니메이터: 고양이 뿌리에 `CatAnimator`, 자식 오브젝트에 `SpriteRenderer` 를 둡니다 (트윈은 자식만 움직여 뿌리의 자리가 그대로입니다. 튀어도 앞뒤가 바뀌지 않게 하려면 게임이 뿌리에 Sorting Group 을 둡니다). 고양이마다(털마다) `CatPoseSet` 에 자세 그림 다섯을 넣고, 표는 모든 고양이가 `Runtime/Animation/SO_CatMotion_Standard.asset` 을 씁니다. 상태는 게임이 정합니다: 되풀이는 `SetState`, 잠깐은 `PlayOnce`, 털 바꾸기는 `SetPoses`.
- 트윈 값을 고치는 순서: `Editor/CatMotionBuilder.cs` 의 표 → 메뉴 `CatGames/Cats/Rebuild Standard Motion (overwrites)` 실행.
