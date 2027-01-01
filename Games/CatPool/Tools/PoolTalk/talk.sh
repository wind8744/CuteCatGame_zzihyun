#!/usr/bin/env bash
# 말로 치는 고양이 당구 (M1 S3 의 창구). 맥 앱을 창 없이 하나 띄워 두고 한 줄씩 말한다.
#   talk.sh start <앱> <폴더>     앱을 띄운다. 그림과 저장은 모두 그 폴더에만 남는다
#   talk.sh carom <앱> <폴더>     옆 당구대로 띄운다 (M2 S3). 사구의 연습 1 부터다
#   talk.sh say <폴더> <말…>      한마디 하고, 내가 정할 다음 때의 그림(지금)과 그사이의 필름의 경로를 받는다
#   talk.sh stop <폴더>           끝낸다 (이 스크립트가 띄운 앱만)
# 하던 판이 저장된 폴더로 띄우면 그 판이 이어지고, 첫 답이 이어진 자리다
# 말: 판 9 (9 10 11 12 1 2 3 4 5 6) / 공 3 구멍 2 (겨눠 보기) / 공 3 구멍 2 세기 45 / 각도 35 세기 60 (위에서 시계 방향) / 보기 자리 4 / 자리 4 / 단추 다음 시각 (보이는 단추의 글이나 이름: MenuButton, BackButton) / 그림
# 옆 당구대의 말: 연습 1 (1-6) / 판 모찌 사구 1 (모찌 나비 까미, 사구 삼구, 칸 1-3) / 공 A 비낌 -40 (겨눠 보기, 선은 세기 50 의 것) / 보기 공 A 비낌 -40 세기 75 (치지 않고 그 세기의 선을 본다) / 공 A 비낌 -40 당점 0 -80 세기 50 / 각도 35 세기 60 / 당점 아래 / 보기 자리 4 / 자리 4 / 단추 넘기기 / 그림
set -euo pipefail

WORK="${1:?start, carom, say, stop 가운데 하나}"
shift

wait_answer() {
  for _ in $(seq 1 1200); do
    if [ -f "$1/answer.txt" ]; then cat "$1/answer.txt"; return 0; fi
    if ! kill -0 "$(cat "$1/pid")" 2>/dev/null; then echo "앱이 꺼졌다. 기록: $1/app.log" >&2; return 1; fi
    sleep 0.1
  done
  echo "답이 오지 않는다. 기록: $1/app.log" >&2
  return 1
}

say() {
  rm -f "$1/answer.txt"
  printf '%s\n' "$2" > "$1/ask.part"
  mv "$1/ask.part" "$1/ask.txt"
  wait_answer "$1"
}

case "$WORK" in
  start|carom)
    EXTRA=()
    if [ "$WORK" = carom ]; then EXTRA=(-carom); fi
    APP="${1:?앱}"
    mkdir -p "${2:?폴더}"
    FOLDER="$(cd "$2" && pwd)"
    if [ -f "$FOLDER/pid" ] && kill -0 "$(cat "$FOLDER/pid")" 2>/dev/null; then echo "이 폴더에는 이미 떠 있다" >&2; exit 1; fi
    rm -f "$FOLDER/answer.txt" "$FOLDER/ask.txt"
    BINARY="$(find "$APP/Contents/MacOS" -type f | head -1)"
    nohup "$BINARY" -batchmode -logFile "$FOLDER/app.log" -talk "$FOLDER" ${EXTRA[@]+"${EXTRA[@]}"} > /dev/null 2>&1 &
    echo $! > "$FOLDER/pid"
    wait_answer "$FOLDER"
    ;;
  say)
    FOLDER="${1:?폴더}"
    shift
    say "$FOLDER" "$*"
    ;;
  stop)
    FOLDER="${1:?폴더}"
    say "$FOLDER" "끝" > /dev/null || true
    sleep 2
    PID="$(cat "$FOLDER/pid")"
    if kill -0 "$PID" 2>/dev/null; then kill "$PID"; fi
    rm -f "$FOLDER/pid"
    ;;
  *)
    echo "모르는 일: $WORK" >&2
    exit 1
    ;;
esac
