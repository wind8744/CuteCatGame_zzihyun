using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 동작 버튼의 대상 표시 (M10d S2, 사용자 결정 §9 168: 크림 모서리 꺾쇠). 플레이어의 제안(PlayerController.Offer)이 칸이면 그 칸을, 그림이 있는 대상(주민, 좌판, 동물, 애완동물)이면
    /// 그 그림의 범위(Region.TargetArea)를 네 모서리 꺾쇠로 감싼다. 제안이 없거나 고양이 자신의 일(당기기, 먹기)이면 숨는다.
    /// 꺾쇠는 바닥 층이다 (서 있는 것들의 정렬 순서보다 아래): 고양이·주민·좌판 뒤에 깔려 발밑 칸을 고르든 옆 칸을 고르든 얼굴을 덮지 않는다 (M10d R2).
    /// 고양이 대상(주민, 애완동물, 목장 동물)은 실루엣 경계에서 MarkPicturePadding 만큼 떨어져 귀·꼬리를 자르지 않는다.
    /// 숨 쉬고 통통 튀는 동물은 쉬는 자세의 범위를 감싼다 (그림의 틀에서 잰다. M11c S21): 꺾쇠가 몸을 따라 흔들리지 않는다.
    /// 옅은 제안 (ActionOffer.IsSoft: 멈춰 서 있어 뜬 곁의 동반, 곁의 설비로 돌아서기, 오늘 손길을 받은 목장 동물) 은 꺾쇠가 ControlSettings.SoftOfferAlpha 만큼 옅다 (S18).
    /// 꺾쇠는 살짝 숨쉬듯 벌어졌다 오므라들고, 대상이 바뀌거나 동작 버튼이 일을 하면(누른 채 반복의 칸마다도) 한 번 튄다. 플레이어의 Update 뒤(LateUpdate)에 그 프레임의 제안을 그린다. 할당이 없다.
    /// </summary>
    public sealed class ActionTargetMark : MonoBehaviour
    {
        // 꺾쇠 넷의 순서: 왼쪽 아래, 오른쪽 아래, 왼쪽 위, 오른쪽 위. 그림은 왼쪽 아래 모서리이고 나머지는 뒤집어 쓴다.
        private const int CornerCount = 4;
        private const int RightBit = 1;
        private const int TopBit = 2;
        private const float FullTurn = Mathf.PI * 2f;

        [SerializeField] private PlayerController _player;
        [SerializeField] private WorldController _world;
        [SerializeField] private PetController _pets;
        [SerializeField] private ControlSettings _settings;
        [Tooltip("Corner renderers: bottom-left, bottom-right, top-left, top-right. The sprite is a bottom-left corner.")]
        [SerializeField] private SpriteRenderer[] _corners = new SpriteRenderer[CornerCount];

        private ActionOffer _shown;
        private int _shownActCount;
        private int _shownRepeatCount;
        private float _popStartTime = float.NegativeInfinity;
        private bool _isVisible = true;

        // 꺾쇠의 제 색 (빌더가 넣은 것) 과, 지금 옅게 그렸는가.
        private Color _color;
        private bool _isSoft;

        /// <summary>꺾쇠가 보이면 true.</summary>
        public bool IsVisible => _isVisible;

        /// <summary>꺾쇠가 옅게 그려져 있으면 true (옅은 제안을 감쌌다).</summary>
        public bool IsSoft => _isSoft;

        /// <summary>꺾쇠가 감싼 대상의 월드 사각형 (여백·튐·숨쉬기를 뺀 것). 보이지 않으면 뜻이 없다.</summary>
        public Rect Area { get; private set; }

        /// <summary>꺾쇠가 놓인 월드 사각형 (여백을 더하고 가장 짧은 변을 지킨 것, 튐·숨쉬기는 뺀 것). 카메라가 이것을 위 HUD 띠 밖에 둔다. 보이지 않으면 뜻이 없다.</summary>
        public Rect Outline { get; private set; }

        private void Start()
        {
            _color = _corners[0].color;
            for (int i = 0; i < CornerCount; i++)
            {
                _corners[i].flipX = (i & RightBit) != 0;
                _corners[i].flipY = (i & TopBit) != 0;
            }

            SetVisible(false);
        }

        private void LateUpdate()
        {
            ActionOffer offer = _player.Offer;
            Region region = _world.CurrentRegion;
            if (!_player.isActiveAndEnabled || region == null || !offer.HasAction || offer.Slot == ActionSlot.Self)
            {
                _shown = ActionOffer.None;
                SetVisible(false);
                return;
            }

            // 대상이 바뀌거나 버튼이 일을 하면(누른 채 반복의 칸마다도) 한 번 튄다.
            if (!offer.SameAs(_shown) || _player.ActCount != _shownActCount || _player.RepeatCount != _shownRepeatCount)
            {
                _popStartTime = Time.unscaledTime;
            }

            _shown = offer;
            _shownActCount = _player.ActCount;
            _shownRepeatCount = _player.RepeatCount;
            Rect area = AreaOf(region, offer);
            Area = area;
            float padding = PaddingOf(offer.Kind);
            Outline = OutlineOf(area, padding);
            Place(Outline);
            SetSoft(offer.IsSoft);
            SetVisible(true);
        }

        // 제안이 감쌀 월드 사각형: 대상은 그 그림, 애완동물은 그 그림, 나머지(흙, 물, 채집물, 가구 자리)는 칸.
        private Rect AreaOf(Region region, in ActionOffer offer)
        {
            if (offer.Target != null)
            {
                return region.TargetArea(offer.Target);
            }

            if (offer.Kind == ActionKind.Pet
                && _pets.TryGetPictureAt(offer.Cell, out SpriteRenderer picture, out Transform frame)
                && region.TryGetPictureArea(picture, frame, out Rect pictureArea))
            {
                return pictureArea;
            }

            return region.CellArea(offer.Cell);
        }

        // 여백을 더한 사각형. 작은 동물도 한 변이 MarkMinSide 보다 짧지 않게 가운데에서 벌린다 (네 꺾쇠의 팔이 서로 붙으면 닫힌 상자로 보인다, M11c S22b).
        private Rect OutlineOf(Rect area, float padding)
        {
            float width = Mathf.Max(area.width + padding * 2f, _settings.MarkMinSide);
            float height = Mathf.Max(area.height + padding * 2f, _settings.MarkMinSide);
            Vector2 center = area.center;
            return new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
        }

        // 고양이 대상은 실루엣을 넉넉히 감싼다. 칸·시설은 칸·그림에 붙인다.
        private float PaddingOf(ActionKind kind)
        {
            return kind == ActionKind.Talk || kind == ActionKind.Pet || kind == ActionKind.Animal
                ? _settings.MarkPicturePadding
                : _settings.MarkPadding;
        }

        // 네 꺾쇠를 사각형의 모서리 바깥에 놓는다. 숨쉬기와 튐은 바깥으로 벌어지는 거리다.
        private void Place(Rect outline)
        {
            float time = Time.unscaledTime;
            float breath = Mathf.Sin(time * FullTurn / _settings.MarkPulseSeconds) * _settings.MarkPulseDistance;
            float popProgress = (time - _popStartTime) / _settings.MarkPopSeconds;
            float pop = popProgress < 1f ? Mathf.Sin(Mathf.Clamp01(popProgress) * Mathf.PI) * _settings.MarkPopDistance : 0f;
            float spread = breath + pop;
            float z = transform.position.z;
            for (int i = 0; i < CornerCount; i++)
            {
                bool right = (i & RightBit) != 0;
                bool top = (i & TopBit) != 0;
                float x = right ? outline.xMax + spread : outline.xMin - spread;
                float y = top ? outline.yMax + spread : outline.yMin - spread;
                _corners[i].transform.position = new Vector3(x, y, z);
            }
        }

        // 바뀐 때에만 색을 쓴다.
        private void SetSoft(bool isSoft)
        {
            if (_isSoft == isSoft)
            {
                return;
            }

            _isSoft = isSoft;
            Color color = _color;
            color.a *= isSoft ? _settings.SoftOfferAlpha : 1f;
            for (int i = 0; i < CornerCount; i++)
            {
                _corners[i].color = color;
            }
        }

        private void SetVisible(bool isVisible)
        {
            if (_isVisible == isVisible)
            {
                return;
            }

            _isVisible = isVisible;
            for (int i = 0; i < CornerCount; i++)
            {
                _corners[i].enabled = isVisible;
            }
        }
    }
}
