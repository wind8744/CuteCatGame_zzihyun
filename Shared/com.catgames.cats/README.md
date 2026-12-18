# com.catgames.cats

고양이 캐릭터 정의 (`CatDefinition`), 로스터의 에셋, 표준 애니메이터 (`CatAnimator`). 표정·음성은 예정

사용 규칙은 루트 CLAUDE.md를 따릅니다.

## 쓰는 법

- 게임 고유의 값(능력치, 선물 취향, 대사)은 게임의 ScriptableObject 가 `CatDefinition` (`CatGames.Cats`) 을 참조해 갖습니다. `CatDefinition` 에 게임의 값을 넣지 않습니다.
- 로스터의 고양이 에셋은 `Runtime/Roster/SO_Cat_<Name>.asset` 에 있습니다. 게임은 불러와 쓰기만 하고 고치지 않습니다.
- 고양이를 더하거나 고치는 순서: `Docs/cat-roster.md` → `Editor/CatRosterBuilder.cs` 의 표 → 메뉴 `CatGames/Cats/Rebuild Roster Definitions (overwrites)` 실행.
- 애니메이터: 고양이 뿌리에 `CatAnimator`, 자식 오브젝트에 `SpriteRenderer` 를 둡니다 (트윈은 자식만 움직여 뿌리의 자리가 그대로입니다. 튀어도 앞뒤가 바뀌지 않게 하려면 게임이 뿌리에 Sorting Group 을 둡니다). 고양이마다(털마다) `CatPoseSet` 에 자세 그림 다섯을 넣고, 표는 모든 고양이가 `Runtime/Animation/SO_CatMotion_Standard.asset` 을 씁니다. 상태는 게임이 정합니다: 되풀이는 `SetState`, 잠깐은 `PlayOnce`, 그 잠깐을 끝나기 전에 끊는 것은 `StopOnce` (걷기 시작할 때, 끌 때. 끄지 않고 숨기면 다시 켜질 때 남은 것을 이어 그립니다), 털 바꾸기는 `SetPoses`.
- 트윈 값을 고치는 순서: `Editor/CatMotionBuilder.cs` 의 표 → 메뉴 `CatGames/Cats/Rebuild Standard Motion (overwrites)` 실행.

## 자세 그림과 자세 모음

- 그림은 `Runtime/Art/<Cat>/SPR_Cat<Cat>[_<털>]_<자세>.png` (256², 100 PPU, 발바닥 피벗) 이고 `Art/Pipeline/make_sprites.py` 가 씁니다. 자세 모음은 `Runtime/PoseSets/SO_CatPoseSet_Hero<털>`·`SO_CatPoseSet_<Cat>` 입니다.
- 고치는 순서: 그림을 다시 쓰거나 `Editor/CatPoseSetBuilder.cs` 의 표(머리의 자리, 그림이 보는 쪽)를 고친 뒤 메뉴 `CatGames/Cats/Rebuild Pose Sets (overwrites)` 실행.
- 아틀라스(압축)는 게임이 정합니다. 게임의 빌더가 `CatPoseSetBuilder.AllSpritePaths()` 를 그 순서로 자기 아틀라스에 넣습니다.

## 위로 달리는 뒷모습 (선택)

- 그림은 `Runtime/Art/<Cat>/SPR_Cat<Cat>[_<털>]_RunBack_L|R.png` (왼발, 오른발)이고 원본은 `Art/Pipeline/makja/backview/` 입니다. 모음은 `Runtime/PoseSets/SO_CatRunBackSet_*` 이고 정수리의 자리(깃발, 모자)를 함께 갖습니다.
- 쓰는 게임만 `CatAnimator.SetRunBack` 으로 꽂고, 걸음마다 `SetRunBackStep(Left|Right)`, 끝나면 `None` 을 부릅니다. 걷는 자세(Walk, Run)일 때만 보이고 좌우로 뒤집지 않습니다 (나비의 무늬).
- 아틀라스에는 `CatPoseSetBuilder.RunBackSpritePaths()` 를 `AllSpritePaths()` 뒤에 이어 넣습니다. 자세 모음이 뒷모습을 가리키지 않으므로 쓰지 않는 게임의 빌드에는 실리지 않습니다.
