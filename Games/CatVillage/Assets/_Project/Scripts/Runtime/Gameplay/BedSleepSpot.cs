using UnityEngine;
using UnityEngine.Rendering;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 침대 안에서 자는 고양이의 그림 (M10h). 고양이를 침대 칸으로 옮기지 않는다: 침대의 자식인 이 자리가 자는 그림 한 장과 그 앞의 덮개 한 장을 켜고,
    /// 그동안 고양이는 제 그림만 끈 채 선 자리(또는 깨는 칸)에 그대로 있다. 그래서 저장되는 자리와 날 넘기기는 침대와 상관이 없다.
    /// 뿌리의 Sorting Group 이 둘을 한 덩어리로 앞뒤를 가린다: 뿌리의 발이 침대 그림의 발보다 조금 앞이라 침대 위에 그려지고, 침대 앞 칸에 선 것보다는 뒤다.
    /// 묶음 안에서는 덮개가 고양이 위다. 덮개는 침대 그림과 같은 캔버스·같은 발 자리의 겹 그림이라 발치 판이 그대로 포개진다.
    /// 꺼진 채로 저장한다. 지역을 새로 띄우면 꺼져 있다 (이어하기는 잠의 흐름이 아니다).
    /// 스스로 누울 때는 자는 그림이 조금 위에서 내려앉고 덮개가 한 번 부푼다 (DaySettings 의 값). 게임 시간이 멈춰 있어도 돈다 (어두워지는 막과 같다). 매 프레임의 갱신은 할당하지 않는다.
    /// </summary>
    [RequireComponent(typeof(SortingGroup))]
    public sealed class BedSleepSpot : MonoBehaviour
    {
        [Tooltip("The sleeping cat picture. Its resting spot is where the builder put it.")]
        [SerializeField] private SpriteRenderer _cat;
        [Tooltip("The bed cover drawn over the cat: same canvas and feet as the bed picture.")]
        [SerializeField] private SpriteRenderer _cover;
        [SerializeField] private DaySettings _settings;

        // 자는 그림이 쉬는 자리 (빌더가 놓은 자리). 내려앉기는 여기로 끝난다. 처음 켤 때 읽는다.
        private Vector3 _catRest;
        private bool _hasRest;

        // 내려앉기의 남은 시간과 전체 시간 (초). 0 이면 쉬는 자리다.
        private float _settleLeft;
        private float _settleLength;

        /// <summary>자는 그림이 켜져 있으면 true.</summary>
        public bool IsShown => gameObject.activeSelf;

        /// <summary>내려앉는 중이면 true.</summary>
        public bool IsSettling => _settleLeft > 0f;

        /// <summary>자는 고양이의 그림.</summary>
        public SpriteRenderer Cat => _cat;

        /// <summary>고양이 앞에 겹치는 덮개의 그림.</summary>
        public SpriteRenderer Cover => _cover;

        private void Update()
        {
            if (_settleLeft > 0f)
            {
                Tick(Time.unscaledDeltaTime);
            }
        }

        /// <summary>
        /// 자는 그림을 켠다. sleeping 은 그 고양이(털)의 자는 그림이다. settles 가 true 면 조금 위에서 내려앉고 덮개가 한 번 부푼다 (스스로 누운 때),
        /// false 면 곧바로 누워 있다 (가려진 사이에 든 때). 이미 켜져 있으면 그림만 바꾸고 내려앉기는 새로 시작하지 않는다.
        /// </summary>
        public void Show(Sprite sleeping, bool settles)
        {
            if (!_hasRest)
            {
                _catRest = _cat.transform.localPosition;
                _hasRest = true;
            }

            _cat.sprite = sleeping;
            if (IsShown)
            {
                return;
            }

            _settleLength = settles ? _settings.BedSettleSeconds : 0f;
            _settleLeft = _settleLength;
            ApplySettle();
            gameObject.SetActive(true);
        }

        /// <summary>자는 그림을 끈다. 내려앉는 중이었으면 쉬는 자리로 돌려 둔다. 꺼져 있어도 된다.</summary>
        public void Hide()
        {
            if (_hasRest)
            {
                _settleLeft = 0f;
                ApplySettle();
            }

            gameObject.SetActive(false);
        }

        /// <summary>내려앉기를 seconds 초 흘린다. Update 가 매 프레임 부르는 것과 같은 길이고 시험이 시간을 넘길 때도 쓴다. 할당이 없다.</summary>
        public void Tick(float seconds)
        {
            if (_settleLeft <= 0f)
            {
                return;
            }

            _settleLeft = Mathf.Max(0f, _settleLeft - seconds);
            ApplySettle();
        }

        // 남은 시간의 몫으로 자는 그림의 높이와 덮개의 부풂을 정한다. 다 내려앉으면 쉬는 자리, 덮개는 제 크기다.
        private void ApplySettle()
        {
            if (_settleLeft <= 0f || _settleLength <= 0f)
            {
                _cat.transform.localPosition = _catRest;
                _cover.transform.localScale = Vector3.one;
                return;
            }

            // 떨어지는 것이라 갈수록 빨라진다 (남은 높이 = 1 - 지난 몫의 제곱). 덮개는 반 사인으로 한 번 부풀었다 가라앉는다.
            float passed = 1f - _settleLeft / _settleLength;
            float height = 1f - passed * passed;
            _cat.transform.localPosition = _catRest + new Vector3(0f, _settings.BedSettleDrop * height, 0f);
            _cover.transform.localScale = new Vector3(1f, 1f + _settings.BedCoverPuff * Mathf.Sin(passed * Mathf.PI), 1f);
        }
    }
}
