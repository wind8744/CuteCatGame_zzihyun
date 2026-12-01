# Cat Games

귀여운 고양이들이 주인공인 모바일 게임 모음 저장소입니다.
구조와 규칙은 [CLAUDE.md](CLAUDE.md)를 따릅니다.

## 게임 목록

| 게임 | 장르 | 폴더 | 상태 |
|---|---|---|---|
| 고양이 마을 (CatVillage) | 생활·농장 시뮬레이션 + 방치형 | `Games/CatVillage` | M0~M6b, M7a, M7b, M8a, M8b, M9a 완료 (M9a 집 꾸미기와 제작: 가구 여덟을 마을의 가구 진열대에서 사거나 집의 작업대에서 재료로 만들어 집의 빈 칸에 놓고, 필요 없으면 절반 값에 출하하고, 재화 5000 으로 집을 한 번 넓힌다). 다음은 M9b (애완동물·축제·도감). 테스트는 EditMode 1190개, PlayMode 896개. [기획서](Docs/CatVillage.md) |

## 공통 패키지

| 패키지 | 역할 |
|---|---|
| `com.catgames.core` | 씬 흐름, 세이브, 오디오, 풀링, 이벤트 버스, 로깅 |
| `com.catgames.cats` | 고양이 캐릭터 정의·스킨·애니 규격·표정 |
| `com.catgames.ui` | 공통 UI 키트 |
| `com.catgames.services` | 광고 / IAP / 분석 래퍼 |

## 시작하기

1. `UNITY_VERSION`에 적힌 Unity 버전을 Unity Hub로 설치합니다. iOS Build Support 모듈도 함께 설치합니다. Android는 나중에 추가할 예정입니다.
2. `git lfs install` 후 클론합니다.
3. `Games/<GameName>`을 Unity Hub에 추가해 엽니다.
