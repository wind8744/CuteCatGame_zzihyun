# M10c 조작 다듬기

- 상태: 완료 (2026-12-14, main 에 병합). 사용자 플레이 체크리스트는 하지 않고 병합했다: 사용자가 다음 마일스톤에서 조작을 조이스틱 + 동작 버튼으로 바꾸기로 해 탭 조작의 손맛 질문이 대부분 낡았다 (§9 167번). 브랜치 `feat/village-m10c-controls`.
- 근거: M10b 병합 전 사용자 플레이(2026-12-14)의 느낌 여섯.
- 목표: 탭 한 번과 끌기 한 번이 뜻한 일을 바로 하게 만든다. 창은 바로 열리고, 밭은 쓸고, 고양이는 떨지 않고, 서로 겹치지 않고, 지도로 건너뛰고, 핫바가 길을 가리지 않는다.
- 쓴 모델:
  - 장르 조사: `genre-researcher`.
  - 설계: Fable.
  - 구현: `implementer` (Opus) 기본, S4b·S6b 만 `implementer-light` (Sonnet).
  - 병합 전 리뷰: Fable.

## 사용자 요구 (2026-12-14)

1. 가판대·주민은 탭하면 바로 창이 뜨게.
2. 밭을 드래그로 갈고 수확하게.
3. 광클 때 고양이가 앞뒤로 떠는 것을 없애기.
4. 고양이끼리 겹치지 않게. 문 앞은 막지 않게.
5. 미니맵과 지역 점프. 걷는 속도는 그대로.
6. 아이템창(핫바)이 길과 탭을 가리지 않게. 방식은 Claude 판단.

## 설계

장르 조사의 원리:
- 탭은 "가서 한다"이고, 탭한 대상은 고정한다.
- 밭 끌기는 첫 칸의 동작으로 고정하고, 지나간 순서로 예약한다. 끌기가 무엇이 될지는 시작 칸이 정한다.
- 새 길은 향하던 칸에서 시작한다.
- 칸 예약은 플레이어가 우선이다.
- 점프는 지역 입구로만 한다.
- 핫바는 모서리에 접어 두고, 스스로 옮기지 않는다.

**1. 바로 열기.**
- 창을 여는 대상은 탭한 프레임에 연다: 주민, 씨앗·가구 가게, 게시판 둘, 책장, 화로, 작업대, 축제 좌판 (`Interactable.OpensOnTap`).
- 고양이는 창 뒤에서 옆 칸까지 걸어와 대상을 본다. 주민은 고양이 쪽으로 돈다.
- 몸으로 하는 것(침대, 출하 상자, 동물, 산물)은 지금처럼 걸어가서 한다.
- 걷기를 남기는 입력 잠금은 창을 여는 흐름에만 쓴다.
- 버린 것:
  - 몸만 돌리기: 다가가는 장면을 잃는다. 잠금 변경이 위험하면 이쪽으로 물러난다.
  - 2칸 이내만 바로 열기: 대부분 여전히 기다린다.

**2. 밭.**
- 자동 동작: 괭이, 물뿌리개, 씨앗을 들었거나 빈손이면 흙 상태로 정한다.
  - 다 자람 → 수확, 맨흙 → 갈기, 갈린 빈 흙 + 씨앗 → 심기, 마른 칸 → 물.
  - 다른 것을 들면 수확만 한다.
- 밭일이 있는 칸에서 시작한 누름은 "밭 끌기"다.
  - 첫 칸의 동작으로 고정하고, 같은 동작이 되는 칸만 지나간 순서로 예약한다.
  - 같은 칸은 한 번만, 씨앗은 든 수까지만 예약한다.
  - 예약 칸에 발자국을 표시하고, 고양이가 차례로 돈다.
  - 새 탭, 걷기, 창, 전환, 가방 가득이면 예약을 비운다.
- 새 순수 클래스는 `FarmWorkQueue` 다.
- 버린 것:
  - 끌기 모드 버튼: 단계가 하나 는다.
  - 칸을 즉시 처리: 고양이가 일하는 장면을 잃는다.

**3. 떨림.**
- 원인: `WalkAlongCellPath` 가 새 길의 첫 점을 언제나 지금 칸의 중심으로 둔다.
- 고치는 법:
  - 걷는 중의 새 길은 지금 선분의 두 끝 칸 가운데 목적지에 가까운 쪽에서 시작한다.
  - 목적지와 할 일이 같으면 길을 바꾸지 않는다.
  - 그 자리 일은 향하던 칸에서 선다. 그 칸이 포털이면 떠난 칸으로 돌아간다.
- 버린 것: 탭 쿨다운. 원인을 가릴 뿐이다.

**4. 겹침.**
- 칸 예약 `CellOccupancy` 를 둔다. 플레이어는 예약을 보지 않는다.
- 주민은 다음 칸이 차 있으면 잠깐 기다리고, 그다음 돌아가고, 그래도 안 되면 지나간다. 교착이 없다.
- 플레이어가 서면 주민·애완동물이 이웃 칸으로 비킨다.
- 포털 칸과 그 이웃, 대상의 정면 칸에는 머물 수 없다. 데이터가 이를 어기면 에셋 테스트가 잡는다.
- 버린 것:
  - 물리 밀어내기: 문 앞에 낀다.
  - 플레이어가 피해 돌기: 길이 막히는 불쾌가 더 크다.

**5. 지도.**
- HUD 의 지도 버튼이 `DayCycle` 의 새 흐름 `Map` 을 연다. 시간이 멈추고 입력이 잠긴다.
- 지역 그림 카드 넷과 길을 보인다. 내 위치, 지역별 주민 얼굴, 잠긴 목장(회색)도 보인다.
- 카드를 탭하면 평소와 같은 전환(페이드, 저장)으로 그 지역 입구에 선다. 시간 비용은 0 이다.
- 버린 것:
  - 늘 떠 있는 미니맵: 화면을 가리고, 지역이 넷뿐이다.
  - 아무 칸으로 점프: 걷기가 무의미해진다.

**6. 핫바.**
- 오른쪽 아래에 지금 든 것 1칸만 둔다. 누르면 6×2 로 펼치고, 고르거나 바깥을 누르면 접는다. 바깥 누름은 월드 탭으로도 처리한다.
- Safe Area 를 맞추고, 안내 글자는 아래 가운데로 옮긴다.
- 지금 핫바는 화면 아래 18% 를 거의 다 덮는다.
- 버린 것:
  - 반투명: 탭을 여전히 먹는다.
  - 자동 숨김: 위치가 바뀌어 헛누름이 난다.

**저장.** 섹션 버전과 모양을 바꾸지 않는다.

## 단계

Unity 는 한 번에 하나다. SA 는 Unity 없이 나란히 한다.

| 단계 | 내용 | 맡음 | 끝났다는 기준 |
|---|---|---|---|
| S0 | 누름 갈래를 순수 클래스로 빼기 (동작 변화 없음), 새 수치를 `GameSettings` 에, 목장 잠금 조건·흐름 잠금 확인 | implementer | 전체 테스트가 수정 없이 통과 |
| S1 | 떨림 | implementer | 0.05초 간격 탭 10번 동안 진행 방향이 뒤집히지 않는다. 포털 예외 |
| S2 | 바로 열기 | implementer | 화면 끝의 가게·주민이 탭한 프레임에 열리고, 고양이가 옆 칸에 도착한다 |
| S3 | 자동 동작과 밭 끌기 | implementer | 한 번 끌어 5칸을 간다. 씨앗 3개로 5칸을 끌면 3칸만 심는다. 밭 밖 끌기는 걷기 |
| SA | 시안: 핫바 3안, 지도 2안, 예약 표시 2안 | implementer | 한 장의 그림과 추천 |
| S4 | 겹침 | implementer | 한 칸에 2초 넘게 겹쳐 서지 않는다. 문·가게 정면에 아무도 머물지 않는다. 플레이어가 없을 때 일과 도착 시각은 그대로 |
| S4b | 일과·자리 데이터의 금지 칸 테스트와 수정 | implementer-light | 에셋 테스트 통과 |
| S5 | 접는 핫바, Safe Area, 대사 창을 아래로 내려 두 고양이가 보이게 (S2 캡처에서 창이 고양이를 덮음) | implementer | 접힌 핫바가 화면 폭의 10% 아래를 가린다. 펼치고 고르기가 탭 2번 |
| S6 | 지도 흐름과 점프 | implementer | 어디서든 탭 2번으로 다른 지역 입구. 연 동안 시계가 멈춘다. 잠긴 목장은 못 간다 |
| S6b | 문구 키와 영어·한국어 | implementer-light | 현지화 테스트 통과 |
| S7 | 수치 조정, 문서, 체크리스트 | implementer | 다섯 가지 검증 |
| S8 | 병합 전: 시뮬레이터와 리뷰어 넷 | Fable | 심각한 지적 0 |

## 끝났다는 기준

1. 요구 여섯이 PlayMode 테스트로 고정돼 있다.
2. 전체 테스트가 통과하고, 바뀐 기존 테스트와 그 이유가 이 파일에 있다.
3. 저장 섹션이 그대로여서 M10b 저장을 그대로 불러온다.
4. 새 수치는 SO 에, 새 문구는 String Table 에 있다.
5. 시뮬레이터에서 하루 한 바퀴를 도는 탭 수가 줄었다. 전후 수를 적는다.
6. 리뷰어의 심각한 지적을 고쳤고, 사용자 체크리스트가 있다.

## 취향 결정

**사용자 결정 (2026-12-14): 1–6 전부 추천안(A).** 시안: 핫바 3안, 지도 2안, 예약 표시 2안 (SA, 기존 캡처에 합성). 7 은 다음 마일스톤에서 묻는다.

1. 핫바: A 오른쪽 아래 1칸 + 6×2 펼침 (추천) / B 아래 손잡이 / C 왼쪽 세로.
2. 지도: A 그림 카드 넷, 전체 창 (추천) / B 구석 미니맵 + 크게.
3. 점프 시간 비용: 0분 (추천) / 10분.
4. 바로 열기 범위: 창을 여는 것만 (추천) / 전부.
5. 창 뒤에서 걸어오기 (추천) / 몸만 돌리기.
6. 예약 표시: 발자국 (추천) / 옅은 테두리.
7. (다음 마일스톤 범위) 괭이·물뿌리개를 가방에서 없애기: 추천은 없앤다.

## 진행 기록

### S0 누름 갈래 나누기 (2026-12-14)

- 한 것:
  - 탭의 갈래 순서를 순수 클래스 `TapRouter` 로 뺐다. `PlayerController` 는 주인들에게 물은 답을 `TapFacts` 비트로 모으고, `TapRouter.Route` 가 `TapIntent` 하나를 고르고, 갈래마다 한다. S2(바로 열기)는 새 갈래를, S3(자동 동작)은 Farm 판정을 여기에만 더한다.
  - 걸어가서 할 일 다섯(밭, 드리우기, 줍기, 꾸미기, 애완동물)의 "닿으면 그 자리에서, 아니면 걸어가서" 를 `RequestUseAt` 하나로 합쳤다. 길 모양은 `TapPathGoal` (Walk, WalkToTarget, Onto, Shore, Beside) 이고 길찾기(길 모양별 길, 대상 옆에서 자르기)는 순수 클래스 `TapPathPlanner` 로 옮겼다 (S1 에서 마무리).
  - 누르고 걷기(`PressHoldTracker`, `HoldWalkTarget`)는 이미 순수 클래스라 그대로 두었다. S3 의 밭 끌기는 누름이 시작될 때 갈래(TapIntent)를 보고 고른다.
- 버린 것:
  - 갈래마다 클래스를 두는 전략 패턴: 갈래가 여덟이고 하는 일이 한두 줄이라 파일만 는다.
  - 주인에게 묻는 인터페이스(`ITapTargets`): 가짜를 만들 일이 순서 시험뿐이라 비트 플래그로 충분하다.
  - 새 수치를 `GameSettings` 에 미리 두기: S0·S1 에는 새 수치가 없다. 쓰는 단계(S3 끌기, S4 기다림)가 더한다.
- 바뀐 테스트: 없음 (새 EditMode `TapRouterTests`). 원본 구조 테스트(`DecorModelRulesTests`, `PetModelRulesTests` 의 PlayerController 원문 검사: 주인 호출 수와 판정 순서)를 지키려고, 주인에게 묻는 곳은 `RequestTapAt` 안에 순서대로, 시키는 곳은 "닿는 자리"(`UseInReach`)와 "도착한 자리"(`OnMoverArrived`) 둘로 남겼다.
- 확인한 구조 (S2·S6 이 쓴다):
  - 목장이 열렸는가: `RanchController.IsOpen` = `QuestController.IsComplete` (의뢰 완수, `QuestProgress` 의 완수 날 ≥ 1). 목장 포털 칸은 프리팹에서 장애물 타일로 닫혀 있고, `RegionEntered` 마다 `IsOpen` 이면 새 지역 인스턴스에서 `Region.OpenPortalTo(목장 id)` 로 치운다. 의뢰를 완수한 그 자리의 지역은 다음에 들어올 때 열린다. S6 지도의 잠금 판정은 `RanchController.IsOpen` 하나로 본다.
  - 흐름 잠금: `DayCycle.TryBeginFlow` 한 곳이 `_isBusy` 와 `_player.enabled = false` 를 걸고 `RunFlow` 의 `finally` 한 곳이 푼다. 다른 흐름이나 지역 전환 중이면 요청을 버린다 (줄 세우지 않는다). 흐름은 `Flow` 열거 열셋. 대상(가게, 주민, 게시판…)의 `Interact()` 는 버스로 요청을 내고 `DayCycle` 이 받아 흐름을 연다.
  - `PlayerController.OnDisable` 은 탭 버퍼·누름·기다리던 대상과 일을 지우고 `_mover.Stop()` 하고 낚시를 거둔다. 그래서 S2 의 "창 뒤에서 걸어오기"는 `enabled = false` 잠금을 그대로 쓰면 걷기가 끊긴다. 입력만 막고 걷기는 남기는 잠금이 따로 필요하다 (설계 1 의 "걷기를 남기는 입력 잠금").

### S1 광클 떨림 (2026-12-14)

- 원인 확인: 고친 것을 빼고 새 PlayMode 테스트를 돌리면 넷째 탭에서 고양이가 한 프레임에 0.066 칸 뒤로 걷는다 (걷던 길의 첫 점을 언제나 지금 칸 중심으로 두었다).
- 한 것:
  - `CatMover.TryGetSegment` 가 지금 걷는 선분의 시작(마지막으로 지난 경유지, 없으면 길을 받은 위치)과 끝을 준다.
  - `TapPathPlanner.TryPlan`: 걷는 중의 새 길은 향하는 칸과 떠난 칸 두 곳에서 길을 찾아, 칸 수가 적은 쪽에서 시작한다. 같으면 향하는 칸이다 (돌아서지 않는다). 서 있으면 지금처럼 선 칸에서 시작한다. 길 모양(Walk, WalkToTarget, Onto, Shore, Beside)마다 같은 규칙이다.
  - 찾은 길의 마지막 칸과 할 일(종류, 칸, 대상)이 지금 걷는 길과 같으면 길을 다시 놓지 않는다.
  - 그 자리에서 하는 일(닿는 밭일·드리우기·줍기·꾸미기·애완동물, 제자리 먹기)은 `Stop()` 대신 향하던 칸까지 가서 선다 (`StopAtNextWaypoint`, 누르고 걷기를 뗄 때와 같다). 향하던 칸이 포털이면 떠난 칸으로 돌아가 서고, 둘 다 포털이면 그 자리에 선다. 이미 향하던 점 위면(길을 막 받았을 때, 시계가 멈췄을 때) 바로 선다.
  - 누르고 걷기(`WalkToward`)는 원래 향하는 칸에서 이었으므로 그대로다.
- 버린 것:
  - 칸 수 대신 남은 선분 길이까지 더한 실제 거리 비교: 같은 칸 수일 때 고양이가 선분의 뒤쪽 절반에 있으면 돌아서게 되어 떨림이 다시 생긴다.
  - 향하는 칸에서만 시작 (`WalkToward` 와 똑같이): 뒤를 탭해도 앞 칸까지 갔다가 돌아와 굼뜨다.
  - 탭 쿨다운: 설계에서 이미 버렸다 (원인을 가린다).
- 남은 것: 길을 받은 순간의 위치가 칸 사이면 다음 탭의 "떠난 칸" 은 그 위치가 속한 칸이다. 그 칸이 향하는 칸과 같으면 후보가 하나뿐이라 돌아서지 않을 뿐 떨지는 않는다.
- 새 테스트: EditMode `TapPathPlannerTests` (시작 칸 고르기 7), PlayMode `TapWalkTests` (0.05초 간격 탭 10번 동안 뒤로 걷지 않는다, 걷다가 먹으면 향하던 칸에 선다, 문 칸으로 가다가 먹으면 떠난 칸에 서고 지역이 그대로다).
- 바뀐 기존 테스트: `MealTests.TapSelf_WhileWalking_StopsAndEats` — 먹은 직후 `IsMoving == false` 를 단언하던 줄을 "향하던 칸에서 설 때까지 기다린다" 로 바꿨다. 칸 사이에 서던 옛 동작을 고정하던 단언이라 설계 3 이 바꾼 동작이다. 먹은 것, 길이 되살아나지 않는 것, 끝까지 가지 않는 것의 단언은 그대로다. `FarmingTests`·`PetTapTests` 의 "걷는 중의 닿는 탭은 멈춘다" 는 길을 막 받은 순간(시계 정지 포함)이라 고치지 않고 통과한다.

### S2 바로 열기 (2026-12-14)

- 한 것:
  - `Interactable.OpensOnTap` (기본 false). 주민, 씨앗·가구 가게, 게시판 둘, 책장, 화로, 작업대, 축제 좌판이 저마다 true 로 덮는다. 침대·출하 상자·동물·동물 산물은 그대로다.
  - `TapFacts.OpensOnTap` 과 `TapIntent.Open`. `TapRouter` 에서는 애완동물 다음, 평소의 이동 앞이다 (평소의 이동이 대상으로 걸어가던 자리라 앞 갈래의 순서는 그대로다).
  - `PlayerController` 의 Open 갈래는 먼저 대상 옆 칸으로 걷기 시작하고(`WalkToTarget` 길, S1 의 시작 칸 규칙), 그다음 같은 호출 안에서 `Interact()` 를 부른다. 길 끝이 포털이면 그 길은 버리고 그 자리 일처럼 선다(`StopForAction`: 향하던 칸이 문이면 떠난 칸으로 돌아간다). 갈 길이 없거나 이미 닿으면 몸만 돌린다.
  - 고양이는 길 끝에 닿은 순간 대상을 본다 (`CatMover.FaceOnArrival`). 서 있으면 바로 본다. 주민은 `Interactable.TurnToward` 로 탭한 순간 고양이 쪽으로 돌고, 대화 동안 서 있으므로 그대로 본다.
  - 잠금은 여전히 `DayCycle.TryBeginFlow` 한 곳이다. 끄기 전에 `PlayerController.PrepareLock(keepsWalk)` 로 이 잠금이 걷기를 남기는지 알린다. 잠·그동안·건너뛰기·설정은 멈추고(`StopsWalk`), 창을 여는 흐름은 남긴다. 다만 남기는 것은 Open 갈래가 놓은 길(`_isWalkingToOpen`, 포털에서 끝나지 않는다)뿐이다. 다른 길을 걷던 중에 창 요청이 오면 지금처럼 멈춘다.
- 버린 것:
  - `enabled` 대신 입력만 막는 새 잠금 상태: 입력 잠금이 `Player.enabled == false` 라는 뜻을 기존 테스트 수십 개와 원문 구조 테스트(`_player.enabled = false` 한 곳)가 고정한다. 끄기는 그대로 두고 끌 때의 걷기만 고른다.
  - 길 끝의 포털 칸만 잘라 한 칸 앞에 서기: 잘린 끝이 대상에 닿지 않을 수 있다. 그 자리 일과 같은 규칙(떠난 칸으로 돌아감)이 예측하기 쉽다.
  - 대상별 직렬화 필드: 대상 종류마다 정해진 성질이라 코드의 덮어쓰기가 데이터 실수를 막는다.
- 새 수치: 없음 (GameSettings 그대로).
- 새 테스트: EditMode `TapRouterTests` 3 (+ 우선순위 단언 둘), PlayMode `OpenOnTapTests` 8 (멀리 있는 씨앗 가게·주민이 탭한 그 프레임에 열리고 창 뒤에서 옆 칸에 도착해 서로 본다, 화로, 침대·출하 상자는 그대로 걸어가서, 문 칸으로 걷다가 문 옆 주민을 탭해도 지역이 바뀌지 않는다, 잠은 걷기를 멈춘다, 다른 길을 걷던 중의 창 요청은 걷기를 멈춘다), 캡처 `ResidentCaptureTests.Capture_DialogueAfterWalkingBeside_SavesWhenRequested` (`m10c-dialogue-beside.png`).
- 바뀐 기존 테스트 (모두 "창은 도착한 순간에 뜬다" 를 고정하던 것. 설계 1 이 바꾼 동작이다):
  - "닿기 전에 창이 떴다" 단언을 "탭한 프레임에 창이 뜬다" 로 뒤집음: `AlmanacBookshelfTests.Bookshelf_Tap_WalksAndOpensAlmanac`, `DecorCraftTests.CraftAtHome_ThenPlace_EndToEnd`, `KitchenTests.TapStove_FromDoor_WalksNextToItAndOpens`, `QuestBoardTests.TapBoard_FromStart_WalksNextToItAndOpens`, `WorkBoardTests.Board_TappedFromDoor_WalksToFrontAndOpens`.
  - 창이 뜬 뒤 칸을 보기 전에 "창 뒤에서 도착할 때까지" 기다림을 더함 (선 칸의 단언은 그대로): 위 다섯과 `AlmanacBookshelfTests` 의 나머지 둘, `DecorPlaceTests.PiecesAroundFacilities_StoveStillOpensFromTheDoor`, `DecorTouchTests` 의 작업대·진열대, `DecorWorldTests.ExpandedHome_Facilities_WorkAtTheSameCells`, `FestivalBoothTests` 셋, `FestivalTouchTests` 둘, `KitchenTouchTests.Finger_OnStoveCell_WalksAndOpensKitchen`, `WorkTouchTests.Finger_OnBoardCell_WalksAndOpensWindow`, `ResidentTalkTests.TapResident_FromAfar_WalksToFirstCellInReachThenTalks`, `ResidentGiftTests.TapResident_HoldingProduce_WalksThenGifts`, `ResidentInputTests.Click_OnResident_WalksIntoReachAndOpensDialogue`, `EconomyInputTests.Click_OnShopStall_WalksNextToStallAndOpensShop`, `HoldWalkInputTests.Tap_QuickOnSeedShop_StillOpensShop` (이것은 옆 칸 도착 단언도 더함).
  - `ResidentGiftTests.TapResident_SelectionChangedWhileWalking_UsesSelectionOnArrival` → `..._UsesSelectionAtTap`: 대화가 탭한 프레임에 정해지므로 걷는 사이에 고른 것은 선물이 되지 않는다.
  - 지움: `ResidentTalkTests.TapResident_ResidentGoneOnArrival_DoesNotTalk`. "도착한 순간 주민이 떠났으면 말하지 않는다" 는 대화가 탭한 프레임에 일어나 더는 생기지 않는다.
  - `ShopTests` 의 `RequestMoveTo` 로 좌판에 가는 테스트는 그대로다. `RequestMoveTo` 는 탭이 아니라 "걸어가서 실행" 의 API 로 남았다.
- 본 캡처: `m10c-dialogue-beside.png` 에서 고양이가 Mochi 오른쪽 옆 칸에 서 있다. 다만 대사 창이 화면 가운데를 덮어 두 고양이는 귀 끝만 보인다 (카메라가 고양이를 가운데에 둔다). "다가가는 장면" 이 거의 가려진다. S7 이나 리뷰에서 창 위치나 카메라 치우침을 볼 일로 남긴다.

### S3 밭: 자동 동작과 밭 끌기 (2026-12-14)

- 한 것:
  - 자동 동작 (`FarmField.GetAction`): 빈손·괭이·물뿌리개·씨앗(`FarmField.IsFarmHand`)이면 흙 상태로 정한다. 다 자람 → 수확, 맨흙 → 갈기, 갈린 빈 흙 → 씨앗을 들었을 때만 심기, 심었고 마른 칸 → 물, 나머지는 없음(걷기). 다른 것(수확물·낚싯대·가구)을 들면 수확만. 요리 먹기의 우선순위(`TapRouter`)는 그대로다. 표는 `FarmFieldTests.GetAction_PlotStateAndHeldItem_FollowsDecisionTable` 30줄.
  - 밭 끌기: 탭이 Farm 갈래였고 닿는 자리의 일이 실패하지 않았으면 그 누름이 밭 끌기다 (`BeginPress`). 그 밖의 누름(줍기·애완동물·꾸미기·낚시·Open·평소의 이동)은 S0 그대로다.
    - 새 순수 클래스 `FarmDragQueue` (할당 없음): 첫 칸의 동작으로 고정, 같은 동작이 되는 칸만 지나간 순서로, 같은 칸 한 번(이미 한 칸 포함), 첫 칸을 넣어 `GameSettings.FarmDragMaxCells`(24)까지. 심기는 탭 직전에 든 씨앗 수로 상한을 줄인다.
    - 손가락은 탭의 흔들림(`HoldWalkSlop`)을 넘어 끌린 뒤, 실제로 움직인 프레임에만 지난 칸에서 지금 칸까지 지나간 칸을 한 칸씩 더한다 (빠른 끌기에서 칸을 빠뜨리지 않는다). 손가락이 가만히 있고 카메라만 움직이면 기준 칸만 옮긴다. UI 위면 더하지 않는다.
    - 고양이는 남은 예약을 차례로: 닿으면 그 자리에서, 아니면 닿는 칸까지 걸어가서 한다. 칸 사이에 `GameSettings.FarmTaskSeconds`(0.2초) 쉰다. 그 칸의 동작이 바뀌었으면(이미 했거나 다른 일이 됨) 건너뛴다. 손을 떼도 끝까지 한다.
    - 새 탭, 누르고 걷기, 잠금(창·잠), 지역 전환, 일이 실패(가방 가득, 철 지난 씨앗)하면 예약을 비운다.
  - 발자국 (`FarmQueueMarks`): 남은 예약 칸마다 크림색 발바닥, 끈 방향을 보고, 다음 차례(걸어가는 칸)가 진하다 (0.92 / 0.6). 걸어가는 칸의 발자국은 그 칸의 일을 할 때 사라진다. 그림 `SPR_FarmMark_Paw.png` (64px, 100 PPU, 흰색을 렌더러 색으로 물들임)는 빌더(`PlaceholderFarmMarks`)가 코드로 그리고, Game 씬 Farming 아래 `FarmMarks` 에 본 하나를 두어 Awake 에서 상한만큼 복제한다. 같은 그림·재질이라 한 번에 그려진다. 정렬 순서 5 (꾸미기 4 위, 고양이 9 아래).
- 명세와 다르게 한 것:
  - 클래스 이름 `FarmWorkQueue` → `FarmDragQueue`. `WorkModelRulesTests.OtherOwners_Sources_DoNotKnowWork` 가 `PlayerController.cs` 에 "Work" 글자를 금한다 (일꾼 경계). 규칙을 풀지 않고 이름을 바꿨다. 같은 까닭으로 수치 이름도 `FarmTaskSeconds`.
  - 시작 칸으로 되돌아가 떼면 전체 취소: 하지 않았다 (선택 사항). 되돌아간 손가락은 이미 받은 칸이라 아무것도 더하지 않을 뿐이다.
  - 칸 사이의 쉼(0.2초)을 더했다: 닿는 칸 여럿이 한 프레임씩 연달아 끝나면 "고양이가 일하는 장면" 이 사라진다 (설계 2 의 버린 것: 칸을 즉시 처리).
- 버린 것:
  - Region 의 새 타일맵 층에 발자국 그리기: 지역 프리팹 다섯을 다시 만들고 칸마다 회전·알파를 타일 행렬로 다뤄야 한다. 풀 24 개의 스프라이트가 더 작은 변경이다.
  - 예약 표시를 플레이어 자식에 두기: 고양이와 함께 움직인다.
  - 빈 갈린 흙에 물뿌리개로 물 주기를 남기기: 명세의 표와 다르고, 심은 뒤 주는 물과 결과가 같다 (물 표시는 심어도 남는다).
- 새 수치 (`SO_GameSettings_Main`, 빌더 `PlaceholderFarming`): `FarmDragMaxCells` 24 (흙이 가장 많은 Farm 18칸을 한 번에), `FarmTaskSeconds` 0.2.
- 새 테스트: EditMode `FarmDragQueueTests` 13 (할당 없음 포함), `FarmFieldTests` 판정표에 10줄 (20 → 30). PlayMode `FarmTouchTests` 8: 한 번 끌어 5칸 갈기(손 떼도 끝까지, 다 하면 발자국이 사라짐), 씨앗 3개로 5칸 끌면 앞 3칸만, 중간에 가방이 차면 예약과 발자국이 빔, 밭 밖에서 시작한 끌기는 걷기, 첫 동작 고정(갈린 빈 흙·심은 칸은 건너뜀), 핫바 위의 손가락은 더하지 않음, 새 탭이 예약을 비움, 캡처 `m10c-farm-drag-marks.png`.
- 바뀐 기존 테스트 (모두 설계 2 의 자동 동작이 바꾼 동작이다):
  - `FarmingTests.RequestTapAt_WateringCanOnTilledEmptySoil_Waters` → `..._HasNothingToDo`: 갈린 빈 흙에는 씨앗일 때만 일이 있다.
  - `FarmingTests.RequestTapAt_NothingToDoOnSoil_WalksOntoCell`: 빈손은 이제 맨흙을 간다. "할 일 없는 흙" 을 낚싯대를 든 것으로 만든다.
  - `FarmingTests.RequestTapAt_SelectionClearedBeforeArrival_DoesNothing` → `..._SelectionChangedToRodBeforeArrival_DoesNothing`: 같은 까닭 (선택을 풀면 빈손이라 간다).
  - `SeasonPlantingTests.TapUntilledSoil_OutOfSeasonSeed_HasNothingToDo` → `..._TillsInsteadOfPlanting`: 씨앗을 들고 누른 맨흙은 갈기다.
  - `FarmFieldTests` 판정표: 맨흙+빈손/씨앗/물뿌리개 → 갈기, 갈린 빈 흙+물뿌리개 → 없음, 심은 칸+빈손/씨앗 → 물.
- 본 캡처 `m10c-farm-drag-marks.png`: 고양이 (4, 9), 첫 칸 (5, 10) 이 갈렸고, 아랫줄 셋은 오른쪽을, 꺾은 칸은 위를, 돌아온 칸은 왼쪽을 보는 발자국이다. 다음 칸이 더 밝다. 흙 위에서 잘 보이고 길의 발자국 장식보다 옅다.
- 남은 것: 밭 끌기 중 첫 칸으로 걸어가는 동안(닿지 않는 첫 칸)도 예약은 기다린다. 끌기의 첫 칸 자체에는 발자국이 없다 (탭이 맡는다).

### S4 겹침 (2026-12-14)

- 한 것:
  - 순수 클래스 `CellOccupancy` (지금 지역의 칸 예약): 걷는 것마다 번호를 받고 선 칸·향하는 칸 두 칸을 적는다. `WorldController.Occupancy` 가 갖고 지역을 띄울 때 칸만 비운다. 걷는 것이 열 남짓이라 칸 표 없이 번호를 훑는다 (번호를 받을 때만 할당).
  - 순수 클래스 `NoStayCells` (머물기 금지 칸): 포털 칸과 여덟 이웃, 프리팹 대상의 정면 (바로 아래 칸이 걸을 수 있으면 그 칸, 아니면 걸을 수 있는 위·왼쪽·오른쪽). `Region.NoStayCells` 가 걸을 수 있는 칸 격자를 처음 만들 때 지형으로 한 번 칠한다.
  - `GridPathfinder.TryFindPath<TBlocked>`: 막힌 칸 덧씌우기 (`IBlockedCells`, 구조체 `OccupiedCells`). 시작·목적지는 막지 않는다. 제네릭 구조체라 박싱·할당이 없다. 옛 `TryFindPath` 는 빈 덧씌우기로 같은 코드를 탄다.
  - `CatMover`: 선분을 시작하기 전에 묻는 문 `ICellGate` (`SetGate`), 막히면 그 경유지에 서는 `IsHeld`, 한 번 묻지 않고 지나가는 `PassNextGate`, 길 명령의 번호 `CommandCount`, 길의 끝 `TryGetDestination`. 문이 늘 허락하면 걷는 시간·길이 그대로다 (막힌 분기만 남은 걸음을 버린다). 기다리는 주민은 `CatStateDriver` 가 Idle 로 그린다.
  - 새 MonoBehaviour `CellTraffic` (Game 씬 World, 빌더가 조립): 플레이어와 주민의 칸을 예약에 적고 주민 `CatMover` 의 문이 된다.
    - 다음 칸이 남의 칸이면 서서 `GameSettings.CellWaitSeconds`(0.6초) 기다린다 → 찬 칸을 피해 다시 찾고 (첫 칸이 비었을 때만) → 없으면 지나간다. 갈 자리 자체에 누가 서 있으면, 지금 칸이 머물 수 있으면 거기 서서(비켜 선 것으로 보고) 자리가 비면 돌아가고, 아니면 지나간다. 교착이 없다.
    - 플레이어가 주민의 칸에 서 있거나 그 칸이 플레이어의 도착 칸이면 주민은 빈 이웃 칸(걸을 수 있고, 금지 칸이 아니고, 남의 칸이 아니고, 대각선은 두 모서리가 열림, 가로·세로 먼저)으로 비키고, 플레이어가 떠나고 제자리가 비면 돌아온다. 지나가기만 하면 비키지 않는다. 대화 중(`CatMover` 꺼짐)인 주민은 그대로다.
    - 길을 정하는 주인(`ResidentController`)이 새 길을 주거나 놓으면 (`CommandCount` 가 바뀜) 그 끝이 새 제자리다.
  - `PetController` (애완동물): 켜진 것마다 칸 예약에 적는다 (야생·집은 서는 칸, 함께 다니는 것은 선 칸과 쉴 칸).
    - 야생·집의 것은 플레이어가 그 칸에 서거나 그 칸으로 가면 빈 이웃 칸으로 비켰다가 (`StepToward`, 따라가는 속도), 떠나면 제자리로 돌아온다. 탭 판정(`FindPetAt`, `TryGetCell`)은 지금 서는 칸을 본다.
    - 함께 다니는 것은 플레이어가 멈췄는데 쉴 칸이 금지 칸이거나 남(주민, 다른 동물)의 칸이면 고양이 옆의 다른 빈 칸에서 쉰다. 걷는 동안은 지나갈 뿐이라 그대로 따른다.
    - `PlaceCompanion` 의 이웃 고르기와 `IsFreeHomeCell`(집 친구 자리)이 금지 칸과 주민의 칸을 피한다. 플레이어의 칸은 이미 따로 보고, 애완동물끼리는 `FindPetAt` 이 본다. 그래서 예약은 `IsTakenByOthers` 로 제 번호들과 플레이어 번호(`WorldController.PlayerOccupant`, 예약의 0번)를 빼고 본다. 처음에는 다 보았더니 같은 프레임에 옮긴 자기 무리의 옛 예약과 플레이어의 옛 칸이 남아 엉뚱한 칸을 골랐다 (기존 테스트 5개가 실패).
  - 플레이어(`PlayerController`)는 바꾸지 않았다. 예약을 보지 않고 길을 찾는다.
- 명세와 다르게 한 것:
  - 주민의 프레임마다의 일을 `ResidentController` 가 아니라 새 `CellTraffic` 에 두었다. `ResidentModelRulesTests.ResidentScripts_Source_HaveNoPerFrameMessages` 가 `Resident.cs`·`ResidentController.cs` 에 `Update` 를 금한다. 규칙을 풀지 않았다. `CellTraffic` 은 주민을 모르고 `CatMover[]` 만 안다. 다만 "주민은 버스의 두 이벤트로만 움직인다" 는 뜻은 이제 "길은 두 이벤트로만 정하고, 겹침만 `CellTraffic` 이 고친다" 가 된다.
  - `IsRestable` 은 걸을 수 있는가만 그대로 본다 (막히면 고양이 옆에 다시 놓는다). 금지 칸을 거기 넣으면 문을 지날 때마다 따라오던 것이 순간 이동한다. 금지 칸은 플레이어가 멈췄을 때만 피한다 (`IsGoodRest`). "지나가는 것은 된다" 와 같다.
  - 정면 칸은 "바로 아래, 없으면 위·옆" 으로 정했다 (기존 테스트들이 `_boardFront`·`_stoveFront` 를 대상 바로 아래로 쓴다).
- 버린 것:
  - 칸마다의 점유 수 표: 걷는 것이 열 남짓이라 번호를 훑는 쪽이 지역 크기와 무관하고 단순하다.
  - 주민에게 처음부터 남의 칸을 피한 길을 주기: `ResidentController` 가 예약 번호를 알아야 한다. 막히는 일이 드물어 기다림·다시 찾기로 충분하다.
  - 바로 지나가기(기다림 없음): 마주 오는 둘이 서로 스쳐 겹친다.
  - 주민마다의 `MonoBehaviour`: 씬의 주민 조립을 바꾼다. 한 곳에서 도는 쪽이 플레이어의 칸을 한 번만 읽는다.
- 새 수치 (`SO_GameSettings_Main`, 빌더 `PlaceholderFarming`): `CellWaitSeconds` 0.6 (주민 속도 2 로 한 칸 0.5초를 비켜 지나갈 만큼).
- 할당: `CellTraffic.Update`, `PetController.LateUpdate` 의 새 일, `CatMover.Update` 의 문은 할당이 없다 (버퍼 재사용, 구조체 제네릭). EditMode 로 `CellOccupancy`, 덧씌운 길찾기의 무할당을 단언한다.
- 새 테스트: EditMode `CellOccupancyTests` 11, `NoStayCellsTests` 6, `GridPathfinderTests` 4 (돌아가기, 제 칸·목적지는 막지 않음, 좁은 길은 없음, 무할당). PlayMode `CellTrafficTests` 7: 좁은 길의 플레이어 앞에서 주민이 기다렸다 지나가고 한 칸에 2초 넘게 겹치지 않음, 열린 길에서는 돌아가 한 번도 겹치지 않음, 플레이어가 주민 칸에 서면 금지 칸이 아닌 이웃으로 비켰다 돌아옴(캡처 `m10c-traffic-beside-resident.png`), 지나가기만 하면 주민이 그대로이고 플레이어가 막히지 않음, 야생 참새가 비켰다 돌아옴, 따라오는 참새가 주민의 칸에서 쉬지 않음, 포털 옆에서 쉬지 않음.
- 바뀐 기존 테스트 (모두 "동반·집 친구가 문과 그 이웃에 선다", "둘이 한 칸에 선다" 를 고정하던 것. S4 가 바꾸라고 한 동작이다):
  - `PetFollowTests.Follow_ThroughTheDoorBothWays_ArrivesBesideTheCatNotOnTheDoor`: 집 앞 (22, 2) 의 서쪽 (21, 2), 문 안 (4, 1) 의 서쪽 (3, 1) 은 문의 이웃이다. 동반은 집 앞의 남쪽 (22, 1), 문 안의 북쪽 (4, 2) 에 놓인다. 문 위가 아니라는 단언은 그대로다.
  - `PetFollowTests.Follow_RestingOnAPortalCell_TheTapStillUsesThePortal`: 고양이가 문을 밟고 물러나도 동반은 문 위에서 쉬지 않고 (22, 1) 에서 쉰다. 문의 탭이 문으로 가는 단언은 그대로다 (동반이 문을 지나는 중의 탭 우선은 `Pets.CanUseAt` 단언으로 남는다).
  - `PetFollowTests.Follow_InTheRanch_IsPlacedBesideTheCatAndFollows`: 고양이가 스폰에서 동쪽으로 한 칸 옮긴 뒤 동반은 떠난 칸(스폰, 포털의 이웃) 대신 고양이의 동쪽 (3, 7) 에서 쉰다.
  - `PetChooseTests.Befriend_WithACompanion_TheNewFriendGoesHome`, `Choose_OutAndBackIn_CompanionFollowsAndTheOtherWaitsAtHome`: 위와 같은 문 곁 자리 (4, 2)·(22, 1).
  - `PetChooseTests.Feed_CompanionStandingOnAHomeFriend_FeedsTheHomeFriend` → `Feed_CompanionStoppedOnAHomeFriendsSpot_RestsBesideAndTheTapFeedsTheHomeFriend`: 동반이 집 친구와 한 칸에 서는 것을 전제로 겹친 탭이 집 친구에게 가는지 보던 시험이다. 이제 겹치지 않으므로 "집 친구가 고양이에게 비켰다 돌아오고, 동반은 그 칸에 서지 않으며, 그 칸의 탭은 집 친구를 먹인다" 를 본다. 겹친 탭의 우선(`FindPetAt` 이 동반이 아닌 쪽을 먼저)은 코드에 남았지만 이 시험으로는 더 닿지 않는다.
  - `PetHomeTests.Home_AllSpotsCovered_FallsBackToFreeFloor`: 후보가 다 찼을 때의 대신 자리가 (3, 1)·(5, 1)·(3, 2) 에서 (3, 2)·(4, 2)·(5, 2) 로. 문 안 줄의 (3, 1)·(5, 1) 은 문의 이웃이다.
- 검증: EditMode 1753/1753 (건너뜀 0, 캡처 폴더 줌), PlayMode 1548/1548 (건너뜀 0, 684초, 종료 0, 실제 저장 폴더 그대로). 빌더 두 번이 같은 에셋 (fileID 를 뺀 비교), Boot·Title 은 fileID 만 바뀌어 되돌렸고 Game 은 `CellTraffic` 하나가 더해졌다.
- 본 캡처 `m10c-traffic-beside-resident.png`: 고양이가 Mochi 의 아침 칸 (8, 16) 에 서고, 왼쪽·오른쪽을 금지 칸으로 칠해 두었더니 Mochi 가 바로 아래 칸으로 비켜 둘이 위아래로 붙어 서 있다. 겹치지 않는다.
- 남은 것:
  - 주민이 집 안 자리(밤)로 가다가 그 자리에 선 플레이어 때문에 앞 칸에 선 채로 다시 플레이어에게 밀려 비키면, 비킨 칸에 닿는 순간 집에 들어간다 (Resident 의 `_hideOnArrival` 이 남아 있다). 드물고 해가 없다.
  - 참새·수달이 나오는 날에 주민의 길이 그 칸을 지나면 0.6초 기다렸다 돌아간다. 그날의 도착이 조금 늦다 (플레이어가 없을 때 도착 시각이 같다는 기준은 동물이 없는 날의 것이다).
  - 목장의 동물(`Animal`)은 예약에 적지 않았다 (움직이지 않고, 주민이 목장에 오지 않는다).

### S4b 머물기 금지 칸의 데이터 검사 (2026-12-14)

- 새 EditMode `NoStayAssetTests` 4: 지역마다 포털 칸이 금지 칸이다 (빈 표로 통과하지 않게), 주민의 일과 칸, 애완동물의 야생 칸, 집 친구 자리(처음 집과 넓힌 집 둘 다)가 금지 칸이 아니다.
- 결과: 지금 데이터는 모두 통과했다. 빌더의 표(`PlaceholderResidents`, `PlaceholderPets`)는 고치지 않았다 (빌더가 이미 포털·스폰·시설에서 떨어뜨려 둔다).
- S4 와 함께 맡았다 (같은 Unity 를 쓰는 짧은 일이라 나누지 않았다).

### S5 접는 핫바, Safe Area, 대사 창 아래로 (2026-12-14)

- 한 것:
  - 접는 핫바 (사용자 결정 A). `UI_Hud/Hotbar` 는 그림 없는 뿌리로 화면 오른쪽 아래 구석에 붙는다. `Toggle` (지금 든 것 한 칸 120 + 꺾쇠, 투명한 판이 둘을 함께 덮는 버튼)과 그 위의 `Panel` (6 × 2 칸, 784 × 272, 오른변이 Toggle 과 같다)이다. 칸 0–5 가 윗줄이다.
    - Toggle 을 누르면 펼치고 다시 누르면 접는다. 칸을 누르면 `HotbarSlotTapped` 를 내고 접는다 (계약 그대로). 언제나 접힌 채 시작하고 저장하지 않는다.
    - 바깥 누름: `HotbarHud` 가 플레이어의 탭 액션(`Gameplay/Tap`)의 사본(`InputAction.Clone`)을 듣는다. 펼친 동안 판과 Toggle 밖의 누름이면 접는다. 막지 않으므로 그 누름은 월드의 탭(또는 그 자리의 다른 UI)으로 그대로 처리된다. 다른 손가락이 아직 칸을 누르고 있으면 접지 않는다 (두 엄지).
    - 접힌 칸은 고른 칸을 비춘다 (그림, 수량 글자, 고른 테). 든 것이 없으면 빈 칸이다.
    - 꺾쇠는 UI 키트의 새 조각 `SPR_UI_Chevron` (44 × 26, 굵기는 고른 테와 같다). 펼치면 180° 돈다.
  - Safe Area: 새 `SafeAreaFitter` 가 `UI_Hud` 와 `UI_TitleScreen` 의 루트 캔버스에 붙는다. 빌더가 대상을 고른다: 화면 전체를 덮는 것(앵커 0..1: Blocker, 페이더, 화면 전체 버튼, 날씨 무늬)은 그대로 두고 그 안을 보며, 그 밖의 것(가장자리 HUD, 창의 판과 그림자)을 옮긴다. 옮기는 양은 "Safe Area 크기의 부모 아래에 둔 것과 같은 자리"다 (앵커 0 은 왼쪽 여백만큼, 1 은 오른쪽 여백만큼, 가운데는 차의 반). `Start` 와 `OnRectTransformDimensionsChange` 에서만 맞춘다.
  - 안내는 화면 아래 가운데 (아래 여백 24, 560 × 72).
  - 대사 창은 안내 바로 위(아랫변 112)로 내리고 폭을 1400 → 1320 으로 줄였다 (가장 좁은 4:3 캔버스 폭 1663 에서 접힌 칸과 겹치지 않는 값). 본문 1300 → 1240, 이름은 창 안쪽으로 40 당김. 카메라는 그대로다.
  - 가운데 창들(가게, 게시판, 요리, 일꾼, 가구, 도감, 축제, 설정)의 바닥은 `WindowFloor` 280 으로 그대로 둔다 (전의 "핫바 + 안내의 윗변" 값). 창의 자리는 이 단계의 범위 밖이다.
  - 카메라 아래 여백은 두지 않았다: 캡처에서 접힌 칸은 화면 오른쪽 아래 한 칸쯤만 가리고, 그 자리는 지역마다 숲 가장자리나 집 밖의 검은 곳이다. 탭해야 하는 칸이 UI 밑이 아닌지 보는 기존 테스트(목장, 채집, 집)가 모두 통과한다.
- 버린 것:
  - 화면 전체의 투명한 막으로 바깥 누름 받기: 그 누름을 먹어 월드의 탭이 되지 않는다.
  - 플레이어가 버스로 "월드를 눌렀다" 를 내고 핫바가 듣기: 다른 UI(톱니 등)를 누른 경우를 못 본다. 핫바가 같은 바인딩의 사본을 듣는 쪽이 UI 안에서 끝난다.
  - 플레이어의 액션을 그대로 함께 쓰기: 플레이어가 잠금 때 끄면(`enabled = false`) 핫바도 듣지 못하고, 핫바가 꺼질 때 플레이어의 액션을 끈다.
  - HUD 를 Safe Area 크기의 자식 아래로 옮기기: 테스트 수십 곳이 `UI_Hud/<이름>` 경로와 형제 순서를 고정한다. 요소별로 옮기는 쪽이 같은 결과를 낸다.
  - 대사 창을 좌우로 늘이기(앵커 0..1): 좁은 화면에서 본문이 좁아져 넘침 테스트가 화면에 따라 달라진다.
- 새 수치: 없음 (UI 배치 값은 빌더 상수 `PlaceholderScenes` 와 `UiKit`).
- 할당: `Update` 계열을 고치지 않았다. 새 코드는 입력 콜백(`OnPressPerformed`, 누를 때만)과 `OnRectTransformDimensionsChange` 뿐이고 둘 다 할당하지 않는다 (배열은 `Awake` 에서 만든다).
- 새 테스트:
  - PlayMode `HotbarLayoutTests` 다시 씀 8: 접힌 채 오른쪽 아래, 접혀 있으면 탭을 받는 것이 Toggle 하나이고 그 폭이 화면 폭의 10% 아래, 펼친 판의 6 × 2 칸이 Toggle 위에 겹치지 않음, 노치 기기(좌우 47/844, 아래 21/390)의 Safe Area 를 넣으면 Toggle·판·안내·시계·대사 창이 그 안이고 페이더는 화면 끝까지, 수량 두 자리(접힌 칸 포함), 탭을 받는 것은 Toggle·판·칸뿐, 안내가 아래 가운데에서 접힌 칸·펼친 판과 겹치지 않고 탭을 가리지 않음, 그리는 순서.
  - PlayMode `HotbarFoldTests` 7 (가상 마우스): Toggle → 칸의 탭 2번으로 고르고 접힘, Toggle 두 번은 접기만, 펼친 채 바깥(풀밭)을 누르면 접히며 걷기 시작, 펼친 채 흙을 누르면 접히며 갊, 판의 틈은 접히지 않고 월드로 새지 않음, 접힌 칸이 고른 칸의 그림과 수량을 따름, 펼친 채 저장하고 다시 불러도 접힘.
  - PlayMode `ResidentLayoutTests` +2: Mochi 옆 칸에서 말을 걸면 두 고양이의 그림(렌더러 상자를 화면 좌표로)이 창의 윗변보다 위, 창의 오른변이 접힌 칸의 왼변보다 왼쪽.
  - 캡처 `HotbarCaptureTests` 2 (영어·한국어): `m10c-{en,ko}-hotbar-collapsed.png`, `-hotbar-expanded.png`, `-dialogue-beside.png`.
- 바뀐 기존 테스트 (모두 "핫바의 열두 칸이 늘 화면 아래에 보인다" 를 전제로 하던 것. 설계 6 이 바꾼 동작이다):
  - 칸을 누르기 전에 먼저 펼침 (`SceneTestBase.ExpandHotbar`, 지역 도우미 `FindSlot` → `ExpandedSlot`): `FarmInputTests` 넷 (`Click_OnHotbarSlot_…`, `Click_OnHotbarGap_…`, `Click_OnSoilAfterTouchOnHotbar_…`, `Click_OnHotbarWhileSleepConfirmOpen_…`), 칸을 먼저 누르는 `FarmTouchTests` 넷 (`Touch_OnHotbarSlot_…`, `Touch_PressedOnHotbarReleasedOnSoil_…`, `Touch_SecondFingerOnSoilWhileFirstHoldsHotbar_…`, `Touch_SecondFingerOnSoilWhileFirstMovesOnHotbar_…`), `EconomyInputTests.Click_OnHotbarWhileShopOpen_DoesNotSelect`, `FishingTouchTests.Touch_OnHotbarWhileWaiting_DoesNotReelIn`, `ResidentInputTests.Click_OnHotbarWhileDialogueOpen_DoesNotSelectSlot`, 창 밑의 핫바를 누르는 `DecorTouchTests`·`FestivalTouchTests`·`KitchenTouchTests`·`WorkTouchTests` 의 하나씩, `HoldWalkInputTests.Hold_OnHotbar_DoesNotMovePlayer`, `MealTouchTests.Finger_OnHotbarDishSlot_SelectsAndDoesNotEat` (고르면 접히므로 두 번째 누름 전에 다시 펼침).
  - 월드를 먼저 누르는 여러 손가락·끌기 시험은 월드 누름 뒤에 펼침 (월드 누름이 판을 접으므로): `FarmTouchTests.Touch_PressedOnSoilReleasedOnHotbar_TillsAndDoesNotSelect`, `Touch_SecondFingerOnHotbarWhileFirstMovesOnWorld_DoesNotWalk`, `Drag_FingerOverHotbar_AddsNoCells`.
  - `FarmTouchTests.Touch_TwoFingersInOneFrameSoilThenHotbar_TillsAndSelects` → `..._TillsAndExpands`: 같은 프레임의 흙 누름이 바깥 누름이라 펼친 판은 칸을 누르기 전에 접힌다. 늘 보이는 Toggle 을 둘째 손가락으로 눌러 "뒤의 핫바 터치가 앞의 월드 탭을 지우지 않는다" 를 본다.
  - `HoldWalkInputTests.Hold_DraggedFromWorldOntoHotbar_DoesNotWalkUnderIt`: 끌어 올리는 곳을 칸에서 Toggle 로 (월드 누름에 판이 접힌다).
  - "재는 방식이 맞는지" 단언의 UI 점을 칸에서 Toggle 로: `FurnitureLayoutTests` 둘, `ForageTouchTests.Spots_CatStandingOnThem_AreNotUnderUi`, `RanchTouchTests.TappableCells_AreNotUnderUi`. 목장 시험의 "농장 맨 아래 줄은 핫바의 판 밑이다" 단언은 지웠다 (이제 판은 접혀 있어 그 줄을 가리지 않는다. 이 단계가 노린 결과다).
  - 칸의 경로 `Hotbar/Slot<n>` → `Hotbar/Panel/Slot<n>`: `HotbarTests.FindSlotPart`, `KoreanLayoutTests` 의 `HotbarCount` 칸 (접힌 칸의 수량도 더함).
  - `SettingsLayoutTests.Gear_OnBothScenes_HasHitAreaOfHotbarSlot`: 비교하는 칸을 `Hotbar` 의 첫 자식에서 `Hotbar/Toggle/Held` 로.
  - `HotbarLayoutTests`: 열두 칸 한 줄을 고정하던 시험을 위의 새 시험으로 바꿨다.
- 검증: EditMode 1753/1753 (건너뜀 0, 캡처 폴더 줌), PlayMode 1560/1560 (건너뜀 0, 690초, 종료 0, 실제 저장 폴더 그대로). 빌더 두 번이 같은 에셋 (두 번째는 씬 셋의 fileID 만 바뀜). Boot 는 fileID 만 바뀌어 되돌렸고, Game·Title 은 핫바의 새 계층과 `SafeAreaFitter`, `ATL_UI.png` 는 꺾쇠 조각이 더해졌다.
- 본 캡처: 접힘(오른쪽 아래 한 칸과 꺾쇠, 길이 다 보임, 안내는 아래 가운데), 펼침(지금 든 칸 위의 6 × 2 판, 고른 칸에 테), 대사 창(Mochi 와 고양이가 창 위에 온몸이 보임). 영어·한국어 모두 글자가 넘치지 않는다. 고른 것이 없으면 접힌 칸은 빈 칸과 꺾쇠만 보인다.
- 남은 것:
  - Safe Area 는 기기(시뮬레이터)에서 아직 보지 않았다. 테스트는 노치 기기의 값을 흉내 낸 것이다. S8 의 시뮬레이터 확인에서 본다.
  - 가운데 창들은 화면 세로 가운데보다 조금 위·아래로 치우친 그대로다 (바닥 280). 안내가 내려가 창 아래에 빈 띠가 생겼다. 창의 자리를 맞출지는 S7 이나 리뷰에서 본다.
  - 같은 프레임에 월드와 펼친 칸을 함께 누르면 칸은 골라지지 않는다 (바깥 누름이 먼저 접는다). 드물고, 늘 보이는 접힌 칸은 그대로 받는다.

### S6 지도 흐름과 지역 점프 (2026-12-14)

- 한 것:
  - HUD 의 지도 버튼 `UI_Hud/Map`: 톱니의 오른쪽 옆, 같은 높이와 크기(그림 84, 누르는 영역 120). 톱니와의 틈은 36 이다: 두 버튼의 누르는 영역(그림 밖 18)이 맞닿기만 한다 (16 으로 두었을 때 톱니 가장자리의 탭을 지도 버튼이 가져가 `SettingsLayoutTests.Gear_OnBothScenes_HasHitAreaOfHotbarSlot` 가 잡았다). `MapButton` 이 버스에 `MapRequested` 를 낸다. 그림은 UI 키트의 새 조각 `SPR_UI_MapIcon` (세 판으로 접힌 지도와 핀).
  - 지도 흐름: `DayCycle` 의 새 흐름 `Map` (열세 번째). 다른 흐름처럼 잠그고 시계를 멈추며, 걷기를 멈추는 쪽이다 (`StopsWalk`). 낚시 중이면 `MapController.CanOpen` 이 막고, 다른 흐름·전환 중이면 `TryBeginFlow` 가 버린다 (줄 세우지 않는다).
  - `MapController` (Game 씬의 루트 `Map`, 상태 없음, 저장 없음): 창에 지금 지역("여기"), 잠긴 목장, 지역마다 지금 나와 있는 주민 얼굴(집 안이면 흐리게)을 채워 띄운다. 다른 지역의 카드를 고르면 같은 흐름 안에서 `WorldController.TransitionToAsync` (페이드, 저장)로 그 지역의 지도 도착 스폰에 세운다. 흐름 동안 시계가 멈추므로 시간이 들지 않는다.
  - 지도 창 `UI_Hud/UI_Map` (`MapPanel`): 가운데 창들과 같은 바닥·높이(540)에 폭 1480. 제목(map.title), Close(common.close), 카드 넷과 그 사이의 길. 카드는 지역 정의의 지도 칸에 놓인다: 윗줄 마을·농장·목장, 농장 아래 집. 길은 지역의 포털(문, 막힌 길 포함)에서 빌더가 정한다.
    - 카드: 판 버튼, 지역 그림, 아래 왼쪽 이름 알약, 아래 오른쪽 주민 얼굴(오른쪽부터, 주민 수만큼 자리).
    - 여기: 고른 테, 왼쪽 위 고양이 얼굴(지금 털), "여기" 알약. 그 카드를 누르면 아무 데도 가지 않고 닫는다.
    - 잠김: 그림을 덮는 회색, 자물쇠(`SPR_UI_Lock`), 안내(map.locked) 한 줄 상시 표시, 버튼 꺼짐. 안내는 다른 라벨처럼 한 줄이다 (두 줄 안내는 `KoreanLayoutTests` 가 줄마다 폭을 재어 넘친다고 잡았다).
  - 지역 데이터 (`RegionDefinition` 의 Map 머리): 이름 키, 지도 칸, 카드 그림, 지도 도착 스폰. 빌더 `PlaceholderMap` 의 표: 마을 → Start, 농장 → FromVillage, 집 → FromFarm, 목장 → FromFarm. 빌더가 처음에 표를 검사한다 (지역마다 카드 하나, 칸이 겹치지 않음, 스폰이 그 지역에 있음).
  - 카드 그림 `Art/UI/Map/SPR_Map_<Id>.png`: 빌더가 지역의 지도 글자(`RegionSpec.Rows`)로 칸마다 10 px 색 블록을 칠하고 나무·덤불·돌·지붕·울타리·대상을 모양 하나로 얹는다. 바이트가 같으면 다시 쓰지 않는다.
  - 얼굴: 공통 패키지 `CatPoseSet.Face` (cats 0.4.0, 선 자세 그림 속 머리의 정사각형, 0..1). `PaintedCats` 가 고양이마다 잰 값을 넣는다 (플레이어 털 셋은 같은 값). 창은 동그란 마스크(`SPR_UI_Disc`) 안에 선 자세 그림을 머리 사각형이 틀을 채우게 놓고 테두리(`SPR_UI_Ring`)를 얹는다. 그림을 새로 자르지 않는다.
- 고른 것과 버린 것:
  - 카드 그림은 빌더가 지도 글자에서 그린 색 블록 그림. 버림: 런타임 렌더(금지), 빌더 카메라 렌더(GPU·계절에 따라 바이트가 달라 두 컴퓨터에서 빌더 두 번이 같지 않을 수 있고, 배치 모드에 그래픽이 필요).
  - 얼굴 자리는 공통 패키지의 `CatPoseSet` 에. 고양이 그림의 규격이라 모든 게임이 같이 쓴다. 버림: 게임별 SO 두 곳(주민 정의, 털 설정)에 나눠 두기, 잘라 낸 얼굴 스프라이트 따로 만들기(그림이 바뀔 때마다 두 벌).
  - 전환은 지도 흐름 안에서. 흐름이 끝난 뒤 전환하면 그 사이 한 프레임 시계가 흐르고 다른 요청이 끼어들 수 있다.
  - 낚시와 목장의 판단은 `MapController` 에. `DayCycle` 은 구조 테스트가 그 낱말을 막는다 (경계를 지켰다).
  - 잠긴 카드의 안내는 늘 보이게. 버림: 누르면 토스트 안내(누르기 전에는 왜 회색인지 모른다).
  - 창 높이는 처음 680 으로 잡았다가 540 으로 줄였다: 19.5:9 폰의 캔버스 높이(약 979)에서 바닥 296 + 홈 막대 여백을 더하면 680 은 화면 위로 나간다. 이름과 얼굴은 그림 위에 얹었다.
- 새 수치: 없음 (UI 배치 값은 빌더 상수 `PlaceholderScenes.Map.cs`, `UiKit`, 지도의 칸·스폰은 `PlaceholderMap`).
- 할당: `Update` 계열을 고치지 않았다. 지도를 띄울 때(`Fill`) 배열은 `Awake` 에서 만든 것을 다시 쓰고, `TryGetWhereabouts` 는 할당하지 않는다. 카드의 핸들러는 `Awake` 에서 한 번 만든다.
- 저장: 모양 그대로. 새 섹션·필드 없음. 지도 이동은 평소 전환의 저장(월드 섹션의 지역과 칸)만 남긴다.
- 새 테스트:
  - PlayMode `MapFlowTests` 13 (가상 마우스의 실제 클릭): 마을→농장, 농장→목장, 목장→집, 집→마을 탭 2번으로 그 입구 칸에 섬 (넷이 각 지역을 출발·도착으로 한 번씩 덮음), 연 동안 시계 멈춤·입력 잠김·닫으면 흐름, 이동에 시간 0, 잠긴 목장 카드는 눌러도 창이 그대로이고 지역이 그대로, 지금 지역 카드는 닫기만, 낚시 중·가게 창 중·지역 전환 중에는 안 열림(버린 요청이 뒤에 시작되지 않음), 저장의 섹션과 버전이 그대로이고 월드 섹션은 같은 모양, 주민 얼굴 수와 흐림이 일과와 맞음.
  - PlayMode `MapLayoutTests` 4: 지도 버튼의 누르는 영역 110 이상(44 pt)이고 톱니의 누르는 영역과 겹치지 않음, 홈 막대 Safe Area 를 넣으면 버튼과 창이 그 안이고 19.5:9 폰의 Safe Area 반폭(913) 안이며 버튼이 톱니·시계·재화와, 창이 접힌 핫바와 겹치지 않음 (테스트 화면은 4:3 이라 폰의 좌우 노치를 그대로 얹지 않는다. 노치 없는 패드의 비율이다. `SettingsLayoutTests` 의 톱니와 같은 방식), 가장 낮은 캔버스(2532 × 1170)에서 창의 윗변이 화면 안, 영어·한국어로 창의 모든 글자(꺼진 잠김·여기 포함)가 칸에 듦.
  - 캡처 `MapCaptureTests` 2 (영어·한국어): `m10c-{en,ko}-map-button.png`, `-map-village-locked.png`, `-map-farm-open.png`.
  - EditMode `MapAssetTests` 2: 지역마다 이름 키(두 언어 표), 그림, 그 지역에 있는 도착 스폰, 겹치지 않는 지도 칸. 자세 모음 여섯의 얼굴이 그림 안의 정사각형(한 변 0.4–0.7).
  - 패키지 EditMode `CatPoseSetTests` 2: 얼굴의 기본값은 그림 전체, 넣은 값을 그대로 돌려줌.
- 바뀐 기존 테스트: 없음.
- 검증: EditMode 1757/1757 (건너뜀 0, 캡처 폴더 줌), PlayMode 1579/1579 (건너뜀 0, 718초, 종료 0, 실제 저장 폴더 그대로). 빌더 두 번이 같은 에셋 (카드 그림 넷, `ATL_UI.png`, 지역·자세 모음 에셋, 표의 해시가 같고, Game 씬은 fileID 를 빼면 같다). Boot·Title 은 fileID 만 바뀌어 되돌렸다. Game 은 지도 버튼·창·`Map` 루트, `ATL_UI.png` 는 동그라미·테두리·자물쇠·지도 조각이 더해졌다.
- 본 캡처: HUD 의 지도 버튼(톱니 옆, 접힌 지도와 빨간 핀), 마을에서 연 지도(마을 카드에 여기·고양이 얼굴, 주민 얼굴 셋, 농장·집 카드, 목장은 회색과 자물쇠와 안내), 목장이 열린 뒤 농장에서 연 지도. 영어·한국어 모두 글자가 칸에 든다.
- 남은 것:
  - 카드 그림은 칸 색 블록이라 실제 지역 그림(그린 타일)보다 단순하다. 그림의 톤이 맞는지는 아트 리뷰에서 본다.
  - 창 아래쪽 양옆(집 카드의 좌우)이 비어 있다. 지역이 늘면 채워진다.
  - Safe Area 는 기기(시뮬레이터)에서 아직 보지 않았다 (S8).

### S6b 문구 키 (2026-12-14)

- 새 키 (영어 / 한국어): `map.title` Map / 지도, `map.here` Here / 여기, `map.locked` Restore the barn to open / 축사를 고치면 열려요, `region.Village` Village / 마을, `region.Farm` Farm / 농장, `region.Home` Home / 집, `region.Ranch` Ranch / 목장. 닫기는 `common.close` 를 다시 쓴다.
- 표는 빌더(`PlaceholderStrings`, `PlaceholderStringsKorean`)가 키를 더했다. 지우고 다시 만들지 않았다 (기존 키 id 그대로, 세 파일에 28 줄씩 더해짐).
- 글자는 전부 씬 라벨의 `LocalizeStringEvent` 다. Jua 에 없는 글자(…, ·, ×, →, 「」)와 한국어의 로마자를 쓰지 않았다 (`GameTextTableTests`, `LocalizationRulesTests` 통과).

### S7 다듬기와 문서 (2026-12-14)

- 한 것:
  - 가운데 창 아홉(가게, 게시판, 요리, 일꾼, 가구, 도감, 축제, 설정, 지도)을 화면 세로 가운데에 앵커를 두고, 아래 안내의 윗변과 위 시계 판의 아랫변 사이 한가운데(`WindowCenterY` = (96 − 108) / 2 = −6)에 세웠다. 빌더의 `PlaceCenterWindow` 한 곳이 놓는다. 전의 바닥(`WindowFloor` 280)은 S5 전 핫바 + 안내의 윗변 값이라, 안내가 내려간 뒤 창 아래에 빈 띠가 생기고 19.5:9 에서는 창 윗변이 시계 줄에 35 까지 붙었다. 이제 위·아래 빈 띠가 어느 화면비에서도 같다 (19.5:9 에서 117.5 씩, 16:9 168 씩, 4:3 251 씩). Safe Area 의 홈 막대만큼 안내가 오르면 창은 그 반만 올라 두 띠가 함께 줄어든다.
  - 하루 한 바퀴의 탭 수를 셌다 (아래 표). M10c 쪽은 PlayMode `DayLoopTapTests` 가 가상 손가락으로 실제로 돌며 25 를 단언한다.
  - 기획서의 기능 표(이동, 상호작용, 농사, 인벤토리, 새 행 "화면(HUD)")와 §8 조작 가정에 M10c 의 조작을 적었다. §9 166번에 사용자 결정(취향 1–6 A, 걷는 속도 그대로)을 더했다.
- 고른 것과 버린 것:
  - 안내와 시계 사이 한가운데. 버림: 캔버스의 정확한 가운데(위 시계 줄 108 과 아래 안내 96 이 달라 아래 띠가 12 더 넓다), Safe Area 의 가운데(같은 까닭).
  - 지도 창의 집 카드 양옆 빈 자리는 그대로 두었다. 카드는 지역의 실제 자리(농장 아래 집)를 따른다. 창 높이를 줄이면 카드가 작아지고, 빈 자리를 다른 것(범례 등)으로 채우는 것은 이 단계의 범위 밖이다. 지역이 늘면 채워진다.
- 새 수치: 없음 (UI 배치 값은 빌더 상수).
- 할당: `Update` 계열을 고치지 않았다 (빌더와 테스트만).
- 새 테스트:
  - PlayMode `CenterWindowLayoutTests` 2: 가운데 창 아홉이 Safe Area 를 넣지 않았을 때와 홈 막대를 넣었을 때 모두 안내와 시계에 겹치지 않고 위·아래 빈 띠가 같으며 접힌 핫바와 겹치지 않음, 가장 낮은 캔버스(19.5:9, 2532 × 1170 과 홈 막대)에서 안내와 시계 사이에 듦 (CanvasScaler 와 SafeAreaFitter 의 셈을 따라 한다).
  - PlayMode `DayLoopTapTests` 1: 아래 표의 M10c 길을 가상 터치로 돈다 (지도 버튼과 카드, 좌판, Buy 다섯, Close, 접힌 칸과 펼친 칸, 흙 끌기 셋, 걷기 한 번, Mochi, 대사 닫기, 침대, 잘까요). 단계마다 결과(씨앗 다섯, 다섯 칸이 갈리고 심기고 젖음, 호감도, 다음 날)를 보고 누른 수 25 를 단언한다.
- 바뀐 기존 테스트: `MapLayoutTests.MapWindow_OnWidestPhone_FitsBelowTopEdge` 를 지웠다. "창은 아래에 붙는다"(앵커 y 0)를 전제로 지도 창의 윗변만 보던 시험이다. 같은 검사를 가운데 창 아홉 모두로 넓혀 `CenterWindowLayoutTests` 가 맡는다.
- 검증: EditMode 1757/1757 (건너뜀 0), PlayMode 1581/1581 (건너뜀 0, 740초, 종료 0, 실제 저장 폴더 그대로). 빌더 두 번이 같은 에셋 (씬은 객체를 fileID 를 지우고 정렬해 비교). Boot 는 fileID 만 바뀌어 되돌렸고, Game·Title 은 창 아홉과 그 그림자 아홉의 앵커·피벗·위치만 바뀌었다.
- 본 캡처: 가게·설정·지도 창을 영어·한국어 16:9 와 가게 19.5:9 로 전후 비교했다. 16:9 에서는 창이 11 쯤 오를 뿐이고, 19.5:9 에서는 시계 줄에 붙어 있던 창이 내려와 위·아래 빈 띠가 같다. 글자는 넘치지 않는다.

#### 하루 한 바퀴의 탭 수 (끝났다는 기준 5)

길: 집 침대 옆에서 깨어 → 마을 씨앗 가게에서 씨앗 다섯 → 농장 흙 아랫줄 다섯 칸을 갈고 심고 물 주기 → 마을 Mochi 와 말 → 집 침대에서 잠. 탭 한 번과 끌기 한 번(대고 끌고 떼기)이 각각 1 이다.

| 구간 | M10b (main: 탭만, 도구 바꿔 들기, 걸어서 지역 이동) | M10c (자동 밭일, 끌기, 지도) |
|---|---|---|
| 집 → 마을 | 4: 문 1, 농장의 집 앞에서 서쪽 포털까지 3 (마지막이 포털 탭) | 2: 지도 버튼, 마을 카드 (입구 (7, 12)) |
| 씨앗 가게 열기 | 4: 마을 동쪽 입구 (38, 10) 에서 좌판이 보일 때까지 걷고 좌판 탭, 도착하면 열림 | 1: 입구에서 좌판이 보여 탭한 순간 열림 |
| 씨앗 다섯 사기, 닫기 | 6 | 6 |
| 마을 → 농장 | 4: 좌판 앞에서 동쪽 포털까지 | 2: 지도 |
| 흙 다섯 칸 갈고 심고 물 | 18: 호미 고르기 1 + 칸마다 5, 씨앗 1 + 5, 물뿌리개 1 + 5 (핫바가 늘 보여 고르기는 1) | 4: 씨앗 고르기 (접힌 칸, 펼친 칸) 2, 끌기 둘 (씨앗을 든 맨흙 → 갈고 심기, 심은 마른 칸 → 물). R1 전에는 끌기 셋 (갈기, 심기, 물) 으로 5 였다 |
| 농장 → 마을 | 1: 밭 옆에서 서쪽 포털이 보인다 | 2: 지도 |
| Mochi 와 말, 대사 닫기 | 4: 동쪽 입구에서 걷기 2, Mochi 1 (도착하면 열림), 닫기 1 | 3: 입구에서 걷기 1, Mochi 1 (탭한 순간 열림), 닫기 1 |
| 마을 → 집 | 7: Mochi 옆에서 동쪽 포털까지 4, 농장 서쪽 입구에서 집 문까지 3 | 2: 지도 (집 입구 (4, 1)) |
| 침대, 잘까요 | 2 | 2 |
| **합계** | **50** | **24** (R1 전 25) |

- M10b 는 4 + 4 + 6 + 4 + 18 + 1 + 4 + 7 + 2 = 50, M10c 는 2 + 1 + 6 + 2 + 4 + 2 + 3 + 2 + 2 = 24 다 (R1 전 25). 절반 아래로 줄었다. 가장 큰 몫은 밭(18 → 4)과 이동(걷기·포털·문 탭 21 → 지도 8 과 걷기 1)이다. 가게·대사·잠의 탭(10)은 그대로다.
- 걷기 탭의 셈 (Unity 밖, 지도 글자 `PlaceholderRegions` 로): 19.5:9 폰 화면(16.25 × 7.5 칸), 카메라는 고양이를 가운데에 두고 지역 경계로 자른다 (`CameraFollow`). 탭 한 번은 화면에 보이는 걸을 수 있는 칸 하나까지 걷는다. 목표(포털, 좌판, 주민)는 보이면 한 번에 누른다. 가장 적은 수를 너비 우선 탐색으로 찾았다. M10b 는 핫바가 화면 아래 18 % 를 가려 그 띠의 칸을 누르지 못한다고 보았다. 시계 줄은 가운데 일부만 가려 빼지 않았다.
- 가정: 누르고 걷기(M10b S6)는 세지 않았다 (걷는 구간마다 누름 하나로 되지만, 손가락을 댄 채 길을 따라 끌어야 해 탭 한 번과 같은 값이 아니다). 집 안의 문은 M10b 의 핫바 띠에 걸리지만 1 로 셌다. 시간은 11:00, Mochi 는 낮 자리 (13, 17) 다 (10:00–17:00). 씨앗은 사기 전에 없고, 고른 칸은 없다.
- `DayLoopTapTests` 는 테스트 화면(4:3)에서 돈다. 화면이 좁아도 같은 24 다 (Mochi 앞의 걷기 1 은 두 화면 모두 1). 시뮬레이터에서의 확인은 S8 이다.

### R1 (리뷰 수정 1차, 조작 쪽) (2026-12-14)

- 한 것 (리뷰 지적 아홉):
  1. 걷다가 향하던 칸(다음 경유지)에 가구를 놓으면 고양이가 가구 위에 갇혔다. 그 자리 일의 멈춤(`StopForAction`)이 향하던 칸이 곧 막힐 칸(가구를 놓을 칸)이면 문 칸과 같이 떠난 칸으로 돌아가 선다.
  2. 길을 향하던 칸에서 자른 뒤(그 자리 일, 누르고 걷기를 뗌) 옛 목적지가 남아 같은 곳을 곧바로 다시 탭하면 "같은 걸음"으로 삼켰다. 자를 때 기억을 지운다 (`ForgetWalkGoal`).
  3. 거절된 탭(전환 중, 갈 길 없음)도 밭 예약을 지웠다. 받아들인 탭만 지운다 (`AcceptTap`).
  4. 선물이 탭으로 저절로 가지 않는다. 주민을 탭하면 대화 창이 바로 뜨고(대화 점수), 선물할 수 있는 것(수확물·채집물·물고기·요리)을 들었고 그날 아직 받지 않았으면 창 오른쪽 위에 든 것의 그림과 "주기"(`dialogue.give`, Give/주기) 버튼이 뜬다. 누르면 그 순간 건네고 같은 창에 고마움의 대사가 뜬다. 닫으면 주지 않는다. 점수·하루 한 번의 규칙은 그대로다.
  5. 탭한 프레임에 열리는 창(가게, 게시판, 요리, 일꾼, 가구, 도감, 축제, 지도, 대사)은 켜진 뒤 `WindowTapGuardSeconds`(0.25초, 실제 시간) 동안 투명한 막(`WindowTapGuard`)이 탭을 받아 버린다. 연타의 둘째 탭이 막 뜬 창의 버튼을 누르지 않는다. 버튼 그림은 바뀌지 않는다.
  6. 밭 끌기: (a) 손가락을 댄 채 끄는 동안 카메라가 멈추고 떼면 다시 따라간다 (`CameraFollow.Hold`). (b) 흙에서 `FarmCameraRange`(3 칸) 안이면 카메라가 흙 전체가 위 HUD 띠(`CameraTopInset` 0.12)와 아래 띠(`CameraBottomInset` 0.04) 사이에 보이는 쪽으로 치우친다. 고양이는 언제나 화면 안이다. (c) 걸어가야 닿는 첫 칸에도 발자국을 찍는다. (d) 예약이 있을 때 고양이 자신을 탭하면 예약만 지운다 (`TapIntent.CancelFarm`, 예약이 없으면 먹기 등 그대로).
  7. 씨앗을 든 채 맨흙을 끌면 칸마다 갈고 `FarmTaskSeconds` 뒤 바로 심는다. 예약은 씨앗 수까지다. 하루 한 바퀴가 25 → 24 탭이다 (위 표).
  8. 지도: 바깥(Blocker)을 누르면 고르지 않고 닫힌다. 카드의 누른 티는 카드 전체(그림 위)를 덮는 어두운 막의 색 전환이다.
  9. 가장 작은 지원 화면(16:9, 667 × 375 pt)에서 HUD(접힌 칸, 핫바 칸, 지도, 톱니)와 창의 닫기·주기 버튼의 누르는 영역이 44 pt(캔버스 128) 이상이다. 그림 크기는 그대로이고 `raycastPadding` 만 넓혔다. 톱니·지도의 넓힘은 18 → 22.
- 고른 것과 버린 것:
  - 갇힘: 향하던 칸을 막힐 칸으로 보고 떠난 칸에 서기. 버림: 향하던 칸이면 놓기를 거절하기(탭이 헛돈다), 놓은 뒤 옆 칸으로 비키기(걸음이 하나 더 생긴다).
  - 선물: 대화 창의 주기 버튼. 버림: 확인 창 하나 더(탭이 늘고 창이 겹친다), 길게 누르기(발견되지 않는다).
  - 막: 창마다 투명한 그림 하나를 켜고 끄기 (쉬는 동안 그림도 탭 받기도 꺼져 그리지 않는다). 버림: 버튼의 `interactable` 끄기(회색으로 깜빡인다), `CanvasGroup.blocksRaycasts`(창 바깥 Blocker 까지 꺼져 월드로 샌다).
  - 씨앗 끌기: 끌기만 갈고 심기다. 탭 한 번은 예전처럼 갈기만 한다 (한 칸을 갈아 두고 고를 여지를 남긴다).
  - 카메라 치우침: 흙 둘레의 사각형을 지역 데이터에서 셈 (지도 글자의 흙 칸). 버림: 흙마다 카메라 자리를 손으로 적기(지역이 늘면 깨진다).
  - 누르는 영역의 기준: 가장 작은 화면(16:9). 19.5:9 의 110 은 그 화면에서 38 pt 라 모자랐다.
- 새 수치 (`SO_GameSettings_Main`, 빌더 `PlaceholderFarming`): `WindowTapGuardSeconds` 0.25, `FarmCameraRange` 3, `CameraTopInset` 0.12, `CameraBottomInset` 0.04. 문구 키 하나 `dialogue.give`.
- 할당: `Update` 계열을 고쳤다. `PlayerController.Update`(밭 끌기와 예약), `CameraFollow.LateUpdate`(멈춤과 치우침: 산수뿐), `WindowTapGuard.Update`(비교 하나) 모두 할당이 없다 (`new`·LINQ·문자열·박싱 없음).
- 새 테스트 (PlayMode):
  - `FarmTouchTests` 6: 세 줄 18칸 끌기 한 번에 18칸(첫 칸은 바로, 17칸 예약)이 들고 손가락을 댄 동안 고양이가 둘째 줄까지 가도 카메라 위치가 그대로, 흙 옆에서 흙 전체가 HUD 띠 사이에 보임, 닿지 않는 첫 칸의 발자국, 거절된 탭이 예약을 남김, 고양이 탭이 예약만 지움, 씨앗 셋으로 맨흙 다섯을 끌면 세 칸만 갈고 심음.
  - `TapWalkTests` 1 (먹기로 잘린 길 뒤 같은 목적지 다시 탭), `DecorPlaceTests` 1 (향하던 칸에 놓으면 떠난 칸에 섬), `MapFlowTests` 3 (바깥 닫기, 연 직후의 둘째 탭은 막이 받음, 카드의 누른 티 막), `HitAreaLayoutTests` 2 (HUD 넷, 닫기 버튼 전부와 주기 버튼: 44 pt 이상이고 같은 줄의 버튼과 겹치지 않음), `ResidentGiftTests` 1 (주지 않고 닫으면 대화만), `GiftCaptureTests` 2 (영어·한국어 주기 버튼 캡처).
- 바뀐 기존 테스트와 이유:
  - 선물이 주기 버튼으로 바뀌어: `ResidentGiftTests`(전부: 주기를 누르고, 점수는 대화 + 선물, 주기 버튼의 보임과 그림을 단언), `AlmanacResidentTests`(GiveToMochi, 대화의 날·점수), `DishTradeTests` 2, `FishingTests` 1, `ForageTests` 1, `MealTests` 1, `PetTapTests` 1, `ResidentSaveLoadTests` 1, `ResidentCaptureTests`(선물 캡처). 공통 도우미 `SceneTestBase.GiveInDialogue`.
  - 막 때문에: 가상 포인터 도우미 `PlayModeTestHelpers.ClickAt`/`TouchAt` 이 누르기 전에 막이 걷히기를 기다린다 (사람의 다음 탭이 늦게 오는 것과 같다). 막을 보는 시험만 `ClickAtNow` 를 쓴다. `DayLoopTapTests`·`MapFlowTests` 는 창 안을 누르기 전에 같은 기다림을 쓴다.
  - 누르는 영역이 칸 사이 틈을 덮어: `FarmInputTests.Click_OnHotbarGap_…`, `HotbarFoldTests.Click_OnPanelGap_…` 은 "틈은 아무것도 고르지 않는다"에서 "이웃 칸 하나를 고르고 월드로 새지 않는다"로 (칸 간격 128 = 누르는 영역 128 이라 틈이 남지 않는다). `SettingsLayoutTests.Gear_…` 는 "핫바 칸과 같은 120"에서 "가장 작은 화면의 44 pt 이상"으로, 맞고 빗나가는 거리 17/19 → 21/23. `MapLayoutTests`·`HotbarLayoutTests` 의 하한 110 은 가장 작은 화면에서 셈한 값(약 127)으로.
  - `DayLoopTapTests`: 25 → 24 (끌기 셋 → 둘), 이름 `…TakesTwentyFourTaps`.
  - `KoreanLayoutTests` 의 대사 줄 검사에서 `dialogue.give` 를 뺐다 (대사가 아니라 버튼 글자다. 버튼은 캡처로 봤다).
- 검증: EditMode 1757/1757 (건너뜀 0), PlayMode 1597/1597 (건너뜀 0, 753초, 종료 0). 실제 저장 폴더(save.json, .bak) 그대로. 빌더 두 번이 같은 에셋 (SO·문구 표는 바이트가 같고, 씬은 fileID 를 지우고 정렬해 같다). Boot 는 HEAD 와 fileID 만 달라 되돌렸고, Game·Title 은 주기 버튼·막·누르는 영역·지도 Blocker·카드 막·카메라 설정 참조가 바뀌었다.
- 본 캡처: 대사 창의 주기 버튼과 건넨 뒤의 창을 영어·한국어로 (`m10c-r1-{en,ko}-dialogue-{give,given}.png`). 글자가 버튼 안에 들고 든 것의 그림이 왼쪽에 보인다. 밭 끌기 발자국 캡처에서 흙 전체가 시계 줄 아래에 들어온다.

### R2 (리뷰 수정 2차, 그림·화면 쪽) (2026-12-14)

- 한 것:
  1. 접힌 핫바:
     - 가방에 무엇이 들면(수확·채집·구매·낚시 = `InventoryController.TryAdd` 가 내는 새 이벤트 `ItemAdded`) 칸 위 오른쪽에 그 그림과 "+N" 알약이 `GainShowSeconds`(1.2초, 실제 시간) 동안 뜨고 칸이 `GainBounceSeconds`(0.24초) 동안 `GainBounceScale`(1.12배)로 한 번 튄다. 떠 있는 동안 같은 것이 또 들면 수를 더하고 시간을 다시 잰다. 다른 것이면 그것부터 다시 센다. 펼쳐 있으면 띄우지 않는다 (판에 이미 보인다). 불러오기·되살리기는 `ItemAdded` 를 내지 않아 뜨지 않는다.
     - 고른 것이 없으면 칸에 가방 그림(`SPR_UI_Bag`)과 "찬 칸/칸 수"(N/M, 표를 지나지 않는다). 칸은 판 버튼처럼 크림 바탕에 갈색 테(`SPR_UI_HudSlot`)라 빈 칸도 배경에서 읽힌다.
     - 꺾쇠는 칸 윗변 가운데에 붙은 크림색 귀(`SPR_UI_HudTab`, 84 × 44, 아래가 열린 둥근 탭) 안에 있다. 귀가 칸의 테를 7 덮어 한 덩어리로 보인다.
  2. 지도 카드 그림: 지역마다 월드의 painted 소품을 늘어놓고 굵은 진한 외곽선을 둘러 다시 그린 상징 그림 하나 (마을: 분홍 지붕 집·가로등·좌판·나무, 농장: 갈린 흙밭 줄·울타리·출하 상자, 목장: 붉은 축사·울타리·벤치, 집: 집 겉모습과 나무). 그림 칸은 420 × 146 (1.5배 픽셀로 630 × 219) 이고 카드 폭을 가득 채운 뒤 카드의 둥근 모서리(마스크)로 잘린다. `PlaceholderMap` 이 CPU 로 그린다 (4 × 4 슈퍼샘플, 외곽선은 알파 팽창).
  3. 카드 아래 띠(84): 왼쪽 이름 알약, 오른쪽 끝부터 주민 얼굴 (지름 72 = 1334 × 750 캡처에서 50 px, 테 굵기 12). 그림과 띠 사이에 갈색 선. "여기" 는 그림 왼쪽 위의 알약 하나(내 얼굴 56 + 글자)와 카드를 두르는 고른 테다. 알약은 테 안쪽이다.
  4. 잠긴 목장: 채도를 빼고 밝힌 그림(`SPR_Map_Ranch_Locked`, 빌더가 같은 그림에서 만든다)이 그림 칸을 덮고, 가운데에 자물쇠(선 굵기 4 → 6), 그 아래 알약 위에 안내 한 줄. 카드 사이 길은 두 카드의 마주 보는 변 사이에만 놓이고(카드 밑으로 들어가지 않는다), 잠긴 카드로 가는 길은 알파 0.35 로 옅다 (`MapPanel` 이 잠김에 따라 바꾼다).
  5. 지도 버튼: 위 가운데 톱니 옆 → 접힌 핫바 칸의 왼쪽, 같은 줄(아랫변이 같다), 칸과 24 떨어짐. 크림 원판(`SPR_UI_HudDisc`, 120, 갈색 테) 위에 지도 그림. 누르는 영역은 128 이상이고 칸의 누르는 영역과 겹치지 않는다. 톱니에는 원판을 깔지 않았다 (위 띠의 시계·동전과 같은 문법이라 그대로 둔다).
  6. 밭 예약 발자국: 색을 크림 → 옅은 민트(186, 238, 214)로. 길의 포털 발자국 장식(`SPR_Tile_PortalPaw`, 주황빛 갈색)과 갈린다. 다음 차례는 1.15배·알파 0.95, 나머지 알파 0.45. 발가락 타원 0.15 × 0.18 → 0.19 × 0.22, 바깥으로 벌림.
  7. 대사 창: 떠 있는 동안 바깥 막(창의 닫기 버튼)이 지도처럼 `UiStyle.Blocker` 색으로 월드를 어둡게 한다. 안내는 대사 창이 떠 있는 동안 숨는다 (`HideWhileShown` 이 안내의 `CanvasGroup.alpha` 를 0 으로). 창은 아래 HUD 줄(접힌 칸·지도 버튼) 위로 올렸다 (아랫변 112 → 152, 높이 320 그대로, 윗변 472 는 가장 낮은 캔버스의 가운데보다 아래). 주기 버튼(높이 96 → 84, 누르는 영역은 128)은 위 테에서 18 안쪽에 이름과 윗변을 맞추고, 본문(높이 200)은 주기 버튼 아래 6 에서 시작해 위에 붙는다 (이름과 본문 사이가 줄었다). 처음에 높이를 288 로 줄였더니 가장 넓은 글자의 대사가 본문 칸을 넘쳐 `ResidentLayoutTests.Dialogue_WidestAllowedLine_FitsInBody` 가 잡았다.
- 고른 것과 버린 것:
  - "+N" 의 신호: 가방 이벤트 `ItemAdded` 하나. 버림: 수확·채집·구매·낚시마다 따로 듣기 (길이 늘면 빠진다), 칸 수량 바뀜을 보기 (불러오기·고르기에도 뜬다).
  - 지도 그림: painted 소품을 빌더에서 조합. 버림: 씬에 UI Image 로 소품을 늘어놓기 (카드마다 오브젝트가 수십 개, 외곽선이 없다), 카메라로 월드를 찍기 (결정적이지 않다), 손으로 새로 그리기 (빌더가 다시 만들 수 없다).
  - 잠김: 채도를 뺀 그림. 버림: 거의 불투명한 회색 막 (무엇이 잠겼는지 보이지 않는다). 점선 길 (띠 하나로는 나오지 않는다, 옅게 했다).
  - 안내 숨기기: `CanvasGroup` 알파. 버림: 대사 창 위로 순서 바꾸기 (그리기 순서 테스트 여럿과 다른 창의 약속이 깨진다).
  - 지도 버튼 자리: 접힌 칸 왼쪽. 버림: 칸 위 (펼친 판·"+N" 과 겹친다).
- 새 수치 (`SO_GameSettings_Main`, 빌더 `PlaceholderFarming`): `GainShowSeconds` 1.2, `GainBounceSeconds` 0.24, `GainBounceScale` 1.12. 발자국 `_nextScale` 1.15, `_restAlpha` 0.45 (빌더 `PlaceholderFarmMarks`).
- 할당: `HotbarHud.Update` 를 새로 썼다. 떠 있는 것도 튀는 것도 없으면 바로 돌아가고, 있으면 산수와 `localScale`·`SetActive` 뿐이라 할당이 없다. "+N" 과 "N/12" 는 TMP `SetText(format, float)` 로 쓴다 (할당 없음). `FarmQueueMarks.Show` 는 `Update` 계열이 아니다 (크기 한 줄을 더했다).
- 새 테스트 (PlayMode): `HotbarGainTests` 5 (같은 것 둘이 합쳐지고 다른 것은 다시 셈, 시간이 지나면 사라짐, 펼쳐 있으면 뜨지 않음, 빈손의 가방과 찬 칸 수, 대사 창의 어둠·안내 숨김·주기 버튼과 테의 틈), `MapLayoutTests.MapCards_NameAndFacesSitBelowPicture_FacesBigEnough`. 캡처 더함: `m10c-{en,ko}-hotbar-{empty,gain}.png`, `m10c-{en,ko}-map-village-locked-wide.png` (19.5:9).
- 바뀐 기존 테스트와 이유:
  - `MapLayoutTests.MapButton_HitArea_IsAtLeastFingerSize`: 톱니와의 순서 대신 "접힌 칸의 왼쪽, 같은 줄, 누르는 영역이 겹치지 않음" (버튼을 엄지 자리로 옮겼다). 누르는 영역은 월드 모서리로 잰다 (버튼이 다른 앵커로 옮겨 로컬 좌표를 섞을 수 없다).
  - `MapLayoutTests.MapButtonAndWindow_WithSafeArea_StayInsideAndClear`: 겹치지 않을 것에 접힌 칸, 펼친 판, 안내, 대사 창을 더했다.
  - `MapFlowTests`: 잠긴 목장 카드에 채도를 뺀 그림과 옅은 길, 목장이 열린 뒤에는 옅은 길이 없음을 더했다.
  - `FarmTouchTests.Drag_FromBareSoilWithHoe_…`: 다음 발자국이 더 크고 진함을 더했다.
- 검증: EditMode 1757/1757 (건너뜀 0, 캡처 폴더 줌), PlayMode 1603/1603 (건너뜀 0, 761초, 종료 0, 실제 저장 폴더 그대로). 그 뒤 마을 카드 그림만 고쳐 `Map` 이 붙은 PlayMode 22/22 를 다시 돌렸다. 빌더 두 번이 같은 결과 (에셋 전체의 해시가 같고, 씬은 fileID 를 빼고 문서 블록을 정렬하면 같다). Boot·Title 은 HEAD 와 fileID 만 달라 되돌렸다.
- 본 캡처 (`m10c-{en,ko}-hotbar-{empty,gain}`, `map-*`, `map-village-locked-wide`, `farm-drag-marks`, `dialogue-beside`): 빈손의 접힌 칸에 가방과 5/12, 귀 안의 꺾쇠가 배경에서 읽힌다. "+3" 알약이 칸 위 오른쪽에 뜬다. 카드 그림은 굵은 외곽선의 소품이고 이름·얼굴은 띠에 있다. 처음 그림에서 마을 카드의 "여기" 알약이 분홍 지붕을 덮어 집을 오른쪽으로 옮겼다. 잠긴 목장은 채도가 빠진 축사 위에 자물쇠와 안내, 그리 가는 길은 옅다. 19.5:9 에서 지도 창이 시계 줄과 아래 HUD 사이에 든다. 대사 중 월드가 어둡고 안내가 없다. 다음 발자국은 민트로 크고 진하다.

#### 병합 전 리뷰 넷의 지적과 처리

| 지적 | 처리 |
|---|---|
| 향하던 칸에 가구를 놓으면 고양이가 갇힘 | 고침 R1-1 |
| 자른 길의 옛 목적지가 남아 같은 곳 탭을 삼킴 | 고침 R1-2 |
| 거절된 탭도 밭 예약을 지움 | 고침 R1-3 |
| 선물이 탭으로 저절로 감 | 고침 R1-4 (대사 창의 주기 버튼) |
| 탭한 프레임에 열린 창의 버튼을 연타가 누름 | 고침 R1-5 (`WindowTapGuard`) |
| 밭 끌기 중 카메라가 움직임, 흙이 HUD 에 가림, 닿지 않는 첫 칸, 예약 취소 | 고침 R1-6 |
| 씨앗 들고 맨흙 끌기가 갈기만 함 | 고침 R1-7 |
| 지도 바깥 누르기, 카드 누른 티 | 고침 R1-8 |
| HUD·닫기·주기 버튼의 누르는 영역 44 pt 미만 | 고침 R1-9 |
| 접힌 핫바: 획득이 보이지 않음, 빈 칸이 흰 네모, 꺾쇠가 배경에 묻힘 | 고침 R2-1 |
| 지도 카드 그림이 외곽선 없는 색 블록 | 고침 R2-2 |
| 이름·얼굴이 그림을 가림, 얼굴이 작음, 내 얼굴이 고른 테를 넘음 | 고침 R2-3 |
| 잠긴 목장이 읽히지 않음, 길이 카드 밑으로 들어감 | 고침 R2-4 |
| 지도 버튼이 엄지가 닿지 않는 위 가운데 | 고침 R2-5 |
| 밭 발자국의 다음 차례가 안 보이고 길의 발자국 장식과 헷갈림 | 고침 R2-6 |
| 대사 중 월드·안내가 그대로, 주기 버튼이 테에 걸침, 본문이 멂 | 고침 R2-7 |
| 지도로 간 마을의 도착 자리 | 넘김: 취향이다. 체크리스트 10 에서 묻는다 |
| 요리의 걷기 배율, 물 일꾼 일당 | 넘김: M11 경제에서 함께 재조정 |
| 톱니 그림 다시 그리기 | 넘김: 그림 일이라 이번 범위 밖 (원판도 깔지 않았다) |
| 호미·물뿌리개를 가방에서 빼기 | 넘김: 취향 7, 다음 마일스톤. 체크리스트 6 이 근거를 모은다 |
| 침대 바로 열기 | 넘김: 체크리스트에서 느낌을 본 뒤 |
| `SafeAreaFitter` 가 화면 크기는 같고 safeArea 만 바뀐 경우를 놓침 | 넘김: iOS 는 회전 때 크기도 바뀐다. Android(접는 폰) 때 |
| 비킨 주민이 일찍 숨음 | 넘김: 보이는 시간이 짧고 진행에 닿지 않는다 |
| 물가 낚시 자리 한 칸 더 | 넘김: 사소 |

### S8 시뮬레이터 확인 (2026-12-14)

iPhone 18 Pro Max, 가로, 노치 왼쪽 (`ios-sim-check`).

- 타이틀·고양이 고르기·HUD·지도 창·접힌 핫바·지도 버튼이 노치와 둥근 모서리·홈 막대에 걸리지 않는다.
- 좌판 몸체 탭 → 가게가 바로 열린다. 차양 탭은 열리지 않고 고양이가 좌판 뒤 칸으로 걸어간다 → R3.
- 지도 버튼 → 농장 카드 = 탭 2번으로 농장 입구.
- 밭 근처에서 카메라가 흙 18칸 전체를 HUD 아래에 보인다.
- 빈손으로 아래 줄 6칸 끌기 → 6칸 모두 갈린다.
- 당근 씨앗을 들고 가운데 맨흙 줄 5칸 끌기 → 칸마다 갈고 심는다. 다음 칸 발자국이 보인다.
- 지도를 연 직후 곧바로 보낸 카드 탭은 0.25초 막에 먹힌다 (의도대로). 다시 탭하면 마을로 간다.
- 영어 화면·대사 주기 버튼은 시뮬레이터에서 보지 않았다 (캡처로 봤다).

### R3 (그림 위의 탭) (2026-12-14)

- 한 것: 탭은 그 점의 칸이 아니라 그 점에 보이는 대상의 칸을 고른다 (`Region.PickTapCell`). 그 점의 칸에 선 대상과 보이는 그림이 그 점을 덮는 대상이 후보이고, 화면에서 가장 앞의 것이 이긴다. 후보가 없으면 그 점의 칸 그대로다. `PlayerController.RequestTapAt` 이 칸을 이것으로 정한 뒤 갈래 판정(TapFacts → TapRouter)은 그대로이고, 평소의 이동도 고른 칸으로 간다 (몸으로 하는 대상의 그림 위 탭도 그 대상으로 걸어간다).
  - 순수 로직: `TapPicture`(그림의 월드 범위, 정렬 층·순서, 발의 y)와 `TapPicker`(걸림 판정, 앞뒤). 앞뒤는 렌더러와 같다: 정렬 층 → 정렬 순서 → 발의 y 가 작은 것. 완전히 같으면 탭한 칸에 선 것이 앞이다 (옆 칸의 그림이 살짝 넘어온 곳). 그림이 없는 대상은 어떤 그림보다도 뒤다.
  - 그림: 대상이 `Interactable.Picture`(SpriteRenderer)를 알려 주면 그것 (주민 `CatAnimator.Renderer`, 동물·산출물 `_sprite`), 아니면 지역의 키 큰 그림 층(`_paintedObstacles` = `PaintedTall`)에서 대상의 칸에 놓인 타일 (좌판, 게시판, 출하 상자, 축제 부스).
- 그림이 칸보다 커서 바뀐 대상 (지역마다 0.05 유닛 간격으로 훑어 잰 것, 넘친 이웃 칸):
  - 마을: 씨앗 좌판 (위 2줄과 양옆, 차양), 의뢰 게시판 (위 줄과 양옆), 가구 좌판 (위 칸), 축제 부스 (위 줄과 양옆), 주민 Mochi·Nabi·Kkami (위 칸, 머리 0.2 유닛).
  - 농장: 출하 상자 (위 칸, 뚜껑 0.3 유닛).
  - 바뀌지 않은 것: 집 안의 침대·화덕·일꾼 게시판·작업대·책장 (임시 그림 한 칸), 목장의 동물과 산출물 (그림이 한 칸 안), 애완동물 (그림 윗변이 칸 아랫변에서 0.45), 출입구와 농장 집 문 (`Interactable` 이 아니고 그림이 한 칸).
- 고른 것과 버린 것:
  - 그림의 범위는 런타임에 스프라이트 그물(Tight 메시)의 꼭짓점으로 잰다 (`Sprite.GetVertexAttribute`, 엔진 버퍼라 할당 없음). 버림: `Renderer.bounds`·`Sprite.bounds` (투명한 캔버스 전체 256 px 라 좌판이 옆 풀밭 가운데까지, 고양이가 위 칸 가운데까지 덮었다, 실측), 빌더가 범위를 데이터로 넣기 (그림·자세·뒤집기·트윈이 바뀌면 낡는다), 알파로 픽셀 판정 (텍스처를 읽을 수 있게 해야 하고 아틀라스 압축과 맞지 않는다).
  - 칸을 바꿔 끼우기 (`tapped` 하나만 바꾼다). 버림: TapFacts 에 그림 갈래를 더하기 (밭·줍기·애완동물 판정이 모두 칸을 보므로 칸을 바꾸는 편이 한 곳이다).
  - 고양이 자신은 후보가 아니다: 고양이 머리 위의 밭 칸 탭이 "자기 칸"이 되어 밭일이 사라진다.
- 할당: `PickTapCell` 은 탭마다 한 번, 대상 수만큼 꼭짓점을 훑는다. 배열·리스트를 인덱스로 돌고 `NativeSlice` 를 읽어 할당이 없다 (`TapPictureTests.PickTapCell_DoesNotAllocate`). `Region.Awake` 에서 키 큰 층의 렌더러를 한 번 찾아 둔다.
- 새 테스트: EditMode `TapPickerTests` 7, PlayMode `TapPictureTests` 6 (차양 탭 → 그 프레임에 가게, 주민 머리 탭 → 대화, 빈 풀밭은 그대로 걷기, 좌판 앞 주민의 머리 → 주민, 좌판 뒤 주민의 가린 몸 → 좌판, 할당 없음).
- 바뀐 기존 테스트: 없음. 원문 구조 테스트 `PetModelRulesTests.PlayerController_Source_AsksThePetOwnerOnceAfterDecor` 가 평소의 이동 줄 `bool moved = RequestMoveTo(worldPosition);` 을 찾아서, 고른 칸이 다를 때만 `worldPosition` 을 그 칸의 가운데로 바꾸고 그 줄은 그대로 두었다.
- 검증: EditMode 1764/1764 (건너뜀 0, 캡처 폴더 줌), PlayMode 1609/1609 (건너뜀 0, 761초, 종료 0, 실제 저장 폴더 그대로). 빌더는 돌리지 않았다 (에셋·씬을 바꾸지 않았다). 화면이 바뀌지 않아 캡처 비교는 없다.

## 사용자 플레이 체크리스트 (10–15분, 초안)

시뮬레이터(가로, 노치가 있는 iPhone) 또는 에디터 Game 창(19.5:9). 새 게임으로 시작해 아래 순서대로 하루를 돈다. 각 줄은 "어디서, 무엇을, 무엇과 비교해" 이고, 자동 검사로는 볼 수 없는 느낌만 묻는다. 답은 좋다 / 어색하다 / 싫다와 한 줄이면 된다.

1. **바로 열기의 손맛** (마을 입구): 화면 끝의 씨앗 가게 좌판을 탭한다. 창이 바로 뜨고 창 뒤에서 고양이가 걸어오는 것이 기다림 없이 느껴지는가? 비교: 출하 상자(농장)를 탭했을 때는 걸어간 뒤에 넣는다. 둘의 차이가 헷갈리지 않는가?
2. **창 뒤의 걸음** (마을): 멀리 있는 Mochi 를 탭한다. 대사 창이 아래에 뜬 뒤 고양이가 걸어와 Mochi 옆에 서는 장면이 창 위로 보이는가? Mochi 가 돌아보는 것이 자연스러운가? 비교: 가게 창은 가운데라 그 장면을 가린다. 가려져도 괜찮은가?
3. **가운데 창의 자리** (마을): 가게 창과 설정 창(톱니)을 연다. 창이 화면 가운데에서 위 시계 줄과 아래 사이에 균형 있게 보이는가? 비교: 대사 창(아래)과 지도 창(가운데).
4. **밭 끌기와 발자국** (농장 흙): 씨앗을 든 채 맨흙 다섯 칸을 한 번에 끈다 (칸마다 갈고 바로 심는다). 끄는 동안 화면이 멈춰 있어 끌기 쉬운가? 민트색 발자국의 크기와 진하기가 흙 위에서 잘 보이고, 다음 차례(더 크고 진한 것)가 한눈에 보이는가? 비교: 길가의 갈색 발자국 장식과 헷갈리지 않는가?
5. **칸 사이 쉼 0.2초** (농장 흙): 끈 다섯 칸을 고양이가 차례로 하는 동안이 "일하는 고양이"로 보이는가, 느려서 답답한가? 비교: 같은 칸을 한 칸씩 탭할 때의 속도.
6. **자동 밭일의 예측** (농장 흙): 씨앗을 든 채 맨흙 → 갈린 흙 → 심은 칸을 차례로 누르거나 끈다 (갈기, 심기, 물). 누르기 전에 무슨 일이 일어날지 맞혔는가? 호미·물뿌리개를 한 번이라도 들고 싶었는가? (다음 마일스톤의 취향 7 "도구를 가방에서 없애기"의 근거다.)
7. **끌기와 걷기의 구분** (농장): 밭 가장자리에서 걸으려고 누른 채 끌어 본다. 밭에서 시작한 누름이 끌기로 잡혀 헛동작이 된 적이 있는가? 비교: 밭 밖에서 시작한 끌기는 누르고 걷기다.
8. **광클** (농장 큰길): 앞쪽을 빠르게 열 번쯤 탭한다. 고양이가 앞뒤로 떨지 않고 매끄럽게 가는가? 비교: 지난 플레이(M10b)의 떨림.
9. **겹침과 0.6초 기다림** (마을 광장): 걸어오는 주민의 길에 선다. 주민이 0.6초 서서 기다렸다 돌아가는 것이 자연스러운 양보로 보이는가, 막혀서 멈춘 것으로 보이는가? 주민 칸에 서면 주민이 옆으로 비키는 것은? 비교: 문 앞·가게 앞에 아무도 서 있지 않은지.
10. **지도와 점프** (어디서나): 오른쪽 아래의 지도 버튼 → 카드로 건너뛴다. 카드 그림(월드 소품을 모아 그린 그림)의 톤이 게임 그림과 어울리는가? 내 위치와 주민 얼굴이 한눈에 읽히는가? 집 카드 양옆의 빈 자리가 어색한가? 비교: 걸어서 지역을 넘을 때. 지도가 있어 걷기가 시시해지지 않는가?
11. **접힌 핫바** (오른쪽 아래): 하루 동안 펼치고 고른 횟수를 대략 센다. 접힌 칸 → 칸(탭 2)이 번거로운가? 오른손 엄지가 편하게 닿는가? 펼친 채 월드를 누르면 접히면서 그 자리로도 걷는 것이 의도대로 느껴지는가?
12. **노치와 Safe Area** (시뮬레이터, 노치를 왼쪽과 오른쪽으로 돌려 본다): 접힌 핫바, 지도 버튼, 톱니, 시계, 대사 창이 노치·둥근 모서리·홈 막대에 걸리거나 잘리지 않는가? 비교: 노치 반대쪽과 여백이 같아 보이는지.
13. **하루 한 바퀴** (집 → 마을 가게 → 농장 → 마을 주민 → 집 잠): 표의 길을 그대로 돌아 본다. 걸린 시간과 "탭이 많다"는 느낌이 지난 플레이보다 줄었는가? 표의 24 와 실제로 누른 수가 비슷한가?
14. **주기 버튼** (마을, R1): 수확물을 든 채 Mochi 를 탭한다. 대화 창의 "주기" 버튼이 바로 눈에 띄는가? 선물이 저절로 가지 않고 누를 때 가는 것이 더 낫게 느껴지는가, 한 번 더 누르는 것이 번거로운가?
