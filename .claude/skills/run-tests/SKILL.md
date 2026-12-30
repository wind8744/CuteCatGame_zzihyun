---
name: run-tests
description: CatGames 의 Unity 테스트(EditMode/PlayMode)를 배치 모드로 돌리고 실패만 뽑아 본다. 단계 검증, 실패 재현, 캡처 만들기에 쓴다.
---

# Unity 테스트 돌리기

규칙은 `.claude/rules/testing.md` 와 CLAUDE.md §7 이다.

## 순서

1. **열린 에디터를 확인한다.** 사용자가 GUI 에디터를 열어 두었으면 배치 모드를 띄우지 않고 `unity command` 로 붙는다 (`unity:using-unity` 의 unity-pipeline). 스크립트도 이 경우 종료 코드 3 으로 멈춘다.
2. **전체 테스트는 백그라운드로 돌린다** (Bash `run_in_background`). 끝나면 알림이 오니 폴링하지 않는다.
   ```bash
   .claude/skills/run-tests/run.sh EditMode
   .claude/skills/run-tests/run.sh PlayMode
   ```
   게임은 환경 변수 `CATGAME` 으로 고른다 (기본 `CatVillage`): `CATGAME=CatPool .claude/skills/run-tests/run.sh EditMode`.
   EditMode 와 PlayMode 는 같은 프로젝트라 동시에 돌리지 않는다. 하나가 끝나면 다음을 돌린다.
3. **결과는 요약 파일만 읽는다.** 출력과 `$TMPDIR/catgames-tests/<platform>.failures.txt` 에 합계와 실패만 있다. 로그 전체를 읽지 않는다.
4. **실패는 하나만 재현해 고친다.**
   ```bash
   .claude/skills/run-tests/run.sh PlayMode "CatGames.CatVillage.Tests.FarmTouchTests"
   ```
5. 다 고친 뒤 전체를 한 번 더 돌린다.

## 종료 코드

| 코드 | 뜻 |
|---|---|
| 0 | 전부 통과 |
| 5 | 결과 파일 없음. 컴파일 오류일 가능성이 크다 (로그의 `error CS` 줄을 출력한다) |
| 3 | 같은 프로젝트의 Unity 가 이미 떠 있다 |
| 4 | 실제 저장 폴더가 바뀌었다. 격리가 깨졌으니 통과로 치지 않는다 |
| 그 밖 | Unity 의 종료 코드 (테스트 실패는 2) |

## 캡처

화면이 바뀐 단계는 캡처 테스트로 화면을 남겨 직접 보고, 리뷰어에게도 넘긴다.
```bash
CATVILLAGE_CAPTURE_DIR="$TMPDIR/captures" .claude/skills/run-tests/run.sh PlayMode "CatGames.CatVillage.Tests.CaptureTests"
```
변수의 이름은 게임마다 다르다: `CATVILLAGE_CAPTURE_DIR`, `CATMAKJA_CAPTURE_DIR`, `CATGOLF_CAPTURE_DIR`, `CATPOOL_CAPTURE_DIR`. 뒤의 셋은 `CATGAME` 도 함께 준다.
여러 장은 한 장으로 붙여서 본다.
