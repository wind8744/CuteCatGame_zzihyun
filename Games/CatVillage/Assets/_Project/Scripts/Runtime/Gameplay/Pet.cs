using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 애완동물 오브젝트 하나. Game 씬에 있고 지역 프리팹의 것이 아니다. 상태가 없다: 자리와 그림과 표시는 PetController 가 정한다.
    /// 상호작용 대상이 아니다 (지역이 동작의 대상으로 찾아 주지 않는다). 걸을 수 있는 칸 판정을 바꾸지 않는다.
    /// </summary>
    public sealed class Pet : MonoBehaviour
    {
        // 칸의 절반. 뿌리는 칸의 가운데에 있고 발의 자리는 칸의 아랫변에서 잰다.
        private const float HalfCell = 0.5f;

        // 가로로 이보다 적게 움직이면 보는 쪽을 바꾸지 않는다.
        private const float FacingThreshold = 0.001f;

        // 꺼진 채로 저장되므로 Awake 가 첫 놓기보다 늦다. 참조는 전부 빌더가 넣어 둔다.
        [SerializeField] private SpriteRenderer _sprite;
        [SerializeField] private SpriteRenderer _badge;

        // 그림의 배율. 고양이의 몸과 같은 배율이라 겉선의 굵기가 고양이와 같다 (그림은 고양이와 같은 256² 규격이고 발이 피벗이다).
        [SerializeField] private float _bodyScale = 1f;

        // 발이 칸의 아랫변에서 올라온 높이 (칸). 몸이 칸의 가운데쯤에 온다.
        [SerializeField] private float _feetLift;

        /// <summary>켜져 있으면 true.</summary>
        public bool IsShown => gameObject.activeSelf;

        /// <summary>몸의 그림 (동작 버튼의 대상 표시가 이 그림의 범위를 감싼다).</summary>
        public SpriteRenderer Picture => _sprite;

        /// <summary>머리 위에 떠 있는 표시의 그림. 표시가 꺼져 있으면 null.</summary>
        public Sprite BadgeSprite => _badge.gameObject.activeSelf ? _badge.sprite : null;

        /// <summary>
        /// 그 자리(칸의 가운데)에 그 그림으로 켠다. 그림은 고양이의 몸과 같은 배율로 그리고 발을 칸의 아랫변에서 조금 위에 둔다.
        /// badge 가 null 이면 표시를 끈다.
        /// </summary>
        public void Show(Vector3 position, Sprite sprite, Sprite badge)
        {
            transform.position = position;
            _sprite.sprite = sprite;
            _sprite.transform.localScale = new Vector3(_bodyScale, _bodyScale, 1f);
            _sprite.transform.localPosition = new Vector3(0f, _feetLift - HalfCell, 0f);
            SetBadge(badge);
            gameObject.SetActive(true);
        }

        /// <summary>표시만 바꾼다. null 이면 끈다.</summary>
        public void SetBadge(Sprite badge)
        {
            _badge.sprite = badge;
            _badge.gameObject.SetActive(badge != null);
        }

        /// <summary>target 쪽으로 maxDistance 만큼 (넘지 않게) 옮긴다. 가로로 움직이면 그쪽을 본다. maxDistance 가 0 이하면 아무것도 하지 않는다.</summary>
        public void StepToward(Vector3 target, float maxDistance)
        {
            // NaN 은 어떤 비교에도 false 라서 이 모양이어야 함께 걸러진다.
            if (!(maxDistance > 0f))
            {
                return;
            }

            FaceToward(target);
            transform.position = Vector3.MoveTowards(transform.position, target, maxDistance);
        }

        /// <summary>움직이지 않고 그 점이 있는 옆(왼쪽이나 오른쪽)을 본다. 바로 위나 아래면 그대로다.</summary>
        public void FaceToward(Vector3 point)
        {
            // 그림은 오른쪽을 본다. 왼쪽을 볼 때 뒤집는다.
            float dx = point.x - transform.position.x;
            if (dx < -FacingThreshold)
            {
                _sprite.flipX = true;
            }
            else if (dx > FacingThreshold)
            {
                _sprite.flipX = false;
            }
        }

        /// <summary>끈다. 자리와 그림은 그대로 둔다 (다음에 켤 때 덮는다).</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
