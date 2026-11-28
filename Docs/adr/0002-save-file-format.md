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
- 골든 테스트(`Save_WritesExactGoldenText`, `Load_GoldenV1File_RestoresSections`, 게임의 `SaveDataTests`, `Relaunch_GoldenV1File_Loads`, M3 의 `FarmSaveDataTests`, `FarmSaveCodecTests`, `InventorySaveCodecTests`, `Relaunch_GoldenM3Sections_RestoresFarmAndBag`, `Relaunch_GoldenM2File_HasEmptyFarmAndStarterKit`, M4 의 `EconomySaveDataTests`, `EconomySaveCodecTests`, `Relaunch_GoldenM4Economy_RestoresCoinsAndBin`, `Relaunch_GoldenM3Sections_HasZeroCoinsAndEmptyBin`, M5 의 `ResidentSaveDataTests`, `ResidentSaveCodecTests`, `Relaunch_GoldenM5Residents_RestoresPointsAndDays`, `Relaunch_GoldenM4Sections_StartsEveryoneAtZero`, M6a 의 `Relaunch_GoldenM3Sections_LoadsAsSpringAndKeepsPumpkin`, `Save_InAutumn_WritesOnlyTheEightKnownSections` (M6b 에서 섹션이 둘 늘어 이름이 `…SixKnownSections` 에서 바뀌었다), M6b 의 `InventorySaveCodecTests` 의 `Capture_TwelveSlotStarterBag_WritesGoldenV2Text`·`Restore_GoldenV2Text_RestoresRodInLastSlot`, `BagTwelveTests` 의 `Relaunch_V1EightSlotBag_KeepsSlotsAndGrantsRodLast`·`Relaunch_GoldenV2Inventory_RestoresAsWritten`, `FishingTallyTests` 의 `SaveData_ToJson_WritesGoldenText`, `ForageSaveCodecTests` 의 `Capture_EmptyLedger_WritesGoldenText`·`Capture_TwoSpots_WritesGoldenText`·`Restore_GoldenText_RestoresBothSpots`, `Relaunch_GoldenFishingSection_RestoresCount`, `Relaunch_GoldenForageSection_RestoresAndRewritesSameText`)의 문자열은 고치지 않는다. 깨지면 버전을 올리라는 신호다. `Relaunch_GoldenM3Sections_HasZeroCoinsAndEmptyBin` 은 M6b 부터 다시 쓴 가방을 "골든의 여덟 칸 + 빈 칸 넷"과 견준다 (골든 글자는 그대로다).

## 대안
- 체크섬 헤더와 세 세대 보관: 지금의 저장 내용(정수 넷과 문자열 하나)에는 과하다. 기기에서 조용한 손상이 보고되면 `_formatVersion` 2 로 넣는다.
- 중앙 마이그레이션 레지스트리: 등록할 것이 없다. 섹션의 버전을 주인에게 넘기는 것으로 충분하다.

## 결과
- 섹션을 하나 더할 때 고치는 곳은 그 주인 하나다.
- 옛 빌드로 되돌리면 더 새 저장은 읽히지 않고, 새로 저장하는 순간 원본이 `save.json.newer-…` 로 남는다.
