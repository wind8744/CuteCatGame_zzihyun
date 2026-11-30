# Cat Games

귀여운 고양이들이 주인공인 모바일 게임 모음 저장소입니다.
구조와 규칙은 [CLAUDE.md](CLAUDE.md)를 따릅니다.

## 게임 목록

| 게임 | 장르 | 폴더 | 상태 |
|---|---|---|---|
| 고양이 마을 (CatVillage) | 생활·농장 시뮬레이션 + 방치형 | `Games/CatVillage` | M0~M6b, M7a, M7b, M8a, M8b 완료 (M8 일꾼: 집의 일꾼 게시판에서 친해진 주민에게 밭에 물 주기, 동물 돌보기, 낚시와 채집을 맡긴다 — 일한 날마다 일당이 나가고, 꺼 둔 날에도 일하고, 일꾼이 가져온 것은 받는 상자에 쌓여 게시판에서 꺼낸다). 다음은 M9 (꾸미기와 수집). 테스트는 EditMode 1094개, PlayMode 781개. [기획서](Docs/CatVillage.md) |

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
