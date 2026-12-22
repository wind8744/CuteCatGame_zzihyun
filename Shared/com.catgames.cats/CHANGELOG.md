# Changelog

## [0.11.0] - 2026-12-22
- 고양이 목소리: 종류 `CatVoiceId`, 모음 `CatVoice` (에셋 `Runtime/Voices/SO_CatVoice_*`: 주인공, 모찌, 나비, 까미), 소리 파일 68개 (`Runtime/Voices/<Cat>/`, CatMakja 에서 바이트와 GUID 그대로 옮김)
- 새 종류 둘: `Trill` (브릅, 둘씩)과 `Yawn` (하품, 하나씩). 소리 12개를 같은 성대 모델로 만들었다. 번호는 끝에 더했다
- `CatVoiceBuilder` (메뉴 CatGames/Cats/Rebuild Voices): 들여오기와 모음 만들기. 에디터 어셈블리가 `CatGames.Core.Editor` 를 참조한다
- `com.catgames.core` 의존을 0.9.0 으로 (`SoundCue`, 에디터의 `SoundImport`)

## [0.10.0] - 2026-12-18
- `CatAnimator.StopOnce()`: 한 번만 그리던 것(`PlayOnce`)을 끝나기 전에 끊고 마지막에 정한 바탕 상태를 처음부터 그린다. 끊었으면 true, 한 번만 그리는 중이 아니거나 켜지기 전이면 아무것도 바꾸지 않고 false (매 프레임 불러도 되풀이하는 트윈이 끊기지 않는다, 할당 없음). 짧은 트윈(`Nudge`), 볼 쪽, 뒷모습의 걸음, 몸싸움 자세는 그대로다. 걷기 시작한 고양이가 기쁨 그림인 채로 미끄러지지 않게 게임이 부른다
- 더하기만 했다: `SetState` (한 번만 그리는 중이면 끝난 뒤에 바뀐다), `PlayOnce`, 뒷모습·몸싸움 자세의 동작은 그대로다

## [0.9.0] - 2026-12-18
- 몸싸움 자세 그림 30장 (`SPR_Cat…_RunSide_A|B`, `_ShoveSide`, `_ShoveBack`, `_Tearful`: 주인공 털 셋과 모찌·나비·까미의 옆 달리기 둘, 옆·위 밀치기, 눈물 고인 시무룩. 뒷모습과 같은 붓으로 코드가 그렸다)과 `CatActionSet`·`CatActionPose` (그림 다섯, 정수리 자리, 보는 쪽. 에셋 `Runtime/PoseSets/SO_CatActionSet_*`)
- `CatAnimator.SetActions`·`SetActionPose`·`IsShowingAction`·`ActionPose`: 꽂은 게임만 상태와 상관없이 그 그림을 그린다 (뒷모습보다 먼저, 옆모습은 볼 쪽으로 뒤집고 위로 밀치기는 뒤집지 않는다, 할당 없음). 꽂지 않으면 동작이 그대로다
- `CatPoseSetBuilder` 가 몸싸움 자세의 규격 검사(발이 줄에서 2 px 까지 떠 있어도 된다)·들여오기·모음 만들기를 함께 한다. 아틀라스에는 `ActionSpritePaths` 로 따로 넣는다 (`AllSpritePaths`, `CatPoseSet`, 기존 그림은 그대로)

## [0.8.0] - 2026-12-15
- 위로 달리는 뒷모습 12장 (`SPR_Cat…_RunBack_L|R`, 주인공 털 셋과 모찌·나비·까미의 왼발·오른발)과 `CatRunBackSet` (그림 둘과 정수리 자리, 에셋 `Runtime/PoseSets/SO_CatRunBackSet_*`)
- `CatAnimator.SetRunBack`·`SetRunBackStep`·`IsShowingRunBack`: 꽂은 게임만 걷는 자세의 상태에서 걸음마다 뒷모습을 그린다 (뒤집지 않는다, 할당 없음). 꽂지 않으면 동작이 그대로다
- `CatPoseSetBuilder` 가 뒷모습의 규격 검사·들여오기·모음 만들기를 함께 한다. 아틀라스에는 `RunBackSpritePaths` 로 따로 넣는다 (`AllSpritePaths` 와 `CatPoseSet` 은 그대로라 안 쓰는 게임의 빌드에 실리지 않는다)

## [0.7.0] - 2026-12-15
- 고양이 자세 그림 30장 (`Runtime/Art/<Cat>/`, 주인공 털 셋과 모찌·나비·까미의 다섯 자세)과 자세 모음 6개 (`Runtime/PoseSets/SO_CatPoseSet_*`), 첫 게임에서 GUID 그대로 옮김
- `CatPoseSetBuilder` (메뉴 CatGames/Cats/Rebuild Pose Sets): 그림의 규격 검사와 들여오기(256², 100 PPU, 발바닥 피벗, 압축 없음), 머리의 자리와 그림이 보는 쪽의 표, 자세 모음 만들기. 아틀라스는 게임이 `AllSpritePaths` 로 묶는다

## [0.6.0] - 2026-12-14
- `CatAnimator.Nudge(lift, degrees, seconds)`·`IsNudging`: 지금 상태와 자세 그림 위에 짧은 트윈(통 튐, 갸웃)을 더한다. 걷는 중에도 걷기가 끊기지 않고 할당이 없다

## [0.5.0] - 2026-12-14
- 자세 그림마다 원래 보는 옆쪽: `CatFacing`, `CatPoseSet.GetFacing` (정하지 않으면 오른쪽). `CatAnimator.SetFacingLeft`·`IsFacingLeft` 가 고양이가 볼 쪽을 받아 자세 그림의 쪽과 견주어 뒤집는다 (자세·털이 바뀌어도 보는 쪽은 그대로)

## [0.4.0] - 2026-12-14
- `CatPoseSet.Face`: 선 자세 그림에서 머리를 감싸는 사각형(그림에 대한 비율). 동그란 얼굴 그림(지도의 얼굴 등)을 자를 때 쓴다. 정하지 않았으면 그림 전체

## [0.3.0] - 2026-12-12
- 표준 애니메이터 추가 (`CatGames.Cats`): `CatAnimator` 가 표준 상태 열 10개(`CatAnimState`)를 자세 그림 다섯(`CatPose`, `CatPoseSet`)과 코드 트윈(`CatMotion`·`CatStateMotion`·`CatTween`)으로 그린다. 트윈은 자식 그림에만 걸리고 매 프레임 할당이 없다. 표준 표 `Runtime/Animation/SO_CatMotion_Standard` 와 그것을 만드는 `CatMotionBuilder` (메뉴 CatGames/Cats)

## [0.2.0] - 2026-11-26
- `CatDefinition` 추가 (`CatGames.Cats`): 코드 이름, 표기, 털 색·무늬 색, 성격 태그
- 로스터의 고양이 에셋 `Runtime/Roster/SO_Cat_Mochi`, `SO_Cat_Nabi`, `SO_Cat_Kkami` 와 그것을 만드는 `CatRosterBuilder` (메뉴 CatGames/Cats)
- static 정리 분석기 활성화 (`CatGames.Cats.globalconfig`)
- 최소 Unity 버전을 6000.6 으로 올림

## [0.1.1] - 2026-11-24
- 테스트 asmdef를 현재 형식으로 교체 (폐기된 optionalUnityReferences 제거)

## [0.1.0] - 2026-11-24
- 패키지 골격 생성
