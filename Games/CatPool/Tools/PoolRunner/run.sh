#!/usr/bin/env bash
# CatPool 의 Sim 과 봇을 Unity 밖(.NET)에서 돌린다. 프로젝트 파일은 저장소가 무시하므로 부를 때마다 만든다.
# 쓰는 법: run.sh <일> [값 …]
#   run.sh human [판 수]          사람 대역의 표 (M1 §7.4). 그림마다의 판 수, 기본 4000
#   run.sh plan [판 수]           내다보는 봇의 표 (M1 §7.4). 그림마다, 기본 600
#   run.sh habits [판 수]         버릇, 앞발, 손의 배율마다 보통 솜씨가 이길 % (M1 §7.6 의 첫 줄)
#   run.sh nights [판 수]         열 판의 승률 (허브 §8.2)
#   run.sh hard [판 수] [배율]    진심인 열 판의 승률 (허브 §8.3). 배율을 안 주면 Hard.txt 의 것, 기본 600
#   run.sh evening [판 수]        첫 엔딩까지의 시간 (허브 §10.3). 상대마다, 기본 600
#   run.sh oneshots               놓아 둔 한 수가 정말 풀리나, 답을 치면 무슨 일이 일어나나 (허브 §9)
#   run.sh openings               그림마다 가장 좋은 첫 샷 (허브 §7)
#   run.sh first                  그림마다 첫 샷에 보이는 길과 그것이 되는 비율 (허브 §7)
#   run.sh lip [판 수]            구멍 턱: 걸쳐 보이다 난간에 튕겨 나온 공, 모서리와 옆 (M1 §7.9). 상대마다, 기본 600
#   run.sh foretold [판 수]       상대가 예고한 공을 정말 겨누나 (M1 §7.9). 상대마다, 기본 600
#   run.sh compare [판 수] [shape|nights]  안을 견줄 숫자. 안마다 데이터 폴더를 베껴 고치고 DATA 로 준다 (M1 §7.8)
#   run.sh catch                  세기마다 받기와 바로 넣기의 확률 (M1 §7.4)
#   run.sh again [판 수]          같은 판에서 같은 샷을 다시 고르는 비율, 고양이가 있을 때와 뺐을 때 (관문 A). 그림마다, 기본 600
#   run.sh play [상대] [씨앗]     한 판을 글로 본다. 상대는 Data/Rivals 의 이름, 없으면 보통끼리
#   run.sh time                   샷, 미리보기, 생각에 드는 때
#   run.sh print                  규칙과 봇의 지문. EditMode 의 PoolStampTests 와 같은 수여야 한다
#   run.sh stamp                  위의 표에서 기준이 있는 것을 모두 재어 도장(Editor/Data/PoolStamps.txt)을 쓴다
# DATA 를 주면 다른 폴더의 수치와 그림을 읽는다.
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
GAME="$(cd "$HERE/../.." && pwd)"
SCRIPTS="$GAME/Assets/_Project/Scripts"
OUT="${OUT:-$GAME/Builds/PoolRunner}"
DATA="${DATA:-$SCRIPTS/Editor/Data}"
WORK="${1:?human, plan, habits, nights, hard, evening, oneshots, openings, first, lip, foretold, compare, catch, again, play, time, print, stamp 가운데 하나}"
shift

# 화면을 쓰는 사람과 다른 일을 위해 코어 둘을 남긴다
CORES="$(getconf _NPROCESSORS_ONLN)"
export DOTNET_PROCESSOR_COUNT="${DOTNET_PROCESSOR_COUNT:-$((CORES > 3 ? CORES - 2 : 1))}"

mkdir -p "$OUT"
cat > "$OUT/PoolRunner.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net$(dotnet --version | cut -d. -f1).0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <InvariantGlobalization>true</InvariantGlobalization>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="$SCRIPTS/Runtime/Sim/**/*.cs" />
    <Compile Include="$SCRIPTS/Runtime/Bots/**/*.cs" />
    <Compile Include="$SCRIPTS/Editor/Report/**/*.cs" />
    <Compile Include="$HERE/*.cs" />
  </ItemGroup>
</Project>
XML
dotnet build "$OUT/PoolRunner.csproj" -c Release -o "$OUT/bin" -v quiet --nologo >&2
nice -n 5 dotnet "$OUT/bin/PoolRunner.dll" "$WORK" "$DATA" "$@"
