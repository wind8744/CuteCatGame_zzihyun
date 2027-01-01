#!/usr/bin/env bash
# CatPool 의 Sim 과 봇을 Unity 밖(.NET)에서 돌린다. 프로젝트 파일은 저장소가 무시하므로 부를 때마다 만든다.
# 쓰는 법: run.sh <일> [값 …]
#   run.sh human [판 수]          사람 대역의 표 (M1 §7.4). 그림마다의 판 수, 기본 4000
#   run.sh plan [판 수]           내다보는 봇의 표 (M1 §7.4). 그림마다, 기본 600
#   run.sh habits [판 수]         버릇, 앞발, 손의 배율마다 보통 솜씨가 이길 % (M1 §7.6 의 첫 줄)
#   run.sh nights [판 수]         열 판의 승률 (허브 §8.2)
#   run.sh hard [판 수] [배율]    진심인 열 판의 승률 (허브 §8.3). 배율을 안 주면 Hard.txt 의 것, 기본 600
#   run.sh evening [판 수]        첫 엔딩까지의 시간 (허브 §10.3). 상대마다, 기본 600
#   run.sh oneshots [stamp]       한 수 서른여섯과 오늘의 한 수 364 를 기준마다 다시 잰다 (허브 §9). stamp 를 주면 도장(Editor/Data/OneShotStamps.txt)도 쓴다
#   run.sh bake <묶음> <book|first|days> <수> <씨앗> <파일>  합격한 배치가 그만큼 모일 때까지 굽는다. 묶음은 OneShotKind 의 이름이다.
#                                 book 은 서른여섯의 후보, first 는 그 첫 문제(수업)의 후보, days 는 오늘의 한 수의 후보. 씨앗이 같으면 결과가 같다
#   run.sh sheet <파일> <몇째부터> <몇 개> <그림.svg>  후보의 배치와 답의 길을 한 장으로 그린다. png 로는 sips -s format png 가 바꾼다
#   run.sh keep <파일> <후보의 번호> <문제의 번호> <한마디>  고른 후보를 서른여섯의 그 번호로 적는다 (Editor/Data/OneShots)
#   run.sh book <몇째부터> <몇 개> <그림.svg>  고른 문제를 그린다. 0부터 35 가 서른여섯이고 그 뒤가 오늘의 한 수다
#   run.sh year <폴더> <씨앗>     폴더의 days_<묶음>.txt 일곱에서 오늘의 한 수 364 를 골라 Editor/Data/OneShotDays.txt 를 쓴다
#   run.sh openings               그림마다 가장 좋은 첫 샷 (허브 §7)
#   run.sh first                  그림마다 첫 샷에 보이는 길과 그것이 되는 비율 (허브 §7)
#   run.sh lip [판 수]            구멍 턱: 걸쳐 보이다 난간에 튕겨 나온 공, 모서리와 옆 (M1 §7.9). 상대마다, 기본 600
#   run.sh foretold [판 수]       상대가 예고한 공을 정말 겨누나 (M1 §7.9). 상대마다, 기본 600
#   run.sh lines [판 수]          칠판의 줄이 상대가 정말 하는 일과 맞나: 얼마나 자주 옮기고 먹고 막나 (허브 §11). 기본 4000
#   run.sh compare [판 수] [shape|nights]  안을 견줄 숫자. 안마다 데이터 폴더를 베껴 고치고 DATA 로 준다 (M1 §7.8)
#   run.sh catch                  세기마다 받기와 바로 넣기의 확률 (M1 §7.4)
#   run.sh again [판 수]          같은 판에서 같은 샷을 다시 고르는 비율, 고양이가 있을 때와 뺐을 때 (관문 A). 그림마다, 기본 600
#   run.sh play [상대] [씨앗]     한 판을 글로 본다. 상대는 Data/Rivals 의 이름, 없으면 보통끼리
#   run.sh time                   샷, 미리보기, 생각에 드는 때
#   run.sh print                  규칙과 봇의 지문. EditMode 의 PoolStampTests 와 같은 수여야 한다
#   run.sh stamp                  위의 표에서 기준이 있는 것을 모두 재어 도장(Editor/Data/PoolStamps.txt)을 쓴다
#   run.sh carom <일> [값 …]      옆 당구대의 일 (M2 §8 S1). 일은 아래 가운데 하나다
#     seats [판 수] [짝] [묶음]   자리의 힘과 먼저 친 쪽 (M2 §3.6). 짝마다, 기본 1000. 몇 분 걸린다. 짝은 Four.Normal 처럼 준다. 묶음 (기본 1) 을 바꾸면 다른 씨앗들이다
#     levels [판 수] [짝]         열여덟 칸의 승률, 상대 차례의 길이, 보기만 하는 몫 (M2 §4, §5.7). 칸마다, 기본 600. 모두 재면 십몇 분이고,
#                                 짝을 주면 (Four.Kkami, Three.Mochi.First) 이름이 그렇게 시작하는 것만 잰다
#     lessons                     연습 여섯을 가르친 대로와 아닌 대로 (M2 §5.8)
#     cost                        샷과 자리 고르기, 미리보기에 드는 때
#     weak [판 수]                놓친 샷을 세기만 얼마 올리면 점수였나 ("조금 약했다" 의 폭, M2 §5.9)
#     openings [씨앗 수]          연습에서 이어지는 첫 판의 씨앗 (M2 §5.8). 초보의 손이 첫 샷을 가장 잘 넣는 것들
#     firstmatch [판 수]          그 씨앗으로 연 첫 판의 승률과, 아무 씨앗으로 연 것 (M2 §5.8). 기본 1000
#     proto [샷 수]               시험판(Tools/CaromProto)과 같은 샷을 굴려 판정을 견준다. node 가 있어야 한다. 기본 20000
#     print | stamp               지문 | 기준이 있는 것을 모두 재어 도장(Editor/Data/Carom/CaromStamps.txt)을 쓴다
# DATA 를 주면 다른 폴더의 수치와 그림을 읽는다.
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
GAME="$(cd "$HERE/../.." && pwd)"
SCRIPTS="$GAME/Assets/_Project/Scripts"
OUT="${OUT:-$GAME/Builds/PoolRunner}"
DATA="${DATA:-$SCRIPTS/Editor/Data}"
WORK="${1:?human, plan, habits, nights, hard, evening, oneshots, bake, sheet, keep, book, year, openings, first, lip, foretold, lines, compare, catch, again, play, time, print, stamp, carom 가운데 하나}"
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
if [ "$WORK" = carom ] && [ "${1:-}" = proto ]; then
  for mode in 4:Four 3:Three; do
    node "$HERE/../CaromProto/shots.js" "${mode%%:*}" "${2:-20000}" > "$OUT/proto.txt"
    dotnet "$OUT/bin/PoolRunner.dll" carom "$DATA" proto "${mode#*:}" "$OUT/proto.txt"
  done
  exit
fi
nice -n 5 dotnet "$OUT/bin/PoolRunner.dll" "$WORK" "$DATA" "$@"
