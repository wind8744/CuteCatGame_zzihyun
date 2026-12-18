using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 먹이 말풍선 (M11c S21). 동작 버튼의 대상이 애완동물이고 지금 누르면 먹이를 주게 될 때, 그 머리 위에 먹힐 아이템의 그림이 든 작은 말풍선을 띄운다.
    /// 무엇이 먹히는가는 PetController.TryGetFeedPreview 가 정한다 (UseAt 과 같은 판정). 그래서 빈손이거나, 그 종이 먹지 않는 것을 들었거나, 오늘 이미 먹였으면 뜨지 않는다
    /// (이미 먹인 것은 머리 위의 밥그릇 표시가 말한다).
    /// 말풍선의 꼬리 끝은 쉬는 자세의 머리 위, 대상 표시의 윗변과 머리 위의 표시보다 위에 온다: 꺾쇠도 표시도 덮지 않고, 몸이 튀어도 흔들리지 않는다.
    /// 주인공의 얼굴에는 닿지 않는다: 애완동물은 주인공이 선 칸에서 비켜서고, 옆 칸에 선 주인공의 그림은 말풍선의 자리(머리 위 반 칸쯤)에 오지 않는다.
    /// 플레이어의 Update 뒤(LateUpdate)에 그 프레임의 제안을 그린다. 할당이 없다.
    /// </summary>
    public sealed class PetFoodBubble : MonoBehaviour
    {
        // 튀어나올 때 시작하는 크기와, 다 커지기 직전에 살짝 넘는 크기.
        private const float PopFromScale = 0.5f;
        private const float PopOvershoot = 0.12f;

        [SerializeField] private PlayerController _player;
        [SerializeField] private WorldController _world;
        [SerializeField] private PetController _pets;
        [SerializeField] private CreatureFeelSettings _feel;
        [Tooltip("The empty bubble. Its pivot is the tip of its tail.")]
        [SerializeField] private SpriteRenderer _bubble;
        [Tooltip("The food icon inside the bubble.")]
        [SerializeField] private SpriteRenderer _icon;

        private ItemDefinition _shown;
        private Vector2Int _shownCell;
        private float _popStartTime = float.NegativeInfinity;
        private bool _isVisible = true;

        /// <summary>말풍선이 보이면 true.</summary>
        public bool IsVisible => _isVisible;

        /// <summary>말풍선에 든 아이템. 보이지 않으면 null.</summary>
        public ItemDefinition Food => _isVisible ? _shown : null;

        /// <summary>말풍선의 그림 (꼬리 끝이 피벗).</summary>
        public SpriteRenderer Bubble => _bubble;

        /// <summary>말풍선 속 먹이의 그림.</summary>
        public SpriteRenderer Icon => _icon;

        private void Start()
        {
            SetVisible(false);
        }

        private void LateUpdate()
        {
            ActionOffer offer = _player.Offer;
            if (!_player.isActiveAndEnabled || _world.CurrentRegion == null || offer.Kind != ActionKind.Pet
                || !_pets.TryGetFeedPreview(offer.Cell, out ItemDefinition food, out Vector3 headTop, out float badgeRise))
            {
                _shown = null;
                SetVisible(false);
                return;
            }

            // 새로 떴거나, 다른 것을 먹이게 됐거나, 다른 애완동물로 옮겨 갔으면 한 번 튀어나온다.
            if (!_isVisible || food != _shown || offer.Cell != _shownCell)
            {
                _popStartTime = Time.unscaledTime;
                ShowFood(food);
            }

            _shown = food;
            _shownCell = offer.Cell;

            float rise = Mathf.Max(_feel.BubbleMarkClearance, badgeRise) + _feel.BubbleGap;
            transform.position = new Vector3(headTop.x, headTop.y + rise, transform.position.z);
            float pop = PopScale((Time.unscaledTime - _popStartTime) / _feel.BubblePopSeconds);
            transform.localScale = new Vector3(pop, pop, 1f);
            SetVisible(true);
        }

        // 먹이의 그림을 말풍선의 몸통 가운데에, 캔버스의 긴 변이 정해진 크기가 되게 놓는다. 캔버스의 크기가 달라도 맞지만 여백까지 재므로, 여백이 넓은 그림은 작게 보인다.
        private void ShowFood(ItemDefinition food)
        {
            Sprite sprite = food.Icon;
            _icon.sprite = sprite;
            if (sprite == null)
            {
                return;
            }

            Bounds bounds = sprite.bounds;
            float longest = Mathf.Max(bounds.size.x, bounds.size.y);
            float scale = longest > 0f ? _feel.BubbleIconSize / longest : 1f;
            Transform icon = _icon.transform;
            icon.localScale = new Vector3(scale, scale, 1f);

            // 그림의 피벗이 가운데가 아니어도 보이는 가운데가 몸통의 가운데에 온다.
            icon.localPosition = new Vector3(-bounds.center.x * scale, _feel.BubbleIconLift - bounds.center.y * scale, 0f);
        }

        // 0..1 의 진행에 따라 작게 시작해 살짝 넘었다가 제 크기가 된다. 1 을 넘으면 제 크기다.
        private static float PopScale(float progress)
        {
            if (progress >= 1f)
            {
                return 1f;
            }

            float t = Mathf.Clamp01(progress);
            return Mathf.Lerp(PopFromScale, 1f, t) + Mathf.Sin(t * Mathf.PI) * PopOvershoot;
        }

        private void SetVisible(bool isVisible)
        {
            if (_isVisible == isVisible)
            {
                return;
            }

            _isVisible = isVisible;
            _bubble.enabled = isVisible;
            _icon.enabled = isVisible;
        }
    }
}
