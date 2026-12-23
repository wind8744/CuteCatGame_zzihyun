#!/usr/bin/env bash
# CatGolf 의 Sim 과 봇을 Unity 밖(.NET)에서 돌린다. 프로젝트 파일은 저장소가 무시하므로 부를 때마다 만든다.
# 쓰는 법: run.sh <solve|plans|hash|time|trace|stamp|daily> [홀 번호나 이름의 앞부분 …]
#   run.sh solve            홀 36개를 풀어 M1 §7.4 모양의 표를 낸다 (표는 표준 출력, 홀마다의 진행은 표준 오류)
#   run.sh plans 02 04      계획하는 봇 다섯까지 돌리고 허브 §17.3 의 목표를 표로 낸다 (M1 §7.3)
#   run.sh hash             홀마다의 지문. EditMode 의 DeterminismTests 와 같은 수여야 한다
#   run.sh stamp            글이나 수치가 바뀐 홀만 다시 풀어 검증 도장(Editor/Data/HoleStamps.txt)을 쓴다. 그다음 CatGames > Setup > Rebuild World
#   run.sh daily            오늘의 홀 120개를 만든다 (Editor/Data/DailyHoles.txt, DailyStamps.txt). 도장이 맞는 것은 남기고 모자란 것만 찾는다. 처음부터면 한 시간 남짓이다
# HOLES_DIR 를 주면 다른 폴더의 홀을, TUNING 을 주면 다른 수치를 읽는다.
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
GAME="$(cd "$HERE/../.." && pwd)"
SCRIPTS="$GAME/Assets/_Project/Scripts"
OUT="${OUT:-$GAME/Builds/HoleRunner}"
WORK="${1:?solve, plans, hash, time, trace, stamp, daily 가운데 하나}"
shift
HOLES_DIR="${HOLES_DIR:-$SCRIPTS/Editor/Data/Holes}"
TUNING="${TUNING:-$SCRIPTS/Editor/Data/ShotTuning.txt}"

# 화면을 쓰는 사람과 다른 일을 위해 코어 둘을 남긴다
CORES="$(getconf _NPROCESSORS_ONLN)"
export DOTNET_PROCESSOR_COUNT="${DOTNET_PROCESSOR_COUNT:-$((CORES > 3 ? CORES - 2 : 1))}"
export STAMPS="${STAMPS:-$SCRIPTS/Editor/Data/HoleStamps.txt}"

export DAILY="${DAILY:-$SCRIPTS/Editor/Data/DailyHoles.txt}"
export DAILY_STAMPS="${DAILY_STAMPS:-$SCRIPTS/Editor/Data/DailyStamps.txt}"

mkdir -p "$OUT"
cat > "$OUT/HoleRunner.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net$(dotnet --version | cut -d. -f1).0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <InvariantGlobalization>true</InvariantGlobalization>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="$SCRIPTS/Runtime/Sim/**/*.cs" />
    <Compile Include="$SCRIPTS/Editor/Bots/**/*.cs" />
    <Compile Include="$HERE/*.cs" />
  </ItemGroup>
</Project>
XML
dotnet build "$OUT/HoleRunner.csproj" -c Release -o "$OUT/bin" -v quiet --nologo >&2

files=()
if [ $# -eq 0 ]; then
    files=("$HOLES_DIR"/*.txt)
else
    for name in "$@"; do files+=("$HOLES_DIR/$name"*.txt); done
fi

nice -n 5 dotnet "$OUT/bin/HoleRunner.dll" "$WORK" "$TUNING" "${files[@]}"
