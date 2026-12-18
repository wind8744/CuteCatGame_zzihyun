using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 먹이 말풍선 (M11c S21). 동작 버튼의 대상이 애완동물이고 지금 누르면 먹이를 주게 될 때, 그 머리 위에 먹힐 아이템의 그림이 든 작은 말풍선을 띄운다.
    /// 무엇이 먹히는가는 PetController.TryGetFeedPreview 가 정한다 (UseAt 과 같은 판정). 그래서 빈손이거나, 그 종이 먹지 않는 것을 들었거나, 오늘 이미 먹였으면 뜨지 않는다.
    /// 말풍선의 꼬리 끝은 쉬는 자세의 머리 바로 위에 온다 (M11c S22b: 꺾쇠와 표시의 위로 띄우면 누구의 말인지 안 읽혔다). 몸이 튀어도 흔들리지 않는다.
    /// 떠 있는 동안 그 머리 위의 표시(삐침)는 숨는다. 꺾쇠는 바닥 층이라 말풍선 뒤에 깔린다.
    /// 그림은 먹이마다 말풍선의 크기로 따로 그린 것이고 줄이지 않는다 (PetDefinition.GetFoodPicture).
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
        [Tooltip("The food picture inside the bubble.")]
        [SerializeField] private SpriteRenderer _icon;

        private ItemDefinition _shown;
        private Vector2Int _shownCell;

        // 말풍선이 떠 있는 애완동물. 그 머리 위의 표시를 숨겨 두었다.
        private Pet _covered;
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

        /// <summary>말풍선의 윗변 (월드, 다 커진 크기). 카메라가 이것을 위 HUD 띠 밖에 둔다. 보이지 않으면 뜻이 없다.</summary>
        public float Top => transform.position.y + _bubble.sprite.bounds.max.y;

        private void Start()
        {
            SetVisible(false);
        }

        private void LateUpdate()
        {
            ActionOffer offer = _player.Offer;
            if (!_player.isActiveAndEnabled || _world.CurrentRegion == null || offer.Kind != ActionKind.Pet
                || !_pets.TryGetFeedPreview(offer.Cell, out ItemDefinition food, out Sprite picture, out Pet pet))
            {
                _shown = null;
                Cover(null);
                SetVisible(false);
                return;
            }

            // 새로 떴거나, 다른 것을 먹이게 됐거나, 다른 애완동물로 옮겨 갔으면 한 번 튀어나온다.
            if (!_isVisible || food != _shown || offer.Cell != _shownCell)
            {
                _popStartTime = Time.unscaledTime;
                ShowPicture(picture);
            }

            _shown = food;
            _shownCell = offer.Cell;

            Cover(pet);

            Vector3 headTop = pet.HeadTop;
            transform.position = new Vector3(headTop.x, headTop.y + _feel.BubbleGap, transform.position.z);
            float pop = PopScale((Time.unscaledTime - _popStartTime) / _feel.BubblePopSeconds);
            transform.localScale = new Vector3(pop, pop, 1f);
            SetVisible(true);
        }

        // 먹이의 그림을 제 크기 그대로, 보이는 가운데(피벗이 아니다)가 말풍선의 몸통 가운데에 오게 놓는다.
        private void ShowPicture(Sprite picture)
        {
            _icon.sprite = picture;
            if (picture != null)
            {
                Vector3 center = picture.bounds.center;
                _icon.transform.localPosition = new Vector3(-center.x, _feel.BubbleIconLift - center.y, 0f);
            }
        }

        // 말풍선이 뜬 애완동물의 표시를 숨기고, 떠난 애완동물의 표시를 돌려준다. 씬이 내려갈 때는 먼저 파괴됐을 수 있다.
        private void Cover(Pet pet)
        {
            if (_covered == pet)
            {
                return;
            }

            if (_covered != null)
            {
                _covered.SetBadgeCovered(false);
            }

            _covered = pet;
            if (pet != null)
            {
                pet.SetBadgeCovered(true);
            }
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
