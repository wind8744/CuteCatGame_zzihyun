using UnityEngine;

namespace CatGames.CatVillage.Data
{
    /// <summary>
    /// 두 엄지 조작(M10d)의 수치: 떠 있는 조이스틱의 구역·반지름·데드존, 자유 이동의 몸 반지름·모서리 넘기기·줄 맞춤, 바라보는 방향의 히스테리시스, 멈춘 뒤 칸을 차지하기까지의 시간, 낚시 중 줄을 거두는 밀기 시간, 멈춘 뒤 곁의 동반이 대상이 되기까지의 시간, 동작 버튼의 크기, 대상 표시(꺾쇠)의 여백·숨쉬기·튐.
    /// 화면 길이는 캔버스 단위(1920 × 1080 기준, 가장 작은 폰 667 × 375 pt 에서 1 단위 ≈ 0.35 pt)다. 칸 길이는 칸 단위다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_ControlSettings_New", menuName = "CatGames/CatVillage/Control Settings")]
    public sealed class ControlSettings : ScriptableObject
    {
        [SerializeField, Range(0.2f, 0.6f)] private float _stickZoneWidth = 0.45f;
        [SerializeField, Range(0f, 0.4f)] private float _stickZoneTopInset = 0.16f;
        [SerializeField, Min(40f)] private float _stickRadius = 170f;
        [SerializeField, Range(0f, 0.5f)] private float _stickDeadZone = 0.12f;
        [SerializeField, Range(0.1f, 0.49f)] private float _bodyRadius = 0.3f;
        [SerializeField, Range(0f, 0.49f)] private float _cornerSlip = 0.35f;
        [SerializeField, Range(0f, 2f)] private float _lineAlign = 0.5f;
        [SerializeField, Range(0f, 30f)] private float _facingHysteresisDegrees = 10f;
        [SerializeField, Range(0f, 20f)] private float _headingHysteresisDegrees = 6f;
        [SerializeField, Range(0f, 1f)] private float _targetStickCells = 0.3f;
        [SerializeField, Range(0f, 2f)] private float _playerClaimDelaySeconds = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _reelSteerSeconds = 0.2f;
        [SerializeField, Range(0.1f, 2f)] private float _companionOfferSeconds = 0.5f;
        [SerializeField, Range(0.1f, 2f)] private float _loadRepeatSeconds = 0.4f;
        [SerializeField, Range(0f, 2f)] private float _loadAfterCollectSeconds = 0.35f;
        [SerializeField, Range(0.1f, 1f)] private float _softOfferAlpha = 0.55f;
        [SerializeField, Min(88f)] private float _actionButtonSize = 200f;
        [SerializeField, Min(88f)] private float _actionButtonHitSize = 250f;
        [Tooltip("How much the action button grows when the guide points it out before the first press.")]
        [SerializeField, Min(1f)] private float _nudgePopScale = 1.14f;
        [SerializeField, Min(0.05f)] private float _nudgePopSeconds = 0.6f;

        [Header("Target mark (cells)")]
        [SerializeField, Range(0f, 0.5f)] private float _markPadding = 0.04f;
        [SerializeField, Range(0f, 0.2f)] private float _markPulseDistance = 0.03f;
        [SerializeField, Min(0.1f)] private float _markPulseSeconds = 1.2f;
        [SerializeField, Range(0f, 0.5f)] private float _markPopDistance = 0.12f;
        [SerializeField, Min(0.01f)] private float _markPopSeconds = 0.18f;
        [SerializeField, Range(0f, 1f)] private float _cameraHudMargin = 0.35f;
        [SerializeField, Range(0f, 4f)] private float _cameraHudBlend = 1.5f;
        [SerializeField, Range(0f, 0.5f)] private float _markPicturePadding = 0.14f;
        [Tooltip("Shortest side of the mark around small targets.")]
        [SerializeField, Range(0f, 1f)] private float _markMinSide = 0.8f;
        [SerializeField, Range(0f, 0.4f)] private float _cameraTopBand = 0.14f;

        [Header("Room frame (M10g)")]
        [Tooltip("Off: a room smaller than the screen sits in the middle, as before M10g.")]
        [SerializeField] private bool _isRoomFramed = true;
        [Tooltip("How far below the top edge of the room's grid the tallest station mark ends (cells).")]
        [SerializeField, Range(0f, 1f)] private float _roomMarkDrop = 0.2f;
        [Tooltip("How much of the room's outer wall column may slide out of the Safe Area when the room moves away from the controls (cells).")]
        [SerializeField, Range(0f, 1f)] private float _roomWallSlack;

        [Header("Feedback (M10d R2)")]
        [SerializeField, Range(0f, 30f)] private float _refuseTiltDegrees = 10f;
        [SerializeField, Min(0.05f)] private float _refuseTiltSeconds = 0.32f;
        [SerializeField, Range(0f, 0.3f)] private float _workBumpHeight = 0.06f;
        [SerializeField, Min(0.05f)] private float _workBumpSeconds = 0.16f;
        [SerializeField, Min(0.05f)] private float _workBitSeconds = 0.2f;
        [SerializeField, Range(0f, 1f)] private float _workBitRise = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _stickHintAlpha = 0.5f;
        [SerializeField, Min(0f)] private float _stickHintBounceDistance = 36f;
        [SerializeField, Min(0.05f)] private float _stickHintBounceSeconds = 0.35f;
        [SerializeField, Min(0f)] private float _stickHintInset = 70f;
        [Tooltip("A finger that leaves the stick zone sooner than this without pushing the stick was a tap on the world.")]
        [SerializeField, Min(0.05f)] private float _stickTapSeconds = 0.3f;

        [Header("Rest on walkable furniture (M10h)")]
        [Tooltip("Seconds of standing still, with no finger or key down, before the cat curls up on a rug or pillow.")]
        [SerializeField, Min(0.5f)] private float _restDelaySeconds = 2.5f;
        [Tooltip("Seconds the cat takes to hop to the middle of the furniture as it curls up.")]
        [SerializeField, Min(0.05f)] private float _restSettleSeconds = 0.25f;
        [Tooltip("Hop on waking. Drawn over the walk or the action, never before it.")]
        [SerializeField, Min(0.05f)] private float _restWakeSeconds = 0.16f;
        [Tooltip("Height of both hops (cat body units, like the work bump).")]
        [SerializeField, Range(0f, 0.5f)] private float _restHopHeight = 0.12f;

        [Header("Stick over the cat (M10d R3)")]
        [SerializeField, Range(0f, 1f)] private float _stickCoverAlpha = 0.3f;
        [SerializeField, Range(0f, 1.5f)] private float _stickCoverHeight = 0.6f;

        /// <summary>조이스틱을 댈 수 있는 구역의 너비 (화면 너비에 대한 비율, 왼쪽부터).</summary>
        public float StickZoneWidth => _stickZoneWidth;

        /// <summary>조이스틱 구역에서 뺀 위쪽 띠의 높이 (화면 높이에 대한 비율). 시계·재화 줄을 누를 때 조이스틱이 생기지 않게 한다.</summary>
        public float StickZoneTopInset => _stickZoneTopInset;

        /// <summary>조이스틱 원판의 반지름이자 최대 끌기 거리 (캔버스 단위). 손가락이 이보다 멀어지면 원판이 따라온다.</summary>
        public float StickRadius => _stickRadius;

        /// <summary>반지름에 대한 데드존의 비율. 이 안의 끌기는 0 이다 (엄지가 닿기만 한 것).</summary>
        public float StickDeadZone => _stickDeadZone;

        /// <summary>고양이 몸의 반지름 (칸). 몸은 이 반지름의 정사각형으로 막힌 칸과 부딪는다. 0.5 보다 작아야 한 칸 폭 길을 지난다.</summary>
        public float BodyRadius => _bodyRadius;

        /// <summary>곧게 가다 모서리에 이만큼(칸) 이하로 걸리면 옆으로 밀어 지나가게 한다. 0 이면 끈다.</summary>
        public float CornerSlip => _cornerSlip;

        /// <summary>가로·세로로 곧게 걸을 때 걸은 거리에 이 배율을 곱한 만큼 칸 가운데 줄 쪽으로 당긴다. 0 이면 끈다.</summary>
        public float LineAlign => _lineAlign;

        /// <summary>바라보는 방향(넷)을 바꾸기 전에 지금 방향의 사분면을 양쪽으로 넓히는 각 (도). 대각선에서 방향이 깜빡이지 않게 한다.</summary>
        public float FacingHysteresisDegrees => _facingHysteresisDegrees;

        /// <summary>
        /// 걷는 여덟 방향을 바꾸기 전에 지금 방향의 칸(±22.5°)을 양쪽으로 넓히는 각 (도). 두 방향의 경계에서 엄지가 떨려도 지그재그로 걷지 않게 한다.
        /// </summary>
        public float HeadingHysteresisDegrees => _headingHysteresisDegrees;

        /// <summary>동작 버튼이 이웃에서 고른 대상을, 가장 가까운 이웃보다 이 거리(칸)까지 멀어져도 붙든다. 같은 거리의 둘 사이에서 걸을 때 깜빡이지 않게 한다.</summary>
        public float TargetStickCells => _targetStickCells;

        /// <summary>
        /// 조종하던 고양이가 멈춘 뒤 이만큼(초, 게임 시간) 서 있어야 그 칸을 차지한 것으로 친다 (그 칸의 주민·애완동물이 비킨다).
        /// 지나가는 고양이마다 주민이 비켜 마을이 부산해지지 않게 한다.
        /// </summary>
        public float PlayerClaimDelaySeconds => _playerClaimDelaySeconds;

        /// <summary>낚시 중에 조이스틱을 이만큼(초, 게임 시간) 넘게 밀어야 줄을 거두고 걷는다. 엄지가 스친 것으로 물고기를 놓치지 않게 한다.</summary>
        public float ReelSteerSeconds => _reelSteerSeconds;

        /// <summary>
        /// 멈춰 서서 동작 버튼에 아무 제안이 없는 채 이만큼(초) 지나면 곁의 함께 다니는 애완동물이 맨 마지막 대상이 된다 (M11b S15 "멈추면 대상").
        /// 짧게 끊어 걸을 때 표시가 깜빡이지 않고, 도착하자마자 누른 것이 애완동물에게 가지 않을 만큼이다 (0.3–0.8 사이에서 느낌으로 맞춘다).
        /// </summary>
        public float CompanionOfferSeconds => _companionOfferSeconds;

        /// <summary>
        /// 공방의 설비에 넣기를 누른 채 쥐고 있으면 이만큼(실제 시간, 초)마다 하나씩 더 넣는다 (M11b S18). 짧게 누른 손이 둘을 넣지 않을 만큼 길고,
        /// 넣다가 원하는 수에서 뗄 수 있을 만큼 느리다 (날것을 남길 수 있다).
        /// </summary>
        public float LoadRepeatSeconds => _loadRepeatSeconds;

        /// <summary>
        /// 공방의 설비에서 꺼낸 누름 뒤, 손을 떼고 이만큼(실제 시간, 초) 지나야 그 설비의 넣기가 제안이 된다 (M11b S18).
        /// 다 된 것을 연달아 눌러 꺼내던 손이 방금 꺼낸 것을 도로 넣지 않는다.
        /// </summary>
        public float LoadAfterCollectSeconds => _loadAfterCollectSeconds;

        /// <summary>
        /// 옅은 제안 (ActionOffer.IsSoft: 멈춰 서 있어 뜬 곁의 동반, 곁의 설비로 돌아서기, 오늘 손길을 받은 목장 동물) 의 대상 꺾쇠와 버튼 그림에 곱하는 비침 (M11b S18).
        /// 보통의 제안보다 한 단계 옅고, 할 일이 없을 때의 흐린 발바닥보다는 또렷하다.
        /// </summary>
        public float SoftOfferAlpha => _softOfferAlpha;

        /// <summary>안내가 첫 누름을 알릴 때 동작 버튼의 그림이 커졌다 돌아오는 배율 (M10f S4).</summary>
        public float NudgePopScale => _nudgePopScale;

        /// <summary>위의 튐 (두 번) 이 걸리는 실제 시간 (초).</summary>
        public float NudgePopSeconds => _nudgePopSeconds;

        /// <summary>동작 버튼 그림의 지름 (캔버스 단위).</summary>
        public float ActionButtonSize => _actionButtonSize;

        /// <summary>동작 버튼을 누르는 영역의 지름 (캔버스 단위). 그림보다 크다.</summary>
        public float ActionButtonHitSize => _actionButtonHitSize;

        /// <summary>대상 표시의 꺾쇠가 감싼 범위(칸이나 그림)의 모서리에서 바깥으로 떨어진 거리 (칸).</summary>
        public float MarkPadding => _markPadding;

        /// <summary>꺾쇠가 숨쉬듯 벌어졌다 오므라드는 폭 (칸). 0 이면 가만히 있다.</summary>
        public float MarkPulseDistance => _markPulseDistance;

        /// <summary>숨쉬기 한 번의 시간 (초, 실제 시간).</summary>
        public float MarkPulseSeconds => _markPulseSeconds;

        /// <summary>대상이 바뀌거나 동작 버튼이 일을 할 때 꺾쇠가 한 번 튀는 폭 (칸).</summary>
        public float MarkPopDistance => _markPopDistance;

        /// <summary>한 번 튀는 시간 (초, 실제 시간).</summary>
        public float MarkPopSeconds => _markPopSeconds;

        /// <summary>
        /// 고양이가 오른쪽 아래 조작 뭉치(HudCornerChanged) 밑으로 들어가면 카메라가 지역 밖까지 내려가 고양이의 중심을 뭉치의 윗변에서 이만큼(칸) 위에 둔다 (M10d S6a).
        /// 뭉치의 왼변보다 이만큼 왼쪽부터 그렇게 한다. 0 이면 중심이 뭉치의 가장자리에 걸쳐도 된다.
        /// </summary>
        public float CameraHudMargin => _cameraHudMargin;

        /// <summary>
        /// 조작 뭉치의 안쪽 변(여백 포함)에서 이만큼(칸) 바깥부터 카메라가 내려가기 시작해 그 변에서 다 내려간다 (M11 R1).
        /// 0 이면 변을 넘는 순간에 한꺼번에 내려간다: 화면의 아래쪽에 치우친 고양이가 뭉치 쪽으로 걸어 들어갈 때 카메라가 튄다.
        /// </summary>
        public float CameraHudBlend => _cameraHudBlend;

        /// <summary>그림이 있는 고양이 대상(주민, 애완동물, 목장 동물)의 꺾쇠가 실루엣의 경계에서 바깥으로 떨어진 거리 (칸). 꺾쇠의 팔이 귀·꼬리에 닿지 않게 칸보다 넉넉하다.</summary>
        public float MarkPicturePadding => _markPicturePadding;

        /// <summary>대상 표시의 한 변의 가장 짧은 길이 (칸, 여백 포함). 작은 동물을 감쌀 때 꺾쇠끼리 붙지 않는다.</summary>
        public float MarkMinSide => _markMinSide;

        /// <summary>화면 위 HUD 띠(시계·재화 줄)의 높이 (화면 높이에 대한 비율). 대상 꺾쇠가 이 띠에 들어가면 카메라가 지역 위 가장자리를 넘어서라도 올라간다.</summary>
        public float CameraTopBand => _cameraTopBand;

        /// <summary>
        /// 화면보다 작은 방 (실내 지역) 을 위 HUD 띠에 맞추고 조작 뭉치의 반대쪽으로 붙인다 (M10g, 결정 205). 끄면 M10g 전처럼 화면의 가운데에 둔다.
        /// </summary>
        public bool IsRoomFramed => _isRoomFramed;

        /// <summary>
        /// 방의 북쪽 줄에 선 시설의 꺾쇠 가운데 가장 높은 것의 윗변이 격자의 윗변에서 내려온 거리 (칸). 방의 화면은 그 윗변이 위 HUD 띠(CameraTopBand)의 아랫변에 오게 선다:
        /// 어느 시설을 겨눠도 카메라가 오르지 않는다. 시설 그림의 키가 바뀌면 함께 고친다 (시험이 지킨다).
        /// </summary>
        public float RoomMarkDrop => _roomMarkDrop;

        /// <summary>
        /// 방을 조작 뭉치의 반대쪽으로 붙일 때 방의 바깥 열 (벽) 이 Safe Area 밖으로 나가도 되는 폭 (칸). 0 이면 격자의 끝이 Safe Area 의 끝에서 멈춘다.
        /// </summary>
        public float RoomWallSlack => _roomWallSlack;

        /// <summary>동작 버튼을 눌렀는데 할 일이 없거나 거절됐을 때 고양이가 갸웃하는 기울기 (도).</summary>
        public float RefuseTiltDegrees => _refuseTiltDegrees;

        /// <summary>갸웃 한 번의 시간 (초).</summary>
        public float RefuseTiltSeconds => _refuseTiltSeconds;

        /// <summary>밭일 한 칸마다 고양이가 통 튀는 높이 (칸). 걷기는 끊지 않는다.</summary>
        public float WorkBumpHeight => _workBumpHeight;

        /// <summary>통 튐 한 번의 시간 (초).</summary>
        public float WorkBumpSeconds => _workBumpSeconds;

        /// <summary>밭일 한 칸마다 튀는 흙·물 조각이 보이는 시간 (초).</summary>
        public float WorkBitSeconds => _workBitSeconds;

        /// <summary>흙·물 조각이 그동안 떠오르는 높이 (칸).</summary>
        public float WorkBitRise => _workBitRise;

        /// <summary>
        /// 밟는 가구 (깔개, 캣닙 쿠션) 위에 아무것도 누르지 않고 이만큼 (초, 게임 시간) 서 있으면 고양이가 웅크려 쉰다 (M10h).
        /// 알림이 떠 있는 1.5초보다 길고 늦은 힌트의 20초보다 짧다. 어떤 입력이든 그 프레임에 깨므로 일찍 눕는 값이 싸다.
        /// </summary>
        public float RestDelaySeconds => _restDelaySeconds;

        /// <summary>웅크리면서 가구의 가운데로 옮겨 앉는 시간 (초).</summary>
        public float RestSettleSeconds => _restSettleSeconds;

        /// <summary>쉬다 깰 때 통 튀는 시간 (초). 걷기와 동작 위에 겹쳐 그릴 뿐 기다리게 하지 않는다.</summary>
        public float RestWakeSeconds => _restWakeSeconds;

        /// <summary>웅크릴 때와 깰 때 통 튀는 높이 (고양이 몸의 단위).</summary>
        public float RestHopHeight => _restHopHeight;

        /// <summary>처음 걷기 전에 조이스틱의 쉬는 자리에 보이는 흐린 원판의 비침.</summary>
        public float StickHintAlpha => _stickHintAlpha;

        /// <summary>빈 월드를 누르면 쉬는 자리의 원판이 한 번 튀는 높이 (캔버스 단위).</summary>
        public float StickHintBounceDistance => _stickHintBounceDistance;

        /// <summary>원판이 한 번 튀는 시간 (초, 실제 시간).</summary>
        public float StickHintBounceSeconds => _stickHintBounceSeconds;

        /// <summary>쉬는 자리 원판의 가장자리가 조이스틱 구역의 아래·바깥 모서리(Safe Area 안)에서 떨어진 거리 (캔버스 단위).</summary>
        public float StickHintInset => _stickHintInset;

        /// <summary>조이스틱 구역에 댄 손가락이 스틱을 밀지 않고 이 시간 (초, 실제 시간) 안에 떨어지면 월드를 누른 것이다.</summary>
        public float StickTapSeconds => _stickTapSeconds;

        /// <summary>
        /// 조이스틱 원판(진짜 원판과 첫 만남의 쉬는 자리 원판)이 고양이를 덮을 때 곱하는 비침 (M10d R3). 쉬는 자리 원판은 그동안 발바닥도 숨긴다.
        /// 구석에 선 고양이가 원판 밑에 깔려 안 보이지 않게 한다 (카메라는 그대로다: 원판은 잠깐 보이거나 손가락 자리라 카메라를 흔들 까닭이 없다).
        /// </summary>
        public float StickCoverAlpha => _stickCoverAlpha;

        /// <summary>원판이 고양이를 덮는지 볼 때 쓰는 고양이 몸의 가운데 높이 (발에서 칸 단위).</summary>
        public float StickCoverHeight => _stickCoverHeight;
    }
}
