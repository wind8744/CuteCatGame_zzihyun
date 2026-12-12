#!/usr/bin/env bash
# Unity 테스트를 배치 모드로 돌리고 실패한 것만 뽑는다.
# 쓰는 법: run.sh <EditMode|PlayMode> [testFilter]
#   CATGAME=CatVillage (기본), CATVILLAGE_CAPTURE_DIR 를 주면 캡처 테스트가 그 폴더에 화면을 남긴다.
# 결과: $OUT/<platform>.xml, $OUT/<platform>.log, $OUT/<platform>.failures.txt
set -uo pipefail

ROOT="$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
GAME="${CATGAME:-CatVillage}"
PROJ="$ROOT/Games/$GAME"
UNITY="/Applications/Unity/Hub/Editor/$(cat "$ROOT/UNITY_VERSION")/Unity.app/Contents/MacOS/Unity"
PLATFORM="${1:?EditMode 또는 PlayMode}"
FILTER="${2:-}"
OUT="${CATGAMES_TEST_OUT:-${TMPDIR:-/tmp}/catgames-tests}"
SAVE_DIR="$HOME/Library/Application Support/CatGames"
mkdir -p "$OUT"

# Unity 는 한 프로젝트에 하나만 뜬다. 열린 에디터가 있으면 배치 모드를 띄우지 않는다.
if pgrep -fi -- "MacOS/Unity .*-projectpath $PROJ" >/dev/null 2>&1; then
    echo "멈춤: $GAME 프로젝트를 연 Unity 가 이미 실행 중이다. 열린 에디터에는 'unity command' 로 붙어서 테스트를 돌린다." >&2
    exit 3
fi

# Unity 테스트 러너가 쓰는 TestResults.xml 과 에디터 Analytics(<게임>/Unity/) 는 게임 저장이 아니라서 뺀다.
snapshot() { find "$SAVE_DIR" -type f ! -name TestResults.xml ! -path '*/Unity/*' -exec stat -f '%m %z %N' {} + 2>/dev/null | sort | shasum; }
before="$(snapshot)"

args=(-batchmode -projectPath "$PROJ" -runTests -testPlatform "$PLATFORM"
      -testResults "$OUT/$PLATFORM.xml" -logFile "$OUT/$PLATFORM.log")
# -quit 은 붙이지 않는다 (-runTests 가 스스로 끝낸다). PlayMode 는 화면을 그리므로 -nographics 를 붙이지 않는다.
[ -n "$FILTER" ] && args+=(-testFilter "$FILTER")
rm -f "$OUT/$PLATFORM.xml"
"$UNITY" "${args[@]}"
code=$?

after="$(snapshot)"
if [ "$before" != "$after" ]; then
    echo "경고: 실제 저장 폴더($SAVE_DIR)가 바뀌었다. 테스트 격리가 깨졌다." >&2
    code=4
fi

if [ ! -f "$OUT/$PLATFORM.xml" ]; then
    echo "결과 파일이 없다. 컴파일 오류일 수 있다: grep -n 'error CS' '$OUT/$PLATFORM.log'" >&2
    grep -n 'error CS' "$OUT/$PLATFORM.log" | head -20 >&2
    exit 5
fi

python3 -I "$(dirname "$0")/failures.py" "$OUT/$PLATFORM.xml" | tee "$OUT/$PLATFORM.failures.txt"
exit $code
