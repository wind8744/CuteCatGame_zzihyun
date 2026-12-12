"""PostToolUse 훅: .cs 를 고치면 그 파일이 속한 어셈블리 하나를 Unity 없이 컴파일해 본다.

Unity 가 마지막 컴파일 때 남긴 응답 파일(Library/Bee/artifacts/*E.dag/<어셈블리>.rsp)을 빌려
참조·정의 기호·분석기를 같게 맞추고, 소스 목록만 지금의 파일로 바꾼다. 에디터와 같은 컴파일러다.
오류가 있으면 종료 코드 2 와 오류 줄을 stderr 로 내서 Claude 가 바로 고치게 한다.
응답 파일이 없는 컴퓨터(Library 가 없음)에서는 조용히 넘어간다. 다른 어셈블리로 번진 오류는 보지 못한다.
"""
import glob
import json
import os
import re
import subprocess
import sys
import tempfile

TIMEOUT_SECONDS = 90
MAX_ERROR_LINES = 25


def main():
    try:
        payload = json.load(sys.stdin)
    except ValueError:
        return 0
    path = (payload.get("tool_input") or {}).get("file_path") or ""
    if not path.endswith(".cs") or not os.path.isfile(path):
        return 0
    path = os.path.abspath(path)
    root = os.environ.get("CLAUDE_PROJECT_DIR") or subprocess.run(
        ["git", "-C", os.path.dirname(path), "rev-parse", "--show-toplevel"],
        capture_output=True, text=True).stdout.strip()
    if not root:
        return 0

    asmdef = find_asmdef(path, root)
    if asmdef is None:
        return 0
    name = json.load(open(asmdef, encoding="utf-8-sig")).get("name")
    project = find_project(path, root)
    if not name or project is None:
        return 0
    rsps = sorted(glob.glob(os.path.join(project, "Library/Bee/artifacts/*E.dag", name + ".rsp")),
                  key=os.path.getmtime)
    if not rsps:
        return 0

    version = open(os.path.join(root, "UNITY_VERSION")).read().strip()
    sdk = f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/Resources/Scripting/DotNetSdk"
    cscs = glob.glob(os.path.join(sdk, "sdk/*/Roslyn/bincore/csc.dll"))
    dotnet = os.path.join(sdk, "dotnet")
    if not cscs or not os.path.isfile(dotnet):
        return 0

    with tempfile.TemporaryDirectory(prefix="catgames-csc-") as tmp:
        lines = []
        for line in open(rsps[-1], encoding="utf-8").read().splitlines():
            if line.endswith('.cs"') or line.startswith(("-out:", "-refout:", "/doc:", "-doc:")):
                continue
            lines.append(line)
        lines.append(f'-out:"{os.path.join(tmp, name + ".dll")}"')
        lines += [f'"{src}"' for src in sources(os.path.dirname(asmdef))]
        rsp = os.path.join(tmp, "check.rsp")
        open(rsp, "w", encoding="utf-8").write("\n".join(lines) + "\n")
        try:
            result = subprocess.run([dotnet, cscs[-1], "/noconfig", "@" + rsp], cwd=project,
                                    capture_output=True, text=True, timeout=TIMEOUT_SECONDS)
        except subprocess.TimeoutExpired:
            return 0

    errors = [l for l in result.stdout.splitlines() if re.search(r"\berror [A-Z]+\d+", l)]
    if not errors:
        return 0
    print(f"컴파일 오류 ({name}, Unity 없이 확인): {len(errors)}개", file=sys.stderr)
    for line in errors[:MAX_ERROR_LINES]:
        print(line.replace(project + os.sep, ""), file=sys.stderr)
    return 2


def find_asmdef(path, root):
    d = os.path.dirname(path)
    while d.startswith(root) and d != root:
        found = glob.glob(os.path.join(d, "*.asmdef"))
        if found:
            return found[0]
        d = os.path.dirname(d)
    return None


def find_project(path, root):
    rel = os.path.relpath(path, root).split(os.sep)
    if rel[0] == "Games" and len(rel) > 1:
        return os.path.join(root, "Games", rel[1])
    # 공통 패키지는 Library 가 있는 첫 게임에서 컴파일한다
    for p in sorted(glob.glob(os.path.join(root, "Games", "*", "Library"))):
        return os.path.dirname(p)
    return None


def sources(asm_dir):
    out = []
    for d, dirs, files in os.walk(asm_dir):
        if d != asm_dir and glob.glob(os.path.join(d, "*.asmdef")):
            dirs[:] = []
            continue
        dirs[:] = [x for x in dirs if not x.startswith(".") and not x.endswith("~")]
        out += [os.path.join(d, f) for f in files if f.endswith(".cs")]
    return sorted(out)


if __name__ == "__main__":
    sys.exit(main())
