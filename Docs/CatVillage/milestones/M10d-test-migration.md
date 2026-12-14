# M10d 테스트 이주 분류표 (S4a)

M10d 설계 2.12 의 "테스트 이주" 를 파일 단위로 펼친 표다. S4b 는 이 표만 보고 치환하고 (2·4절은 `implementer-light`, 3절 규칙 G 는 Opus), S5 는 "지울 시험" 칸을 지운다.
진행 기록은 `M10d-joystick.md` 의 S4a·S4b 절에 있다.

## 1. 새 도우미 (`Tests/Runtime/SceneTestBase.Controls.cs`)

| 도우미 | 뜻 | 탭 길의 무엇을 대신하나 |
|---|---|---|
| `Act()` | 동작 버튼 한 번 (`Player.Act()`, 동기, [정지] 에서도) | 앞 칸이 이미 맞춰진 시험의 누름 |
| `StandFacing(칸, 방향)` | 그 칸 가운데에 세우고 그 방향(네 방향)을 보게 한다. 동기 | `StandAt` + "그쪽을 보고" |
| `UseCell(칸)` | 그 칸의 일이 보이는 자리에 서서 동작 한 번. 이미 그 칸 위나 둘레 여덟 칸에서 보이면 움직이지 않고, 아니면 걸어 닿는 가장 가까운 가로·세로 옆 칸(막혔으면 대각선 칸)에 순간 이동해 그 칸을 본다. 보이는 자리가 없으면 하지 않고 false. 꺼짐·전환 중이면 아무것도 바꾸지 않고 false. 낚시 중이면 당기기 | `TapCell(칸)` 의 "결과를 보는" 쓰임 |
| `UseOwnCell()` | 자리는 그대로, 고양이 자신·발밑 칸의 일(먹기, 발밑 수확·채집·주민·애완동물)이 보이는 방향을 찾아 동작 한 번 | `TapSelf()` |
| `WalkToCell(칸, waitsForTransition = true)` | 가상 게임패드 스틱으로 실제로 걷는다 (시험 쪽 BFS 길, 칸마다 다음 칸 가운데를 겨눔). 포털이면 들어서서 전환이 끝날 때까지(false 면 시작한 프레임까지) | `RequestMoveTo(…)`, 걷기가 주제인 `TapCell` |
| `HoldStick(v)` / `ReleaseStick()` | 가상 게임패드 왼쪽 스틱 (누른 동작 버튼은 그대로) | — |
| `HoldAct()` / `ReleaseAct()` | 가상 게임패드 아래 버튼 = Act 액션 (스틱은 그대로) | 밭 끌기 (`FarmDragQueue`) |
| `HoldKeys(…)` | 가상 키보드 | — |
| `TouchStick(방향)` / `TouchStickAt(점, 방향)` / `ReleaseTouchStick()` | 가상 손가락(1번)으로 화면 조이스틱 | `TouchAt(월드 칸)` 의 걷기 |
| `TouchActionButton()` | 가상 손가락(2번)으로 화면 동작 버튼을 두 프레임 눌렀다 뗀다 | `TouchAt(월드 칸)`, `ClickAt(월드 칸)` 의 일 |
| `Pad`, `Keys`, `ControlTouch` | 처음 쓸 때 더하는 가상 기기 (이름 `Test…`, 끝에 뗀다, 포커스 설정도 되돌린다) | 파일마다의 `[SetUp]` 기기 코드 |

시험용 공개 API 하나를 더했다: `PlayerController.PickOffer()` (지금 자리·방향의 제안을 다시 골라 돌려준다, 하지는 않는다). `UseCell` 이 "그 칸의 일이 보이는가" 를 누르기 전에 보는 데 쓴다.

## 2. 치환 규칙 (S4b 는 이 순서로 판단 없이 따른다)

| 지금 | 바꾼 것 | 뜻이 같은가 |
|---|---|---|
| `TapCell(칸)` 의 결과(밭·낚시·채집·대상·가구·애완동물)를 보는 곳 | `UseCell(칸)` | 같은 결과를 단언한다. 걷는 시간만 없다 (순간 이동) |
| `TapSelf()` | `UseOwnCell()` | 같다. 다만 둘레 여덟 칸에 주민·시설·애완동물이 있으면 그쪽이 먹기보다 먼저다 (S2 규칙) → 규칙 G |
| `TapCell(문·포털 칸)` | `yield return WalkToCell(칸)` (전환 중을 볼 때는 `WalkToCell(칸, false)`) | 같다 (실제로 걸어 넘어간다) |
| `TapCell(걸을 칸)` 으로 걷기만 하는 곳 | `yield return WalkToCell(칸)`. 걷는 과정이 상관없으면 `StandAt(칸)` | 같다 |
| `Assert.IsTrue(TapCell(할 일 없는 칸), "…이동으로 받아들여져야…")` | `Assert.IsFalse(UseCell(칸), "…할 일이 없다")` 와 뒤의 "아무것도 바뀌지 않음" 단언은 그대로 | 약해지지 않는다: 단언하던 "일이 일어나지 않음" 은 그대로, 사라진 것은 탭 길의 "이동" 뿐 |
| 잠금이 풀렸는지 `TapCell(…)` 이 true | `yield return WalkToCell(옆 칸)` (걸어 닿아야 끝난다) | 더 세다 (실제로 걷는다) |
| 잠긴 동안 `RequestMoveTo` 가 false | `Assert.IsFalse(UseCell(할 일 있는 칸))` + `HoldStick` 0.2 초 동안 몸이 그대로 (`SteerLockTests` 와 같은 방법) | 같다 |
| `RequestMoveTo(침대·상자·좌판)` | `UseCell(그 칸)` | 같다 |
| `RequestMoveTo(포털)` | `yield return WalkToCell(포털 칸)` | 같다 |
| `TouchAt`/`ClickAt` (월드 칸) | 시스템마다 하나만 `StandFacing` + `yield return TouchActionButton()` 로, 나머지는 A 와 겹쳐 S5 에서 지운다 | 하나는 끝에서 끝까지 같다 |
| 걷기가 주제인 시험 (아래 표의 "지움") | 그대로 둔다 (`TapCell` 유지). 메서드 위에 `// S5 에서 지움: … (M10d 분류표 B).` 한 줄 | S5 가 지운다. 대신하는 시험은 표에 있다 |

- 시험 이름의 `Tap…` 은 S4a 에서는 그대로 두었다 (기록과 git blame). 이름을 바꾸려면 S5 에서 지우는 것과 함께 한 번에.
- `UseCell` 이 false 를 돌려주는데 그 칸에 일이 있어야 한다면 규칙 G 다 (아래). 고치지 말고 표에 적힌 처리를 따른다.

## 3. 규칙 G: 새 조작의 규칙 때문에 결과가 달라지는 곳 (판단 필요, Opus 권장)

S2 의 고르기 규칙이 탭과 다른 곳이다. 시험을 맞추기 전에 이것이 바라는 동작인지 본다.

1. **먹기는 이웃 뒤**: 둘레 여덟 칸에 주민·시설·애완동물이 있으면 먹기보다 그쪽이다. `KitchenEatTests` 8 (집에서 화덕 옆) → 시작 칸을 둘레가 빈 칸으로 옮긴다 (`LoadKitchen` 의 칸 하나). `PetTapTests.Tap_OwnCellOnAPetWithADish_EatsFirst` → 발밑 애완동물 > 먹기가 새 규칙이라 시험의 기대가 반대다. S5 에서 지우고 `ActionPickerTests` 가 순서를 본다.
2. **가구 놓기·거두기는 앞 칸만**: 대각선·발밑 거두기 없음. `DecorPlaceTests.TapPiece_DiagonallyInReach_PicksUp` 는 지움. `TapRugUnderCat_WithToolSelected_PicksItUp`·`TapFarPocketCell_…`·`TapSameCell_WithRugSelected_…` 은 왜 `UseCell` 이 못 찾는지 한 번 본다 (서는 칸이 문 앞 금지 칸·포털일 수 있다).
3. **애완동물 > 가구 놓기**: 애완동물이 선 칸에는 동작 버튼으로 가구를 놓을 수 없다 (그 칸의 일은 애완동물). `PetHomeTests` 3 (`Home_Placing…OnAPetCell…`, `PickingTheFurnitureUpAgain`), `PetFollowTests.Follow_BlockingFurnitureOnTheRestCell_…` 은 "애완동물 칸에 놓인 가구" 가 주제라 입력이 아니라 주인 API(`Decor.UseAt` 등)로 놓도록 바꾼다.
4. **순간 이동 뒤 비키기**: `UseCell` 의 순간 이동은 "이미 선 것" 이라 곧바로 칸을 차지한다 (S1). 옆의 애완동물이 비켜 자리가 바뀐다. `PetChooseTests` 4 (`그 종이 선 칸`, `다른 친구의 칸의 탭이 거절됐다`) → 대상 옆에 `StandFacing` 으로 먼저 세우고 한 프레임 넘긴 뒤 `Act()`, 또는 단언을 "비킨 뒤의 칸" 으로.
5. **앞이 막힌 책장 (설계 문제 후보)**: 집 북쪽 줄에서 책장 앞 칸을 가구로 막으면 대각선 두 칸에서는 더 가까운 작업대·게시판이 이긴다. 그래서 동작 버튼으로 책장을 쓸 길이 없다 (`AlmanacBookshelfTests.Bookshelf_TapWithFrontBlocked_OpensFromDiagonal`, `Bookshelf_FrontCell_StillTakesFurniture`). 탭 길에서는 열렸다. **S4b 가 시험을 고치기 전에 오케스트레이터가 정한다**: (a) 시설 앞 칸은 가구를 놓지 못하게 (`DecorPlaceTests` 의 "keep clear" 칸에 시설 앞을 더함), (b) 이웃 물러서기에서 바라보는 쪽 대각선을 앞세움, (c) 받아들이고 시험을 지움.

## 4. 분류표

분류: **A** 결과를 보는 시험 (걷기는 수단) · **B** 탭 걷기 자체가 주제 · **C** 가상 손가락·마우스로 월드 칸을 누름 · **D** 포털·지역 이동 · **E** 배치·누르는 영역.
"S4a 실측" 은 `TapCell`·`TapSelf` 를 `UseCell`·`UseOwnCell` 로 한 곳에서 바꿔 끼운 전체 PlayMode 실행(1672 중 97 실패 → 대각선 서기를 더한 뒤 해당 파일 다시 실행) 의 결과다. 실패하지 않은 파일은 S4a 에서 이름을 바꿔 끼웠다.
뜻: "같음" = 바꾼 시험이 같은 결과를 단언한다. "약함" 인 곳은 없다. 지운 단언이 있으면 그 칸에 적었다.

### 4.1 A — S4a 에서 끝남 (32 파일, 131 곳, 전부 통과)

| 파일 | 곳 | 바꾼 방법 | 뜻 |
|---|---|---|---|
| AlmanacNoticeTests 5, AlmanacRewardTests 2, CookingCaptureTests 1, CookingSaveLoadTests 4, DecorSaveLoadTests 1, DecorShopTests 2, EconomyCaptureTests 1, FarmCaptureTests 1, FarmGrowthTests 6, FarmSaveLoadTests 6, FestivalWorldTests 2, FishingSaveLoadTests 3, FishingTouchTests 1, ForageSaveLoadTests 2, HotbarTests 2, KitchenTests 3, MapFlowTests 1, PetSaveLoadTests 3, QuestBoardTests 2, RainTests 6, ResidentCaptureTests 1, ResidentGiftTests 2, SeasonCaptureTests 1, SeasonChangeTests 1, SeedShippingTests 2, ShippingTests 2, ShopTests 2, WildCaptureTests 1, WildLayoutTests 1, WorkBoardTests 1 | 71 | `TapCell(` → `UseCell(`, `TapSelf()` → `UseOwnCell()` (기계적, 다른 줄은 그대로) | 같음. 이 파일들의 `RequestMoveTo` 는 4.3 |
| **FishingTests** (본보기, 큰 파일) | 35 | 같은 치환. `TapWater_NoRodSelected_DoesNotCast` → `UseWater_NoRodOrHoeSelected_DoesNotCast`, `Tap_WhileFishing_DoesNotMoveCat` → `Act_WhileFishing_ReelsWithoutMovingCat` 로 다시 씀. 넷 + `RequestMoveTo_WhileWaiting_CancelsAndWalks` 는 "S5 에서 지움" 표시로 탭 길에 둠 | 같음. 다시 쓴 둘에서 지운 단언은 "물 칸의 탭은 이동과 같다", "거둔 뒤의 탭은 걷는다" (동작 버튼에 이동이 없다) |
| **MealTests** (본보기) | 25 | 같은 치환. `TapOtherCell_…`, `TapSelf_WhileWalking_…` 은 "S5 에서 지움" | 같음 |

### 4.2 A — S4b 일감: 남은 `TapCell`·`TapSelf` (22 파일)

먼저 파일 전체에 2절 첫 줄의 기계적 치환을 하고, 아래 "실패" 칸의 시험만 처리한다 (S4a 실측에서 그 밖의 시험은 치환만으로 통과했다).
처리: **W** = "S5 에서 지움" 표시하고 `TapCell` 그대로 · **P** = `WalkToCell(문)` · **F** = `WalkToCell(칸)`/`StandAt` · **N** = `Assert.IsFalse(UseCell(…))` · **L** = 잠금 풀림을 `WalkToCell(옆 칸)` 으로 · **G** = 3절.

| 파일 | 탭/시험 | 실패한 시험과 처리 | 대신하는 새 조작 시험 (W 의 경우) |
|---|---|---|---|
| AlmanacBookshelfTests | 7/10 | `Bookshelf_Close_ReleasesInput` L · `Bookshelf_TapWithFrontBlocked_OpensFromDiagonal`, `Bookshelf_FrontCell_StillTakesFurniture` G5 | — |
| CellTrafficTests | 3/7 | `Resident_PlayerOnlyPassesThrough_…`, `Companion_PlayerStopsWithRestCellOnResident_…`, `Companion_PlayerStopsNextToDoor_…` F (멈춘 뒤 0.3 초 차지가 주제라 `WalkToCell` 필수, `StandAt` 금지) | 있음: `SteerWalkTests` (지나가는 고양이·멈춘 고양이) |
| DecorCraftTests | 3/12 | `Craft_FromSelectedIngredientSlot_NextTapDoesNotPlace` N | — |
| DecorExpandTests | 5/13 | `Expand_ThenEnterHome_IsLargeWithPiecesWhereTheyWere` F | — |
| DecorPlaceTests | 35/34 | `TapFarOpenCell_WalksIntoReachThenPlaces`, `TapFarOpenCell_DeselectedBeforeArrival_PlacesNothing`, `TapFarPiece_WalksNextToItThenPicksUp`, `TapPiece_DiagonallyInReach_PicksUp` W · `TapDoor_WithFurnitureSelected_LeavesHome` P · `TapCells_OutsideHome_NeitherPlaceNorPickUp`, `TapKeepClearCells_WithFurnitureSelected_JustWalksThere`, `TapOpenCells_UntilStackRunsOut_ThenTapJustWalks` N · `TapPiece_AfterPlacingLastOne_…` F(걷기 한 줄) · `TapRugUnderCat_WithToolSelected_PicksItUp`, `TapSameCell_WithRugSelected_…`, `TapFarPocketCell_WithFurnitureSelected_…` G2 | 있음: `ActionOfferTests.Act_FurnitureInFront_PlacesThenTakesBack`, `ActionPickerTests` (가구는 앞 칸만) |
| DecorWorldTests | 4/7 | `ExpandedHome_ExitAndReturn_StaysLarge`, `FurnishedHome_ExitAndReturnThroughDoor_…` P | — |
| FarmingTests | 21/22 | `RequestTapAt_SoilOutOfReach_StopsInReachAndTills`, `…_ThenAcceptedMoveElsewhere_CancelsPendingUse`, `…_SelectionChangedToRodBeforeArrival_DoesNothing`, `…_SecondSoilWhileWalking_ActsOnlyOnSecond` W · `…_HoeOnGrass_WalksInsteadOfTilling`, `…_HoeOnHomeFloor_DoesNotTill`, `…_NothingToDoOnSoil_WalksOntoCell`, `…_WateringCanOnPlantedSoil_WatersOnce`(둘째 누름), `…_WateringCanOnTilledEmptySoil_HasNothingToDo` N · `…_HoeOnBareSoilInReach_TillsWithoutWalking` G (밭일은 앞 칸·발밑만: 대각선 시작 칸을 가로·세로 옆으로) | 있음: `RepeatHoldTests`, `ActionOfferTests.Act_SoilEmptyHanded_…` |
| FestivalBoothTests | 5/16 | `Request_WhenClosed_LeavesInputUnlockedSameFrame` L · `Tap_StandingDiagonal_StepsToFrontAndOpensWindow` W (대각선에서도 바로 열린다) | 있음: `ActionOfferTests` 이웃 물러서기 |
| ForageTests | 14/21 | `TapSpot_FarAway_WalksNextToItThenPicks`, `TapSpot_TwoCellsAway_WalksInsteadOfPickingFromThere` W · `TapSpot_AlreadyPicked_IsPlainMove`, `TapSpot_NothingGrewToday_IsPlainMove` N | 있음: `ForageTouchTests.ActionButton_FacingSpot_PicksIt` |
| KitchenEatTests | 15/20 | 8 전부 G1 (시작 칸) | — |
| PetCaptureTests | 3/4 | `Capture_Farm_CompanionBehindTheCat` F | — |
| PetChooseTests | 17/14 | `Choose_OutAndBackIn_…` P · `Choose_Relaunch_KeepsTheCompanionBesideTheCat` F · `Choose_TapAHomeFriendWithEmptyHand_ItFollows`, `Choose_TapTheCompanionAtHome_ItStays`, `Choose_FeedingASulkyCompanion_…`, `Choose_AnotherFriend_…` G4 | — |
| PetFeedTests | 10/14 | 없음 (치환만) | — |
| PetFollowTests | 6/25 | `Follow_CatWalksAPath_EndsOnThePreviousPathCell`, `Follow_CatPath_GoesThroughTheCompanionCell` F (걷기가 주제, `WalkToCell`) · `Follow_ThroughTheDoorBothWays_…`, `Follow_RestingOnAPortalCell_TheTapStillUsesThePortal` P · `Follow_BlockingFurnitureOnTheRestCell_…` G3 | — |
| PetHomeTests | 7/14 | `Home_OutTheDoorAndBackIn_…` P · `Home_PlacingFurnitureOnAPetCell_…`, `Home_PlacingARugOnAPetCell_…`, `Home_PickingTheFurnitureUpAgain_…` G3 | — |
| PetTapTests | 12/10 | `Tap_PetCellWhileWalking_StopsAndIsAccepted`, `Tap_FarPetThenPlainMove_DropsTheWaitingFeed`, `Tap_FarPetThenDeselect_ArrivesAndOnlyAsks`, `Tap_CellBeyondThePet_WalksThroughItsCell` W · `Tap_OwnCellOnAPetWithADish_EatsFirst` G1 (W) | 있음: `ActionPickerTests` (발밑 애완동물 > 먹기), `ActionOfferTests.Act_WildPetInFront_FeedsIt` |
| PetWildTests | 10/14 | `Wild_TapFromAfar_WalksBesideItThenFeeds` W · `Wild_WalkingInThroughThePortal_…` P | 있음: `ActionOfferTests.Act_WildPetInFront_FeedsIt` |
| RanchTests | 4/22 | `TapAnimal_FromAfar_…`, `TapProduct_FromAfar_…` W · `WalkThroughGate_IntoRanch_…` P | **새로 필요 (S4b)**: 산출물 거두기 하나 (`UseCell(산출물)`, S2·S3 가 PlayMode 로 못 본 것) |
| ResidentScheduleTests | 1/15 | `Walk_ThroughResidentCell_IsNotBlocked` F (`WalkToCell`, 걷기가 주제) | — |
| ResidentTalkTests | 4/18 | 없음 (대각선 서기로 통과) | — |
| SeasonPlantingTests | 9/11 | `TapTilledSoil_OutOfSeasonSeedFromAfar_WalksThenShowsNotice` W | 있음: 같은 파일의 `TapTilledSoil_OutOfSeasonSeed_ShowsNoticeAndKeepsSeed` (치환 뒤) |
| SettingsFlowTests | 1/23 | `Close_OnTap_ResumesClockAndInput` L | — |

### 4.3 A·D — S4b 일감: `RequestMoveTo`·`RequestTapAt` (탭 길 공개 API)

| 파일:줄 | 처리 |
|---|---|
| AwayTests 525 | `WalkToCell(포털 칸, false)` (D) |
| AwayTests 552, DayCycleTests 398 | 걷는 중이 주제: `HoldStick(열린 방향)` 으로 걷게 하고 `Mover.IsMoving` 을 기다린다 (D 아님, 걷기) |
| AwayTests 620, DayCycleTests 232, SettingsFlowTests 141, ShopTests 185 | L 의 반대: 잠긴 동안 `Assert.IsFalse(UseCell(할 일 있는 칸))` + 스틱으로 움직이지 않음 |
| CatAnimationTests 80 | `WalkToCell(_aboveStart)` (걷는 그림이 주제) |
| DayCycleTests 176, 206–210, 329, 483–487 | 침대: `UseCell(침대 칸)`. `Bed_TappedThenTappedElsewhere_CancelsInteraction`, `Bed_TappedThenUnreachableTap_StillAsks`, `Bed_Tapped_WalksNextToBedAndAsks` 는 W (기다리던 상호작용이 없다) |
| DecorPlaceTests 168, 185, 732 | `WalkToCell(칸)` (`MoveBehindPiece_PathGoesAroundIt` 는 W: 플레이어는 길을 찾지 않는다) |
| DecorWorldTests 129, 162, FarmSaveLoadTests 503, MapFlowTests 358, SaveLoadTests 64, SettingsFlowTests 193, ShopTests 457, FarmingTests 455 | `WalkToCell(포털 칸)` (전환 중을 보면 `false`) (D) |
| FarmingTests 359, 378, 414 | 속한 시험이 W |
| FarmingTests 459 | `Assert.IsFalse(UseCell(…))` (전환 중) |
| FishingTests 569, 578 | 속한 시험이 W (S4a 에서 표시함) |
| ForageTests 244 | `RequestMoveTo_AcrossSpot_DoesNotPick` → `WalkToCell` 로 그 자리를 지나도 줍지 않음 (뜻 같음) |
| ShippingTests 274, 293, 301 | `Bin_Tapped_WalksNextToBinAndShips` → `UseCell(상자 칸)`. `Bin_TappedThenMovedElsewhere_DoesNotShip` 은 W |
| ShopTests 527 | `UseCell(좌판 칸)` |
| WorldMovementTests 전부 | B (탭 길의 길 찾기 걷기). `WalkingOntoPortal_MovesPlayerToTargetRegionSpawn`, `Capture_SavesScreenshotsWhenRequested` 는 `WalkToCell` 로 옮겨 남김 (D) |
| PetModelRulesTests (EditMode) `PlainMoveReturn` | 원문 구조 닻. S5 (설계 2.11 의 닻 다시 걸기) |

### 4.4 B — 탭 걷기 자체가 주제 (S5 에서 파일째 지움)

| 파일 | 시험 | 지키던 성질 → 새 조작에서 지키는 곳 |
|---|---|---|
| TapWalkTests (Runtime) | 4 | 연타 떨림 없음 → `SteerWalkTests` (방향 히스테리시스) · 걷는 중 먹기 → **`ControlCarryOverTests.HoldAct_EatWhileWalking_EatsOnceAndKeepsWalking` (S4a 새로)** · 포털로 걷던 중 먹기 → 해당 없음 (걷기와 동작이 독립) |
| OpenOnTapTests | 8 | 창 뒤에서 걸어오기 → 없어짐 (설계 2.11) · 주민과 마주 봄 → `ActionOfferCaptureTests.Capture_StandingFacing_…` · 창이 뜨면 멈춤 → `SteerLockTests` 14종 |
| HoldWalkInputTests | 9 | 누르고 걷기 → 조이스틱 (`TwoThumbControlsTests`) · 핫바 위 누름은 걷지 않음 → **`ControlCarryOverTests.Stick_HudButtonsOutsideZoneAndFingerOnButton_DoesNotWalk` (새로)** · 확인 창이 뜨면 멈추고 닫힌 뒤 다시 대야 걷기 → `SteerLockTests` · 지역이 바뀌면 걷지 않음 → 반대가 새 설계 (`SteerPortalTests` 가 이어 걷기를 본다) |
| TapPictureTests | 6 | 그림 범위로 대상 고르기 → `ActionOfferTests.Mark_WrapsCellOrPicture_…`, 좁은 곳 ① (주민 앞 가게) |
| TapInputTests, TouchInputTests | 3 + 3 | UI 위 누름 → 새 시험(위) · 확인 창 중 → `SteerLockTests` · 창을 연 손가락을 떼면 답이 되지 않음 → **`ControlCarryOverTests.ActionButton_HeldWhenSleepConfirmOpens_ReleaseDoesNotAnswer` (새로)** · `Touch_OnSummaryOverBlackScreen_ClosesSummary` 는 UI 라 남겨 다른 파일로 옮김 (S4b) |
| FarmTouchTests | 23 | 끌기 → `RepeatHoldTests` (여섯 칸, 씨앗 수, 첫 동작 잠금, 1.5 배) · 가방이 차면 그침 → **`ControlCarryOverTests.HoldAct_HarvestRowUntilBagFills_StopsAndKeepsWalking` (새로)** · 두 손가락(하나는 핫바) → **`ControlCarryOverTests.Hotbar_SecondFingerWhileStickHeld_SelectsAndKeepsWalking` (새로)** · 앞 흙 갈기 → `TwoThumbControlsTests.ActionButton_Touched_TillsSoilInFront` · `Camera_BesideSoil_ShowsWholeSoilBetweenHudBands` 와 `Touch_OnHotbarSlot_…` 은 남길 것이라 다른 파일로 옮김 (S4b) |
| WorldMovementTests | 3 (나머지 둘은 4.3) | 길 찾기 걷기 → 플레이어는 길을 찾지 않는다. 벽 → `SteerRegionWalkTests` (1만 걸음) |
| EditMode: TapRouterTests, TapPathPlannerTests, TapPickerTests, FarmDragQueueTests, PressHoldTrackerTests, HoldWalkTargetTests | 10+8+7+13+10+8 | 코드와 함께 지움. 우선순위 표 → `ActionPickerTests`, 끌기 규칙 → `RepeatLockTests` |
| A 파일 안의 W 시험 | 4.2·4.3 의 W | 표의 "대신하는" 칸 |

### 4.5 C — 가상 손가락·마우스로 월드 칸을 누름

시스템마다 하나를 `StandFacing` + `TouchActionButton()` 으로 바꾸고, 월드 칸을 누르는 나머지는 A 와 겹치므로 W. UI(창의 버튼, 핫바)를 누르는 시험은 그대로 둔다.

| 파일 | 월드 칸 누름 (→ 하나만 동작 버튼, 나머지 W) | UI 누름 (남김) |
|---|---|---|
| **ForageTouchTests** (S4a 본보기) | `ActionButton_FacingSpot_PicksIt`, `ActionButton_FarmSpotAtBottomOfScreen_PicksIt` 로 바꿈 | `Spots_CatStandingOnThem_AreNotUnderUi` (E 성격, S6a 에서 동작 버튼 뭉치 기준으로) |
| **MealTouchTests** (S4a 본보기) | `ActionButton_WithDishSelectedNothingAround_Eats` 로 바꿈 | `Finger_OnHotbarDishSlot_SelectsAndDoesNotEat` (기기만 `ControlTouch` 로) |
| **TwoThumbControlsTests** (S4a) | 도우미를 `TouchStick`·`TouchActionButton` 으로 | — |
| DecorTouchTests | `Finger_OnOpenCell_…Places` 하나, 나머지 넷 W | 둘 |
| EconomyTouchTests | — | 둘 (기기만) |
| FestivalTouchTests | `Touch_BoothCell_WalksAndOpensWindow` 하나, `Touch_BoothWithSecondFingerHeld_StillOpens` → 스틱 손가락 + 버튼 손가락으로, `Touch_HotbarUnderBlocker_…`, `Touch_CloseButton_…` 은 열기만 `UseCell` | 둘 |
| FishingTouchTests | `Touch_OnWaterWithRod_Casts` 하나, `Touch_SecondFingerDuringBite_Catches` → 스틱 손가락 + 버튼 손가락 | 하나 |
| KitchenTouchTests | `Finger_OnStoveCell_…` 하나 | 넷 |
| PetTouchTests | `Touch_WildPetWithFood_Feeds` 하나, 두 손가락 셋은 "두 손가락이 같은 프레임" 이 주제라 W (버튼은 하나) | — |
| QuestTouchTests, ResidentTouchTests, WorkTouchTests | 월드 하나씩 | 하나·하나·둘 |
| RanchTouchTests | `Finger_OnAnimalCell_…` 하나, `Finger_OnProductCell_…` W, `TappableCells_AreNotUnderUi` 는 E (S6a) | — |
| EconomyInputTests, FarmInputTests, ResidentInputTests, SeasonInputTests | 가상 마우스의 월드 칸 클릭은 전부 W (손가락 시험이 시스템마다 하나 있다). `Click_OnWorldWhileShopOpen_DoesNotMovePlayer` 는 `SteerLockTests` 가 본다 | UI 클릭 남김 |
| HotbarFoldTests | `Click_OutsideWhileExpanded_CollapsesAndWalks`, `Click_OnSoilWhileExpanded_…` → 바깥 누름으로 접기는 남기되 월드 결과(걷기·갈기) 단언은 지움 (`IA_Gameplay/Tap` 은 남는다, 설계 2.11) | 셋 |
| SettingsLayoutTests | `Gear_WithSecondFinger_StillOpensOnce` 의 둘째 손가락을 스틱 손가락으로 | `Gear_UnderFinger_DoesNotWalk` 남김 |
| MapFlowTests | — (UI 만. 358 줄은 4.3) | 다섯 |

### 4.6 D — 포털·지역 이동

| 파일 | 처리 |
|---|---|
| **HomeRegionTests** (S4a 본보기) | `RequestMoveTo(문)` 셋 → `WalkToCell(문 칸)` / `WalkToCell(포털, false)`. 같음 |
| **DayCycleTests** `Clock_DuringRegionTransition_DoesNotRun` (S4a 본보기) | `WalkToCell(포털, false)`. 같음 (나머지 줄은 4.3) |
| **RanchGateTests** (S4a 본보기) | 열린 문·목장 포털 → `WalkToCell`. `TapGate_WhenLocked_WalksNextToItAndStaysInFarm` → `SteerIntoGate_WhenLocked_StaysInFarm` (문 앞까지 걸어가 닫힌 문 쪽으로 0.3 초 밀어도 넘어가지 않음). 지운 단언 없음, "탭하면 문 앞까지 걸음" 대신 "밀어도 막힘" |
| 그 밖 (DecorWorld, DecorPlace, PetChoose, PetFollow, PetHome, PetWild, Ranch, Away, SaveLoad, FarmSaveLoad, MapFlow, SettingsFlow, Shop, Farming) | 4.2·4.3 의 P |

### 4.7 E — 배치·누르는 영역

| 파일 | 처리 (단계) |
|---|---|
| HotbarLayoutTests, MapLayoutTests, HitAreaLayoutTests | 고른 배치(아래 한 줄 동작·든 것·지도)의 새 자리 값으로 (S6a) |
| FurnitureLayoutTests, RanchTouchTests.TappableCells_AreNotUnderUi, ForageTouchTests.Spots_… | "누를 칸이 UI 밑이 아니다" → "대상에 닿는 자리에 선 고양이와 대상이 버튼 뭉치에 가리지 않는다" (설계 기준 6, S6a) |
| DayLoopTapTests | `DayLoopControlTests` 로 새로 (S7, 기준 3). 지우기 전 기준 16.14 초 |
| **ControlCarryOverTests.Stick_HudButtonsOutsideZoneAndFingerOnButton_DoesNotWalk** (S4a 새로) | 켜진 HUD 버튼(접힌·펼친 핫바)이 조이스틱 구역과 겹치지 않음 + 핫바 버튼에 댄 손가락은 걷지 않음. S6a 가 배치를 바꾸면 이 시험이 먼저 잡는다 |

## 5. 셈

| | 파일 | 곳 |
|---|---|---|
| S4a 에서 끝남 (A, C 본보기, D 본보기) | A 32 + C 3 + D 3 | `TapCell`·`TapSelf` 131, `RequestMoveTo` 4, 가상 손가락 3 |
| S4b: 남은 `TapCell`·`TapSelf` (4.2) | 22 | 196 곳, 그중 손이 가는 시험 75 (W 19, P 9, F 10, N 11, L 3, G 23 — G 는 Opus 권장) |
| S4b: `RequestMoveTo`·`RequestTapAt` (4.3) | 15 (+ EditMode 닻 1) | 45 곳 |
| S4b: C (4.5) | 16 | 시스템마다 하나 바꾸고 나머지 W |
| S5 에서 지움 (B) | Runtime 8 + EditMode 6 + A 안의 W | 약 90 시험 |
| S4a 의 새 조작 시험 | `ControlCarryOverTests` 5 | — |
