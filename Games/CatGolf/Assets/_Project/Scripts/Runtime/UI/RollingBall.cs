using UnityEngine;
using UnityEngine.UI;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.UI
{
    /// <summary>화면(캔버스) 위를 구르는 공. 옮긴 거리만큼 그림이 구르고, 가는 쪽으로 돌아 있다.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class RollingBall : MonoBehaviour
    {
        // 그림 한 장만큼 구르는 거리 (pt)
        private const float StepLength = 9f;

        [SerializeField] private PlayArtAsset _art;

        private Image _image;
        private RectTransform _rect;
        private BallKind _kind;
        private float _rolled;

        /// <summary>부모 안의 자리.</summary>
        public Vector2 Place => _rect.anchoredPosition;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rect = (RectTransform)transform;
        }

        /// <summary>그 공으로 그 자리에 둔다.</summary>
        public void Put(BallKind kind, Vector2 place)
        {
            _kind = kind;
            _rect.anchoredPosition = place;
            _image.sprite = _art.GetBallRoll(kind, Mathf.FloorToInt(_rolled / StepLength));
        }

        /// <summary>굴리지 않고 든 채로 옮긴다.</summary>
        public void Carry(Vector2 place)
        {
            _rect.anchoredPosition = place;
        }

        public void RollTo(Vector2 place)
        {
            Vector2 moved = place - _rect.anchoredPosition;
            float length = moved.magnitude;
            if (length <= 0f) return;
            _rolled += length;
            _rect.anchoredPosition = place;
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(moved.y, moved.x) * Mathf.Rad2Deg - 90f);
            _image.sprite = _art.GetBallRoll(_kind, Mathf.FloorToInt(_rolled / StepLength));
        }
    }
}
