"""PreToolUse 훅 (Bash): git commit / git push 전에 새로 들어가는 줄에서 비밀 값과 개인 정보를 찾는다.

공개 저장소라서 막는다. 찾으면 종료 코드 2 와 이유를 stderr 로 내서 명령을 멈춘다.
commit 은 스테이지된 변경을, push 는 원격 추적 브랜치(없으면 origin/main) 이후의 커밋을 본다.
"""
import json
import os
import re
import subprocess
import sys

PATTERNS = [
    ("개인 홈 경로", re.compile(r"/Users/[A-Za-z0-9._-]+/|/home/[A-Za-z0-9._-]+/|C:\\\\Users\\\\")),
    ("이메일 주소", re.compile(r"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.(?:com|net|org|io|dev|kr|co)\b")),
    ("개인 키", re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----")),
    ("GitHub 토큰", re.compile(r"\bgh[pousr]_[A-Za-z0-9]{30,}\b|\bgithub_pat_[A-Za-z0-9_]{30,}\b")),
    ("API 키", re.compile(r"\bsk-[A-Za-z0-9_-]{20,}\b|\bAKIA[0-9A-Z]{16}\b|\bAIza[0-9A-Za-z_-]{35}\b")),
    ("비밀 값 대입", re.compile(r"(?i)\b(?:password|passwd|secret|api[_-]?key|access[_-]?token)\b\s*[:=]\s*['\"][^'\"]{8,}['\"]")),
]
# 저장소에 들어가도 되는 것 (커밋 서명 줄, Unity 의 예시 주소)
ALLOWED = re.compile(r"noreply@anthropic\.com|noreply@github\.com|@example\.com")
SKIP_FILES = re.compile(r"\.(png|jpg|jpeg|psd|aseprite|wav|ogg|mp3|ttf|otf|asset)$")


def main():
    try:
        payload = json.load(sys.stdin)
    except ValueError:
        return 0
    command = (payload.get("tool_input") or {}).get("command") or ""
    is_commit = re.search(r"\bgit\b[^|;&]*\bcommit\b", command)
    is_push = re.search(r"\bgit\b[^|;&]*\bpush\b", command)
    if not (is_commit or is_push):
        return 0
    cwd = payload.get("cwd") or os.getcwd()

    diffs = []
    if is_commit:
        diffs.append(git(cwd, "diff", "--cached", "-U0", "--no-color"))
    if is_push:
        upstream = git(cwd, "rev-parse", "--abbrev-ref", "@{upstream}").strip() or "origin/main"
        diffs.append(git(cwd, "diff", f"{upstream}...HEAD", "-U0", "--no-color"))

    findings = []
    current = ""
    for line in "\n".join(diffs).splitlines():
        if line.startswith("+++ "):
            current = line[6:] if line.startswith("+++ b/") else ""
            continue
        if not line.startswith("+") or not current or SKIP_FILES.search(current):
            continue
        text = ALLOWED.sub("", line[1:])
        for label, pattern in PATTERNS:
            if pattern.search(text):
                findings.append(f"{current}: {label}: {line[1:].strip()[:120]}")
                break
    if not findings:
        return 0
    print("공개 저장소에 올라가면 안 되는 것으로 보이는 줄이 있어 멈췄다. 지우거나 일반 값으로 바꾼 뒤 다시 한다.", file=sys.stderr)
    for f in findings[:20]:
        print("  " + f, file=sys.stderr)
    return 2


def git(cwd, *args):
    return subprocess.run(["git", "-C", cwd, *args], capture_output=True, text=True).stdout


if __name__ == "__main__":
    sys.exit(main())
