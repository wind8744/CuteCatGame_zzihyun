# ADR 0002: 세이브 파일 형식과 버전 규칙

- 날짜: 2026-11-25
- 상태: 채택

## 맥락
M2 에서 `com.catgames.core` 에 세이브 시스템을 올렸다. `JsonUtility` 는 필드 이름을 그대로 JSON 키로 쓰고, 모르는 키를 조용히 버리고, 타입이 어긋난 값을 조용히 0 으로 만든다. 형식이 실수로 바뀌면 사용자의 진행이 사라진다.

## 결정
- 파일은 JSON 엔벨로프 하나다: `_formatVersion`, `_savedAtUnix`, `_sections[{_id, _version, _json}]`. 섹션의 내용은 주인이 만든 JSON 문자열이다.
- **필드 이름이 곧 파일 형식이다.** 저장 DTO 의 필드를 더하거나, 빼거나, 이름이나 타입을 바꾸면 그 섹션의 `SaveVersion` 을 올리고 옛 DTO 클래스와 옮기는 코드를 남긴다. 필드를 더하기만 해도 올린다 (옛 빌드가 한 번 저장하면 새 필드가 사라지기 때문이다).
- 엔벨로프의 모양을 바꾸면 `SaveSystem.FormatVersion` 을 올린다. `_formatVersion` 이라는 키 이름은 바꾸지 않는다.
- 저장 DTO 에는 정수와 문자열만 쓴다 (실수, Unity 구조체, enum, Dictionary 를 넣지 않는다).
- 여러 개를 담아야 하면 같은 규칙을 지키는 DTO 의 `List` 하나를 쓴다 (엔벨로프의 `_sections` 와 같은 모양. M3 의 `farm._plots`, `inventory._slots`). 참·거짓은 0·1 의 정수로 쓴다.
- 문자열 필드에 담는 id (지역, 아이템, 작물)도 파일 형식의 일부다. 한번 내보낸 id 는 바꾸지 않는다. 지금 없는 id 를 만난 주인은 그 항목만 건너뛰거나 비운다.
- `JsonUtility` 는 키가 없는 문자열 필드를 null 로, 타입이 어긋난 목록을 빈 목록으로 읽는다 (던지지 않는다). 복원 코드는 문자열을 `string.IsNullOrEmpty` 로 보고, 비어 있으면 안 되는 목록은 스스로 검사한다.
- 이 빌드가 읽지 못한 파일(깨진 파일, 읽기에 실패한 파일, 더 새 버전의 파일)은 지우지도 덮어쓰지도 않는다. 다른 이름으로 옮긴 뒤에만 그 자리에 쓴다.
- 주 파일이 깨졌거나 읽히지 않으면 백업 파일에서 이어진다. 주 파일이 더 새 버전이면 백업으로 물러나지 않는다 (모르는 사이에 옛 진행으로 이어지지 않게).
- 섹션의 주인은 자기가 쓸 수 없는 값(예: 1 보다 작은 날짜, 빈 지역 id)을 만나면 던진다. 조용히 기본값으로 고쳐 쓰지 않는다. 설정이나 지도가 바뀌면 정상 저장도 벗어날 수 있는 범위만 잘라 넣는다.
- 주인이 가진 수(재화)가 설정의 상한을 넘으면 던지지 않고 상한으로 자른다. 주인이 스스로 쓰지 않는 값(음수, 0 개짜리 항목, 같은 id 의 항목 둘)은 던진다.
- 엔벨로프의 `_savedAtUnix` 는 M4 부터 오프라인 진행의 기준 시각으로 읽힌다 (형식은 그대로다). 이 값을 0 으로 쓰거나 지금이 아닌 시각으로 쓰는 저장 경로를 만들지 않는다. 0 은 "저장 시각 없음"이고 오프라인 진행을 하지 않는다.
- 날짜를 담는 필드는 1 부터의 날짜이고 0 은 "없음"이다 (M5 의 `residents._lastTalkDay`, `_lastGiftDay`). "오늘 이미 했는가"는 그 날짜가 오늘과 같은가로 판정하고, 하루의 끝에 지우는 필드를 두지 않는다.
- 주인의 목록에 이 빌드가 모르는 id 가 있으면 그 항목만 건너뛰고, 이 빌드가 아는 id 가 목록에 없으면 기본값이다 (콘텐츠가 늘거나 준 빌드 사이를 오간다). 다만 주인이 언제나 한 개 이상을 쓰는 목록이 통째로 비어 있으면 깨진 것으로 보고 던진다 (`inventory._slots`, `residents._residents`: `JsonUtility` 가 타입이 어긋난 목록을 빈 목록으로 읽기 때문이다). 주민의 id 는 `CatDefinition` 의 코드 이름이라 로스터의 이름을 바꾸면 저장이 끊긴다.
- 날짜에서 계산되는 것(M6a 의 계절, 계절 안의 날, 해, 날씨)은 저장하지 않는다. 그 계산에 드는 수치(계절의 길이, 날씨의 씨앗과 확률)는 저장된 날짜의 뜻을 정하므로 파일 형식의 일부로 다룬다: 내보낸 뒤에 바꾸려면 `clock` 섹션의 버전을 올려 날짜를 옮기거나, 그 값을 저장하는 쪽으로 바꾼다.
- 하루가 넘어갈 때 일어난 일(성장, 판매, 계절의 정리, 비의 물)은 날짜와 함께 한 번의 저장에 실린다. "오늘 이미 일어났는가"를 따로 적지 않고, 이어 하는 날에는 그 일을 다시 일으키지 않는다. 자리를 비운 사이에 건너뛴 계절의 정리도 "미뤄 둔 일"로 적지 않는다: 다음에 깨어서 맞는 계절의 첫날이 그때의 밭을 보고 정리한다. 비 오는 날에 새로 간 밭이 젖는 것은 저장된 상태가 아니라 날짜에서 나온 날씨로 판정한다.
- 출하 상자의 항목(`economy._bin`)은 아이템의 종류를 가리지 않는다. M6a 부터 씨앗도 들어가지만 항목의 모양(아이템 id 와 수)이 그대로라 `economy` 의 버전을 올리지 않았다 (`EconomySaveCodecTests` 의 `Capture_SeedEntry_WritesSameShapeAsProduce`, `Restore_SeedEntry_KeepsEntryWithoutAdjusting`). 씨앗에 파는 값이 없던 빌드가 그런 저장을 읽으면 상자의 씨앗은 값 없이 팔린다.
- `inventory` 는 M6b 에서 버전 2 다. DTO 의 필드는 버전 1 과 같지만 칸이 여덟에서 열둘로 늘었고, 버전 1 을 읽는 코드는 칸 수를 넘는 칸을 조용히 버린다. **목록의 길이가 늘어 옛 빌드가 뒤를 잘라 읽게 되는 변경도 버전을 올린다.** 버전 1 을 읽은 주인은 칸과 고른 칸을 그대로 두고, 가방에 낚싯대가 없으면 번호가 가장 높은 빈 칸에 하나 넣는다. 버전 2 는 적힌 그대로 읽는다 (넣어 주지 않는다). M6b 의 저장을 M6a 까지의 빌드가 만나면 `inventory` 를 읽지 않고 (더 새 버전이다) 파일은 지켜진다.
- M6b 의 새 섹션 `fishing` (`_day`, `_count`: 마지막으로 잡은 날짜와 그날 잡은 수), `forage` (`_spots[{_regionId, _cellX, _cellY, _pickedDay}]`: 자리마다 마지막으로 주운 날짜). 둘 다 버전 1 이고, "마지막으로 한 날짜"를 적고 하루의 끝에 지우지 않는다. 낚시 중이라는 것, 오늘 어느 자리에 무엇이 났는지는 저장하지 않는다 (날짜에서 나온다). `forage` 에 지금 없는 자리의 기록이 있으면 그 기록만 건너뛴다. 섹션이 없으면 잡은 수 0 과 빈 장부다.
- 채집의 씨앗·확률·자리의 순서와 물고기의 무게는 지난 날의 것을 남기지 않으므로 파일 형식의 일부가 아니다 (계절의 길이, 날씨의 씨앗과 다르다. 내보낸 뒤에도 바꿀 수 있다).
- M7a 의 새 섹션 `quest` (`_itemIds[]`, `_counts[]`, `_coins`, `_completedDay`: 나란한 목록 둘이 줄마다 아이템 id 와 낸 수다. 줄을 번호가 아니라 아이템 id 로 가리키므로 의뢰의 표가 바뀌어도 낸 수가 다른 아이템으로 옮겨 가지 않는다. 완수는 날짜로 적고 낸 수에서 계산하지 않는다 — 0 은 "아직"이고, 날짜가 있으면 낸 수가 모자라도 완수다), `ranch` (`_animals[{_tendedDay, _readyDay, _collectedDay}]`: 동물의 순서는 설정의 순서라 내보낸 뒤에는 끝에만 붙인다. 산출물이 놓여 있는가는 저장하지 않고 이 날짜들과 오늘에서 계산한다). 둘 다 버전 1 이고 날짜는 `clock._day` 와 같은 눈금이다. 문이 열려 있는가도 저장하지 않는다 (완수에서 나온다). 섹션은 이제 열 개다: `clock`, `world`, `farm`, `inventory`, `economy`, `residents`, `fishing`, `forage`, `quest`, `ranch`. 기존 여덟 섹션의 버전과 모양은 바뀌지 않았고, `world` 의 지역 id 에 `Ranch` 가 올 수 있다.
- 두 섹션이 없는 M6b 까지의 저장은 처음 상태로 읽힌다: 낸 것이 없는 의뢰와 빈 장부 (문은 닫혀 있다). 반대로 M7a 의 저장을 M6b 까지의 빌드가 만나면 두 섹션의 주인이 없어 읽지 않고, 그 빌드가 저장하면 두 섹션은 사라진다 (섹션이 늘 때의 기존 한계다). 고양이가 `Ranch` 에 저장돼 있으면 그 빌드는 시작 지역에서 시작한다.
- `quest` 의 복원: 두 목록의 길이가 다르거나, id 가 비었거나 겹치거나, 수·재화·날짜가 음수면 던진다. 지금 의뢰에 없는 아이템의 줄은 그 줄만 건너뛰고, 필요 수나 필요 재화를 넘는 값은 그 수로 자른다 (의뢰의 표가 바뀌면 정상 저장도 벗어난다). 재화는 한 번에 내므로 주인이 쓰는 `_coins` 는 0 이거나 필요 재화 전부다. 손으로 고친 저장에 그 사이의 값이 있으면 그대로 읽고, 다음 납품이 남은 것을 한 번에 낼 수 있을 때 낸다. `ranch` 의 복원: 날짜가 음수면 던지고, 지금 동물보다 많은 기록은 건너뛰고, 모자라면 남은 동물은 빈 채다. 두 섹션은 목록이 비어 있어도 던지지 않는다 (처음 상태와 같다).
- M7b 의 새 섹션 `cooking` (`{"_fedDay":N}`: 마지막으로 요리를 먹은 날짜. 1 부터의 날짜이고 0 은 "없음"이다). 버전 1 이고 날짜는 `clock._day` 와 같은 눈금이다. **날짜에서 나오지 않는 하루짜리 상태(먹어서 그날 걷기가 빨라진 것)는 참·거짓이 아니라 그 일이 일어난 날짜로 적는다**: 먹은 상태는 `_fedDay` 가 오늘과 같은가로 계산하고, 하루의 끝에 지우지 않는다 (날이 넘어가는 어떤 길에서도 이 값을 바꾸지 않는다). 먹은 상태, 속도 배율, 레시피, 요리 창이 열려 있는가는 저장하지 않는다. 레시피에는 해금이 없어 저장할 것이 없다. 요리는 새 아이템 id 여섯일 뿐이라 가방의 요리는 `inventory` 에 다른 아이템처럼 들고, `inventory` 의 버전은 2 그대로다. 조리는 이 섹션을 바꾸지 않는다 (`Relaunch_CookedDish_StaysInBag`). 섹션은 이제 열한 개다: `clock`, `world`, `farm`, `inventory`, `economy`, `residents`, `fishing`, `forage`, `quest`, `ranch`, `cooking`. 기존 열 섹션의 버전과 모양은 바뀌지 않았다.
- `cooking` 섹션이 없는 M7a 까지의 저장은 처음 상태로 읽힌다: 먹은 날 0, 먹지 않은 상태다 (`CookingSaveLoadTests` 의 `Load_SaveWithoutCookingSection_StartsNotFed`). 다음 저장부터 섹션이 생긴다. 반대로 M7b 의 저장을 M7a 까지의 빌드가 만나면 이 섹션의 주인이 없어 읽지 않고, 그 빌드가 저장하면 섹션은 사라진다 (섹션이 늘 때의 기존 한계다).
- `cooking` 의 복원: 섹션의 버전은 보지 않는다. 내용이 JSON 이 아니면 `JsonUtility` 가 던지고, 비어 있거나 `_fedDay` 가 음수면 주인이 던진다 (`InvalidDataException`). 그때 먹은 날은 0 으로 남고, 다른 섹션(시계, 가방)은 저장된 대로 읽히고, 원본 파일은 덮어쓰기 전에 `save.json.corrupt-…` 로 남는다 (`Load_NegativeFedDay_LogsAndStartsNotFedAndKeepsOtherSections`). 오늘보다 뒤의 날짜는 던지지 않고 그대로 읽는다: 오늘과 같지 않으므로 먹지 않은 상태고, 그날 먹으면 오늘로 덮인다 (`Load_FedDayInFuture_IsNotFedAndEatingOverwritesIt`. 시계 섹션만 깨져 날짜가 돌아간 저장에서 생길 수 있다).
- 골든 테스트(`Save_WritesExactGoldenText`, `Load_GoldenV1File_RestoresSections`, 게임의 `SaveDataTests`, `Relaunch_GoldenV1File_Loads`, M3 의 `FarmSaveDataTests`, `FarmSaveCodecTests`, `InventorySaveCodecTests`, `Relaunch_GoldenM3Sections_RestoresFarmAndBag`, `Relaunch_GoldenM2File_HasEmptyFarmAndStarterKit`, M4 의 `EconomySaveDataTests`, `EconomySaveCodecTests`, `Relaunch_GoldenM4Economy_RestoresCoinsAndBin`, `Relaunch_GoldenM3Sections_HasZeroCoinsAndEmptyBin`, M5 의 `ResidentSaveDataTests`, `ResidentSaveCodecTests`, `Relaunch_GoldenM5Residents_RestoresPointsAndDays`, `Relaunch_GoldenM4Sections_StartsEveryoneAtZero`, M6a 의 `Relaunch_GoldenM3Sections_LoadsAsSpringAndKeepsPumpkin`, `Save_InAutumn_WritesOnlyTheKnownSections` (섹션의 수를 세는 테스트다. M6b 에서는 `…TheEightKnownSections` 였고, M7a 에서 섹션이 열이 되면서 이름에서 수를 뺐다. M7b 부터 열한 섹션을 센다), M6b 의 `InventorySaveCodecTests` 의 `Capture_TwelveSlotStarterBag_WritesGoldenV2Text`·`Restore_GoldenV2Text_RestoresRodInLastSlot`, `BagTwelveTests` 의 `Relaunch_V1EightSlotBag_KeepsSlotsAndGrantsRodLast`·`Relaunch_GoldenV2Inventory_RestoresAsWritten`, `FishingTallyTests` 의 `SaveData_ToJson_WritesGoldenText`, `ForageSaveCodecTests` 의 `Capture_EmptyLedger_WritesGoldenText`·`Capture_TwoSpots_WritesGoldenText`·`Restore_GoldenText_RestoresBothSpots`, `Relaunch_GoldenFishingSection_RestoresCount`, `Relaunch_GoldenForageSection_RestoresAndRewritesSameText`, M7a 의 `QuestSaveCodecTests` 의 `Capture_NewProgress_MatchesGolden`·`Capture_AfterDeliveries_MatchesGolden`·`Restore_CompletedGolden_RoundTrips`, `RanchSaveCodecTests` 의 `Capture_NewLedger_MatchesGolden`·`Capture_AfterTendAndCollect_MatchesGolden`·`Restore_Golden_RoundTrips`, `QuestSaveLoadTests` 의 `NewGame_Save_WritesQuestSectionGolden`, `RanchSaveLoadTests` 의 `NewGame_Save_WritesRanchSectionGolden`, M7b 의 `CookingSaveLoadTests` 의 `NewGame_Save_WritesCookingSectionGolden` (`{"_fedDay":0}`)·`Relaunch_AfterEating_StaysFedThatDay` (`{"_fedDay":3}`))의 문자열은 고치지 않는다. 깨지면 버전을 올리라는 신호다. `Relaunch_GoldenM3Sections_HasZeroCoinsAndEmptyBin` 은 M6b 부터 다시 쓴 가방을 "골든의 여덟 칸 + 빈 칸 넷"과 견준다 (골든 글자는 그대로다).

## 대안
- 체크섬 헤더와 세 세대 보관: 지금의 저장 내용(정수 넷과 문자열 하나)에는 과하다. 기기에서 조용한 손상이 보고되면 `_formatVersion` 2 로 넣는다.
- 중앙 마이그레이션 레지스트리: 등록할 것이 없다. 섹션의 버전을 주인에게 넘기는 것으로 충분하다.

## 결과
- 섹션을 하나 더할 때 고치는 곳은 그 주인 하나다.
- 옛 빌드로 되돌리면 더 새 저장은 읽히지 않고, 새로 저장하는 순간 원본이 `save.json.newer-…` 로 남는다.
