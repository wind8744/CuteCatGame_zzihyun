using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 대상을 부드럽게 따라가되 지역 밖이 보이지 않도록 범위를 제한한다.
    /// 지역에 흙(밭)이 있고 대상이 그 가까이(위아래로 GameSettings.FarmCameraRange, 좌우로 FarmCameraSideRange)에 있으면 흙 전체가 HUD 띠 사이에 보이는 쪽으로 치우친다.
    /// 그 바깥(FarmCameraBlend, FarmCameraSideBlend)에서는 붙드는 테두리에서의 치우침을 거리에 따라 줄인다 (M11 R1). 대상은 언제나 보이고, 치우침 때문에 화면 좌우 끝(CameraSideKeep)으로 밀리지 않는다.
    /// 대상이 오른쪽 아래 조작 뭉치(HudCornerChanged) 밑으로 들어가면 지역의 아래 가장자리를 넘어서라도 카메라를 내려 대상을 뭉치 위에 둔다 (M10d S6a).
    /// 뭉치의 자리는 HUD 가 버스로 알린다 (화면비·Safe Area 마다 다르다, 좌우 반전이면 왼쪽 아래다). 멈춘 카메라가 고양이를 버튼 밑에 숨기지 않게 한다.
    /// 뭉치를 한 사각형이 아니라 버튼마다의 그림으로 본다 (M10g 고침): 지도 버튼 곁의 고양이는 지도 버튼의 높이만큼만 올린다 (전에는 가장 높은 동작 버튼의 누르는 영역만큼 올렸다).
    /// 동작 버튼의 대상 꺾쇠(ActionTargetMark)가 화면 위 HUD 띠(ControlSettings.CameraTopBand)에 들어가면 지역 위 가장자리를 넘어서라도 카메라를 올린다 (M10d R2: 집 북쪽 시설 줄). 꺾쇠보다 높이 뜨는 먹이 말풍선(PetFoodBubble)도 같다 (M11c S22b).
    /// 실내 지역(SetRoom)이 화면보다 작으면 가운데가 아니라 방의 틀에 둔다 (M10g, 결정 205. ControlSettings.IsRoomFramed 로 끈다):
    /// 세로는 북쪽 줄의 가장 높은 꺾쇠가 위 띠의 바로 아래에 오는 자리 (시설을 겨눠도 오르지 않는다), 가로는 방을 조작 뭉치의 반대쪽으로 붙인 자리다.
    /// 방 안 어디에 서도 뭉치의 규칙이 일하지 않을 만큼만 붙이고, 방의 끝이 HUD 가 알린 Safe Area 를 벗어나지 않는 데서 멈춘다.
    /// 틀은 화면과 HUD 의 배치로만 정해지므로, 그것이 바뀌면 (뭉치의 자리가 처음 왔다, 왼손 조작, 화면 크기) 미끄러지지 않고 그 자리에서 맞춘다.
    /// 맞추는 것은 틀이 정하는 축뿐이다: 방이 화면보다 넓어 고양이를 따라가는 축 (4:3 의 넓힌 집의 가로) 은 전처럼 미끄러진다. 바깥 지역은 따라간다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        // 치우쳐도 대상(고양이)의 중심이 보이는 띠 안에서 이만큼(월드 단위, 반 칸) 안쪽에 남는다. 몸이 가장자리에 잘리지 않는다.
        private const float TargetMargin = 0.5f;

        [SerializeField] private Transform _target;
        [SerializeField, Min(0f)] private float _smoothTime = 0.15f;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private ControlSettings _controls;
        [Tooltip("The action target mark. The camera keeps its corners below the top HUD band.")]
        [SerializeField] private ActionTargetMark _mark;
        [Tooltip("The food bubble above a pet. The camera keeps it below the top HUD band too.")]
        [SerializeField] private PetFoodBubble _bubble;

        private Camera _camera;
        private Vector3 _velocity;
        private Bounds _bounds;
        private bool _hasBounds;
        private Bounds _focus;
        private bool _hasFocus;
        private EventBus _bus;
        private Rect _hudCorner;
        private Rect _hudSafeArea = new Rect(0f, 0f, 1f, 1f);
        private bool _hasHudCorner;

        // 뭉치의 버튼마다의 그림 (뷰포트 비율). 사건의 값을 옮겨 담는다 (받을 때 할당하지 않는다).
        private readonly Rect[] _hudPieces = new Rect[HudCornerChanged.MaxPieces];
        private int _hudPieceCount;
        private Bounds _room;
        private bool _hasRoom;

        private bool IsRoomFramed => _hasRoom && _hasBounds && _controls != null && _controls.IsRoomFramed;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<HudCornerChanged>(OnHudCornerChanged);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<HudCornerChanged>(OnHudCornerChanged);
        }

        private void LateUpdate()
        {
            Vector3 desired = GetDesiredPosition();
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, _smoothTime);
        }

        /// <summary>카메라가 보일 수 있는 지역의 범위를 정한다.</summary>
        public void SetBounds(Bounds bounds)
        {
            _bounds = bounds;
            _hasBounds = true;
        }

        /// <summary>지역의 흙을 둘러싼 사각형(월드)을 정한다. 대상이 그 가까이에 있으면 그 사각형이 보이는 쪽으로 치우친다.</summary>
        public void SetFocus(Bounds focus)
        {
            _focus = focus;
            _hasFocus = true;
        }

        /// <summary>흙이 없는 지역이다. 치우치지 않는다.</summary>
        public void ClearFocus()
        {
            _hasFocus = false;
        }

        /// <summary>
        /// 실내 지역이다: 걸을 수 있는 범위 (월드, 칸의 가장자리까지) 를 받는다. 지역이 화면보다 작으면 방의 틀에 둔다 (ControlSettings.IsRoomFramed).
        /// </summary>
        public void SetRoom(Bounds walkArea)
        {
            _room = walkArea;
            _hasRoom = true;
        }

        /// <summary>바깥 지역이다. 방의 틀을 쓰지 않는다.</summary>
        public void ClearRoom()
        {
            _hasRoom = false;
        }

        /// <summary>보간 없이 즉시 대상 위치로 옮긴다. 지역을 바꾼 직후에 쓴다.</summary>
        public void SnapToTarget()
        {
            _velocity = Vector3.zero;
            transform.position = GetDesiredPosition();
        }

        private Vector3 GetDesiredPosition()
        {
            Vector3 position = _target.position;
            position.z = transform.position.z;

            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            float lean = _hasFocus && _settings != null ? FocusWeight(position) : 0f;
            if (lean > 0f)
            {
                // 붙드는 테두리 안에서는 대상의 자리에서, 바깥에서는 테두리의 가장 가까운 점에서 치우침을 재고 그 몫만큼 옮긴다.
                // 바깥에서 치우침이 걸음에 비례해 고르게 줄어 카메라의 속도가 한결같다 (대상의 자리에서 재면 멀어질수록 치우침이 커졌다가 끝에서 몰아서 줄어 휙 돈다, M11 R1).
                Vector3 hold = HoldPoint(position);
                position += (LeanTowardFocus(hold, halfWidth, halfHeight) - hold) * lean;
            }

            if (!_hasBounds)
            {
                return position;
            }

            position.x = ClampAxis(position.x, _bounds.min.x, _bounds.max.x, halfWidth);
            position.y = ClampAxis(position.y, _bounds.min.y, _bounds.max.y, halfHeight);
            if (IsRoomFramed)
            {
                position = FrameRoom(position, halfWidth, halfHeight);
            }

            if (_mark != null && _mark.IsVisible && _controls != null)
            {
                position.y = KeepMarkBelowTopBand(position.y, halfHeight);
            }

            if (_hasHudCorner)
            {
                position.y = KeepTargetAboveCorner(position, _target.position, halfWidth, halfHeight);
            }

            return position;
        }

        // 화면보다 작은 방의 자리 (M10g). 축마다 따로 본다: 방이 그 축에서 화면보다 크면 ClampAxis 가 정한 대로 따라간다 (4:3 의 넓힌 집의 가로).
        // 세로: 북쪽 줄의 가장 높은 꺾쇠의 윗변 (격자의 윗변 - RoomMarkDrop) 이 위 띠의 아랫변에 온다. 가운데보다 높아 시설과 벽이 위 판 밑에서 나온다.
        // 가로: 뭉치의 자리를 아직 모르면 가운데다 (알게 되는 그 자리에서 바로 맞춘다).
        private Vector3 FrameRoom(Vector3 position, float halfWidth, float halfHeight)
        {
            if (FramesUp(halfHeight))
            {
                float markTop = _bounds.max.y - _controls.RoomMarkDrop;
                position.y = markTop + _controls.CameraTopBand * halfHeight * 2f - halfHeight;
            }

            if (_hasHudCorner && FramesAcross(halfWidth))
            {
                position.x = RoomSide(halfWidth);
            }

            return position;
        }

        // 방이 그 축에서 화면에 다 들면 틀이 그 축의 자리를 정한다. 아니면 그 축은 고양이를 따라간다.
        private bool FramesUp(float halfHeight)
        {
            return _bounds.size.y <= halfHeight * 2f;
        }

        private bool FramesAcross(float halfWidth)
        {
            return _bounds.size.x <= halfWidth * 2f;
        }

        // 방을 조작 뭉치의 반대쪽으로 붙인 카메라의 x. 뭉치가 오른쪽이면 (왼쪽이면 거울이다):
        // - 바라는 자리: 뭉치의 안쪽 변이 걷는 동쪽 끝 (몸의 반지름만큼 안쪽) 에서 CameraHudMargin + CameraHudBlend 만큼 떨어진다. 방 안 어디에서도 KeepTargetAboveCorner 가 일하지 않는다.
        // - 한도: 방의 서쪽 끝 (RoomWallSlack 만큼 안쪽) 이 Safe Area 의 왼변을 넘지 않는다.
        // - 가운데보다 뭉치 쪽으로는 가지 않는다 (화면이 넉넉하면 가운데다).
        private float RoomSide(float halfWidth)
        {
            float width = halfWidth * 2f;
            float center = _bounds.center.x;
            float quiet = _controls.CameraHudMargin + _controls.CameraHudBlend;
            float body = _controls.BodyRadius;
            float slack = _controls.RoomWallSlack;
            if (_hudCorner.center.x < 0.5f)
            {
                float wantLeft = _room.min.x + body - quiet - _hudCorner.xMax * width;
                float mostLeft = _bounds.max.x - slack - _hudSafeArea.xMax * width;
                return Mathf.Min(center, Mathf.Max(wantLeft, mostLeft) + halfWidth);
            }

            float want = _room.max.x - body + quiet - _hudCorner.xMin * width;
            float most = _bounds.min.x + slack - _hudSafeArea.xMin * width;
            return Mathf.Max(center, Mathf.Min(want, most) + halfWidth);
        }

        // 꺾쇠와 먹이 말풍선의 윗변이 위 HUD 띠 아래에 오는 가장 낮은 카메라 높이. 올리기만 한다 (꺾쇠는 고양이 곁이라 고양이는 화면 안에 남는다).
        private float KeepMarkBelowTopBand(float cameraY, float halfHeight)
        {
            float top = _mark.Outline.yMax;
            if (_bubble != null && _bubble.IsVisible)
            {
                top = Mathf.Max(top, _bubble.Top);
            }

            float lowest = top - halfHeight + _controls.CameraTopBand * halfHeight * 2f;
            return Mathf.Max(cameraY, lowest);
        }

        // 대상이 버튼의 안쪽 변(여백만큼 바깥)보다 구석 쪽이고 그 버튼의 윗변(여백만큼 위)보다 아래면, 카메라를 내려 대상을 그 윗변 위에 둔다. 내리기만 한다.
        // 버튼마다 따로 재어 가장 많이 내리는 값을 쓴다 (M10g 고침): 구석으로 갈수록 버튼이 높아 (지도 < 든 것 칸 < 동작), 걸어 들어가는 동안 계단이 아니라 이어진 비탈로 내려간다.
        // 뭉치는 오른쪽 아래, 좌우 반전이면 왼쪽 아래다 (사각형의 가운데가 어느 쪽인지로 안다).
        // 안쪽 변의 CameraHudBlend 바깥부터 조금씩 내려 그 변에서 다 내린다 (M11 R1): 변을 넘는 순간에 한꺼번에 내리면,
        // 밭 쪽으로 치우쳐 화면의 아래쪽에 선 고양이가 뭉치 쪽으로 걸어 들어갈 때 카메라가 튄다 (19.5:9 의 큰길에서 0.2–0.7 칸).
        // 방의 틀이 가로를 붙들고 있으면 카메라가 옆으로 움직이지 않는다: 걷는 끝에서도 닿지 않는 버튼은 고양이를 가릴 수 없으므로 미리 내리지도 않는다
        // (틀에 든 처음 집의 16:9 에서 벽에 붙은 구석이 0.21 칸 내려가던 것. 가림을 피하는 데 필요 없는 움직임이었다).
        private float KeepTargetAboveCorner(Vector3 camera, Vector3 target, float halfWidth, float halfHeight)
        {
            float margin = _controls != null ? _controls.CameraHudMargin : 0f;
            float blend = _controls != null ? _controls.CameraHudBlend : 0f;
            float width = halfWidth * 2f;
            float left = camera.x - halfWidth;
            float bottom = camera.y - halfHeight;
            bool isLeftCorner = _hudCorner.center.x < 0.5f;
            bool isHeldAcross = IsRoomFramed && FramesAcross(halfWidth);
            float reach = 0f;
            if (isHeldAcross)
            {
                // 고양이의 중심이 구석 쪽으로 가장 멀리 가는 자리 (걷는 끝에서 몸의 반지름만큼 안쪽).
                reach = isLeftCorner ? _room.min.x + _controls.BodyRadius : _room.max.x - _controls.BodyRadius;
            }

            float lowest = camera.y;
            for (int i = 0; i < _hudPieceCount; i++)
            {
                Rect piece = _hudPieces[i];

                // 그 버튼의 안쪽 변 (여백만큼 바깥) 과, 대상이 그 변에서 구석 쪽으로 들어온 거리 (바깥이면 음수).
                float edge = isLeftCorner ? left + piece.xMax * width + margin : left + piece.xMin * width - margin;
                float inside = isLeftCorner ? edge - target.x : target.x - edge;
                if (inside < -blend || (isHeldAcross && (isLeftCorner ? reach > edge : reach < edge)))
                {
                    continue;
                }

                // 대상의 높이가 (아래변 + 버튼의 윗변 + 여백) 이상이 되는 가장 높은 아래변.
                float highestBottom = target.y - margin - piece.yMax * halfHeight * 2f;
                if (bottom <= highestBottom)
                {
                    continue;
                }

                float weight = inside >= 0f || blend <= 0f ? 1f : 1f + inside / blend;
                lowest = Mathf.Min(lowest, camera.y - (bottom - highestBottom) * weight);
            }

            return lowest;
        }

        private void OnHudCornerChanged(HudCornerChanged changed)
        {
            _hudCorner = changed.Viewport;
            _hudSafeArea = changed.SafeArea;
            _hudPieceCount = changed.PieceCount;
            for (int i = 0; i < _hudPieceCount; i++)
            {
                _hudPieces[i] = changed.GetPiece(i);
            }

            _hasHudCorner = true;

            // 방의 틀은 뭉치의 자리로 정해진다. 따라가지 않고 그 자리에서 맞춘다: 집에서 불러온 첫 프레임 (뭉치의 자리는 HUD 의 첫 LateUpdate 에 온다),
            // 왼손 조작으로 바꾼 순간, 화면 크기가 바뀐 뒤. 바깥 지역은 전처럼 따라간다.
            if (IsRoomFramed)
            {
                SnapFramedAxes();
            }
        }

        // 틀이 정하는 축만 그 자리에서 맞춘다. 고양이를 따라가는 축 (방이 화면보다 넓다) 은 미끄러지던 그대로 둔다: 뭉치가 바뀌었다고 화면이 옆으로 튀지 않는다.
        private void SnapFramedAxes()
        {
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            Vector3 desired = GetDesiredPosition();
            Vector3 position = transform.position;
            if (FramesAcross(halfWidth))
            {
                position.x = desired.x;
                _velocity.x = 0f;
            }

            if (FramesUp(halfHeight))
            {
                position.y = desired.y;
                _velocity.y = 0f;
            }

            transform.position = position;
        }

        // 치우침의 세기: 흙의 사각형에서 위아래로 FarmCameraRange, 좌우로 FarmCameraSideRange 안이면 1 이고 (붙드는 테두리),
        // 그 바깥으로 FarmCameraBlend, FarmCameraSideBlend 에 걸쳐 0 으로 준다. 두 방향의 세기를 곱한다 (어느 한쪽으로 멀어져도 준다).
        // 세기가 거리에 이어져 있어 경계를 오가도 원하는 자리가 튀지 않는다 (M10d S7. 전에는 켜고 꺼서 SmoothDamp 가 0.15초 미끄러졌다).
        // 좌우를 따로 둔 까닭 (M11 R1): 끝 단계의 밭은 화면 너비에 가까워, 좌우로 멀리까지 붙들면 고양이가 화면 끝으로 밀리고 놓을 때 카메라가 휙 돈다.
        private float FocusWeight(Vector3 target)
        {
            float range = _settings.FarmCameraRange;
            if (range <= 0f)
            {
                return 0f;
            }

            float dx = Mathf.Max(0f, Mathf.Max(_focus.min.x - target.x, target.x - _focus.max.x));
            float dy = Mathf.Max(0f, Mathf.Max(_focus.min.y - target.y, target.y - _focus.max.y));
            return Fade(dx - _settings.FarmCameraSideRange, _settings.FarmCameraSideBlend) * Fade(dy - range, _settings.FarmCameraBlend);
        }

        // 테두리 바깥으로 beyond 만큼 나간 대상의 세기: 테두리 안이면 1, blend 에 걸쳐 0 으로 준다. blend 가 0 이면 경계에서 바로 0 이다.
        private static float Fade(float beyond, float blend)
        {
            if (beyond <= 0f)
            {
                return 1f;
            }

            return blend > 0f ? Mathf.Clamp01(1f - beyond / blend) : 0f;
        }

        // 붙드는 테두리(흙의 사각형을 좌우로 FarmCameraSideRange, 위아래로 FarmCameraRange 넓힌 것) 안에서 대상에 가장 가까운 점. 안이면 대상 그대로다.
        private Vector3 HoldPoint(Vector3 target)
        {
            float side = _settings.FarmCameraSideRange;
            float range = _settings.FarmCameraRange;
            return new Vector3(
                Mathf.Clamp(target.x, _focus.min.x - side, _focus.max.x + side),
                Mathf.Clamp(target.y, _focus.min.y - range, _focus.max.y + range),
                target.z);
        }

        // 흙 전체가 위·아래 HUD 띠 사이에 보이는 카메라 자리 가운데 대상에 가장 가까운 곳. 흙이 그 띠보다 크면 윗변을 맞춘다 (위가 HUD 밑으로 숨지 않게).
        // 그다음 대상이 보이는 띠 안에 남도록 다시 자른다 (대상이 언제나 먼저다). 좌우로는 화면 끝에서 CameraSideKeep (너비의 비율) 안쪽에 남긴다:
        // 흙이 화면만큼 넓어도 고양이가 엄지 밑 화면 끝으로 밀리지 않는다 (M11 R1).
        private Vector3 LeanTowardFocus(Vector3 target, float halfWidth, float halfHeight)
        {
            float topPad = halfHeight * 2f * _settings.CameraTopInset;
            float bottomPad = halfHeight * 2f * _settings.CameraBottomInset;

            // 보이는 띠: 위 = y + halfHeight - topPad, 아래 = y - halfHeight + bottomPad.
            float lowest = _focus.max.y - halfHeight + topPad;
            float highest = _focus.min.y + halfHeight - bottomPad;
            float y = lowest <= highest ? Mathf.Clamp(target.y, lowest, highest) : lowest;

            float left = _focus.max.x - halfWidth;
            float right = _focus.min.x + halfWidth;
            float x = left <= right ? Mathf.Clamp(target.x, left, right) : target.x;

            float targetLowest = target.y - halfHeight + topPad + TargetMargin;
            float targetHighest = target.y + halfHeight - bottomPad - TargetMargin;
            if (targetLowest <= targetHighest)
            {
                y = Mathf.Clamp(y, targetLowest, targetHighest);
            }

            float sideMargin = Mathf.Max(TargetMargin, halfWidth * 2f * _settings.CameraSideKeep);
            float targetLeft = target.x - halfWidth + sideMargin;
            float targetRight = target.x + halfWidth - sideMargin;
            if (targetLeft <= targetRight)
            {
                x = Mathf.Clamp(x, targetLeft, targetRight);
            }

            return new Vector3(x, y, target.z);
        }

        // 지역이 화면보다 작으면 가운데에 고정한다.
        private static float ClampAxis(float value, float min, float max, float halfExtent)
        {
            if (max - min <= halfExtent * 2f)
            {
                return (min + max) * 0.5f;
            }

            return Mathf.Clamp(value, min + halfExtent, max - halfExtent);
        }
    }
}
