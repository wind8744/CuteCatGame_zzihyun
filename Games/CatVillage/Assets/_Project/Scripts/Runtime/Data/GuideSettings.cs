using System;
using UnityEngine;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Data
{
    /// <summary>안내의 목표 표와 수치 (M10f). 줄을 빼면 그 목표가 없는 안내가 된다: 판정과 저장은 그대로다. 시간은 모두 실제 시간(초)이고, 크기와 거리는 캔버스 단위(1920 × 1080 기준)다.</summary>
    [CreateAssetMenu(fileName = "SO_GuideSettings_New", menuName = "CatGames/CatVillage/Guide Settings")]
    public sealed class GuideSettings : ScriptableObject
    {
        [Tooltip("From the top, the first goal that can be done now and is not done yet is shown.")]
        [SerializeField] private GuideGoal[] _goals = Array.Empty<GuideGoal>();

        [Header("Pictures of the states that are not rows")]
        [SerializeField] private ActionKind _makeRoomPicture = ActionKind.Ship;
        [SerializeField] private ActionKind _findGoodsPicture = ActionKind.Forage;

        [Header("Pointer")]
        [Tooltip("A moving target is reported again once it moved this far (world units).")]
        [SerializeField, Min(0.01f)] private float _pointerStep = 0.25f;
        [Tooltip("Another cell takes over the pointer only when it is closer by this many cells.")]
        [SerializeField, Min(0f)] private float _pointerSwitchCells = 1f;

        [Header("Goal plate")]
        [Tooltip("How long the paw stamp stays before the next goal takes the plate.")]
        [SerializeField, Min(0f)] private float _stampSeconds = 1.1f;
        [Tooltip("How long the last words stay on the plate.")]
        [SerializeField, Min(0f)] private float _farewellSeconds = 6f;
        [SerializeField, Min(1f)] private float _stampScale = 1.5f;
        [Tooltip("The small pop when the count goes up or a new goal appears.")]
        [SerializeField, Min(1f)] private float _countScale = 1.2f;
        [SerializeField, Min(0.01f)] private float _popSeconds = 0.3f;

        [Header("Pointer look")]
        [Tooltip("The pointer always stays for this many goals from the top. Later goals show it only for a moment.")]
        [SerializeField, Min(0)] private int _steadyGoals = 5;
        [SerializeField, Min(0f)] private float _pointerSeconds = 6f;
        [SerializeField, Min(0.01f)] private float _pointerFadeSeconds = 0.2f;
        [Tooltip("Gap between the target's picture and the tip of the pointer.")]
        [SerializeField, Min(0f)] private float _pointerGap = 10f;
        [Tooltip("The pointer never leaves this frame inside the safe area: x sides, y bottom, z top.")]
        [SerializeField] private Vector3 _pointerFrame = new Vector3(24f, 280f, 184f);
        [Tooltip("A target closer to the safe edge than this (or under the top bar) counts as off screen.")]
        [SerializeField] private Vector3 _targetFrame = new Vector3(40f, 110f, 112f);
        [Tooltip("Indoors the camera never scrolls: the pointer may come down to the door at the bottom edge. Same axes as the pointer frame.")]
        [SerializeField] private Vector3 _roomPointerFrame = new Vector3(24f, 24f, 184f);
        [Tooltip("Indoors a target counts as on screen while the top of its picture is inside this frame (x sides, y bottom, z top).")]
        [SerializeField] private Vector3 _roomTargetFrame = new Vector3(40f, 0f, 112f);
        [Tooltip("Indoors the goal plate shows its words for this long after the room was entered, the goal changed or the plate was pressed. Then only the picture and the count stay.")]
        [SerializeField, Min(0f)] private float _roomGoalSeconds = 4f;
        [Tooltip("How long the goal plate takes to fold to the picture and back.")]
        [SerializeField, Min(0.01f)] private float _goalFoldSeconds = 0.2f;
        [Tooltip("How long the folded goal plate waits after it stopped covering the aimed thing before it opens again.")]
        [SerializeField, Min(0f)] private float _goalUnfoldSeconds = 0.5f;
        [SerializeField, Min(0f)] private float _hopHeight = 12f;
        [SerializeField, Min(0.01f)] private float _hopSeconds = 0.32f;
        [SerializeField, Min(0.01f)] private float _hopPeriod = 1.3f;

        [Header("Late hints")]
        [Tooltip("No progress for this long: one line and the pointer. Doubles each time until the goal changes.")]
        [SerializeField, Min(1f)] private float _hintIdleSeconds = 20f;
        [SerializeField, Min(1)] private int _hintRefusals = 3;
        [SerializeField, Min(0.1f)] private float _hintRefusalSeconds = 6f;
        [Tooltip("Frames longer than this (the app was away) are not counted.")]
        [SerializeField, Min(0.05f)] private float _longFrameSeconds = 0.5f;
        [Tooltip("Before the first press (or step) ever, the button (or the stick) hops each time this long passes.")]
        [SerializeField, Min(0.5f)] private float _nudgeSeconds = 4f;

        [Header("One line at the first meeting")]
        [Tooltip("When several wait, the upper one is said first.")]
        [SerializeField] private GuideLine[] _lines = Array.Empty<GuideLine>();
        [Tooltip("From one line being read to the next one.")]
        [SerializeField, Min(0f)] private float _lineGapSeconds = 20f;
        [Tooltip("A line that was covered sooner than this was not read and comes again.")]
        [SerializeField, Min(0f)] private float _lineReadSeconds = 2.5f;
        [Tooltip("A line about something that just happened is only said this close to where it happened (cells).")]
        [SerializeField, Min(0f)] private float _lineReachCells = 6f;
        [Tooltip("No lines on day 1, and none while a first-day goal is still shown up to this day. Later they come anyway: someone who never ships still meets neighbors.")]
        [SerializeField, Min(1)] private int _lineHoldDays = 2;
        [Tooltip("Fewer spare seeds than this are not worth opening a second field in another region.")]
        [SerializeField, Min(1)] private int _spareSeeds = 6;
        [Tooltip("The same field job pressed one cell at a time this many times in a row.")]
        [SerializeField, Min(2)] private int _repeatPresses = 3;

        /// <summary>목표의 수.</summary>
        public int GoalCount => _goals.Length;

        /// <summary>움직이는 대상의 자리를 다시 알리는 거리 (월드 단위).</summary>
        public float PointerStep => _pointerStep;

        /// <summary>가리키던 칸을 버리고 더 가까운 칸으로 옮기는 거리 차 (칸). 두 칸 사이에 서도 가리킴이 떨리지 않는다.</summary>
        public float PointerSwitchCells => _pointerSwitchCells;

        /// <summary>발바닥 도장이 다음 목표에 자리를 내줄 때까지.</summary>
        public float StampSeconds => _stampSeconds;

        /// <summary>끝의 인사가 떠 있는 시간. 그 뒤로 목표 판은 다시 뜨지 않는다.</summary>
        public float FarewellSeconds => _farewellSeconds;

        /// <summary>도장이 찍힐 때 그림이 커졌다 돌아오는 배율.</summary>
        public float StampScale => _stampScale;

        /// <summary>수가 늘거나 새 목표가 나올 때의 작은 배율.</summary>
        public float CountScale => _countScale;

        /// <summary>한 번 커졌다 돌아오는 시간.</summary>
        public float PopSeconds => _popSeconds;

        /// <summary>목표가 바뀌거나 지역에 들어오거나 막혔을 때 가리킴이 보이는 시간.</summary>
        public float PointerSeconds => _pointerSeconds;

        /// <summary>가리킴이 나타나고 사라지는 시간. 화면 안팎을 오갈 때 자리를 옮기는 시간이기도 하다.</summary>
        public float PointerFadeSeconds => _pointerFadeSeconds;

        /// <summary>대상의 그림과 가리킴 사이의 틈.</summary>
        public float PointerGap => _pointerGap;

        /// <summary>가리킴 전체가 머무는 틀: Safe Area 의 좌우(x), 아래(y), 위(z)에서의 거리. 위 띠와 목표 판, 조작 뭉치, 안내 판을 피한다.</summary>
        public Vector3 PointerFrame => _pointerFrame;

        /// <summary>대상이 이 틀 안에 있으면 화면 안이다 (좌우 x, 아래 y, 위 z). 밖이면 가리킴이 가장자리에 선다.</summary>
        public Vector3 TargetFrame => _targetFrame;

        /// <summary>
        /// 실내에서 가리킴이 머무는 틀 (M10g). 실내의 카메라는 방의 틀에 멈춰 있어 화면 아랫변의 문이 끝내 올라오지 않는다:
        /// 가리킴이 문의 바로 위까지 내려오게 아래 여백을 좁힌다. 조작 뭉치는 가리킴이 따로 비킨다 (HudCornerChanged).
        /// </summary>
        public Vector3 RoomPointerFrame => _roomPointerFrame;

        /// <summary>실내에서 대상이 화면 안인 틀 (M10g). 대상의 가운데가 아니라 그림의 윗변 (가리킴이 닿는 곳) 으로 본다: 문 칸의 가운데는 홈 막대의 여백 밑이어도 깔개의 윗변은 보인다.</summary>
        public Vector3 RoomTargetFrame => _roomTargetFrame;

        /// <summary>실내에서 목표 판이 글을 펴고 있는 시간 (M10g). 들어선 뒤, 목표가 바뀐 뒤, 판을 누른 뒤에 이만큼 펴고 그 뒤에는 그림과 수만 남는다 (북쪽 줄의 시설을 덮지 않는다).</summary>
        public float RoomGoalSeconds => _roomGoalSeconds;

        /// <summary>목표 판이 접히고 펴지는 시간.</summary>
        public float GoalFoldSeconds => _goalFoldSeconds;

        /// <summary>겨눈 것을 덮어 접힌 목표 판이, 더는 덮지 않게 된 뒤 다시 펴기까지 기다리는 시간 (M10g 재리뷰). 걸음마다 접혔다 펴지며 깜박이지 않게 한다.</summary>
        public float GoalUnfoldSeconds => _goalUnfoldSeconds;

        /// <summary>가리킴이 통 튀는 높이.</summary>
        public float HopHeight => _hopHeight;

        /// <summary>한 번 튀는 시간.</summary>
        public float HopSeconds => _hopSeconds;

        /// <summary>튀는 간격.</summary>
        public float HopPeriod => _hopPeriod;

        /// <summary>진전이 이만큼 없으면 늦은 힌트를 준다.</summary>
        public float HintIdleSeconds => _hintIdleSeconds;

        /// <summary>HintRefusalSeconds 안의 빈 누름이 이만큼이면 바로 준다.</summary>
        public int HintRefusals => _hintRefusals;

        /// <summary>빈 누름을 함께 세는 시간.</summary>
        public float HintRefusalSeconds => _hintRefusalSeconds;

        /// <summary>이보다 긴 프레임은 앱이 자리를 비운 것이라 세지 않는다.</summary>
        public float LongFrameSeconds => _longFrameSeconds;

        /// <summary>첫 누름과 첫 걸음 전에 버튼과 스틱이 튀는 간격.</summary>
        public float NudgeSeconds => _nudgeSeconds;

        /// <summary>첫 만남의 한 줄의 수.</summary>
        public int LineCount => _lines.Length;

        /// <summary>한 줄을 읽은 뒤 다음 줄까지 (초).</summary>
        public float LineGapSeconds => _lineGapSeconds;

        /// <summary>한 줄이 이만큼 (초) 떠 있었으면 읽은 것이다. 못 채우고 덮이면 다시 뜬다. 공방의 안내들의 값 (GameSettings.HintMinSeconds) 과 따로다.</summary>
        public float LineReadSeconds => _lineReadSeconds;

        /// <summary>일어난 일에 붙은 한 줄은 그 일이 일어난 자리에서 이만큼 (칸) 안에 있을 때만 뜬다. 그 지역을 떠나면 버린다.</summary>
        public float LineReachCells => _lineReachCells;

        /// <summary>집의 밭에 다 심고도 이만큼 남아야 다른 지역의 빈 흙으로 보낸다. 거기에도 날마다 물을 주러 가야 한다.</summary>
        public int SpareSeeds => _spareSeeds;

        /// <summary>첫날의 목표가 남아 있으면 이 날까지는 한 줄을 미룬다. 첫날에는 늘 미룬다.</summary>
        public int LineHoldDays => _lineHoldDays;

        /// <summary>같은 밭일을 이만큼 잇따라 한 칸씩 따로 누르면 이어서 하는 법을 말한다.</summary>
        public int RepeatPresses => _repeatPresses;

        /// <summary>
        /// 가리킴이 늘 보이는 목표면 true: 표의 앞쪽 몇 줄 (첫날의 흐름)과, 막혀서 잠깐 바뀐 두 상태 (가방 비우기, 팔 것 모으기). 할당이 없다.
        /// 두 상태는 다른 할 일이 없을 때만 나온다. 밭에서 상자까지는 PointerSeconds 보다 오래 걸려, 숨기면 가는 길에 갈 곳을 잃는다 (S5 의 자동 주행).
        /// </summary>
        public bool IsSteady(GuideGoalKind kind)
        {
            if (kind == GuideGoalKind.MakeRoom || kind == GuideGoalKind.FindGoods)
            {
                return true;
            }

            for (int i = 0; i < _steadyGoals && i < _goals.Length; i++)
            {
                if (_goals[i].Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>index 번째 목표. 보이는 차례다.</summary>
        public GuideGoal GetGoal(int index)
        {
            return _goals[index];
        }

        /// <summary>index 번째 한 줄. 위의 것이 먼저다.</summary>
        public GuideLine GetGuideLine(int index)
        {
            return _lines[index];
        }

        /// <summary>표의 줄이 아닌 상태(가방 비우기, 팔 것 모으기)의 그림. 그 밖에는 None 이다.</summary>
        public ActionKind GetStatePicture(GuideGoalKind kind)
        {
            switch (kind)
            {
                case GuideGoalKind.MakeRoom:
                    return _makeRoomPicture;
                case GuideGoalKind.FindGoods:
                    return _findGoodsPicture;
                default:
                    return ActionKind.None;
            }
        }
    }
}
