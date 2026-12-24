using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Events;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 애완동물과 주민의 머리에서 떠오르는 하트 (M11c S22): 주민은 호감도가 오른 순간에 여럿이다 (M10e S10b). 애완동물은 쓰다듬기에 하나, 좋아하는 먹이에 여럿, 친밀도의 하트가 오른 순간에 큰 것 하나, 친구가 된 순간에 가장 많이.
    /// 톡 튀어나와 떠오르며 사라진다. 보여 주기만 하고 아무것도 막지 않는다. 자리는 월드에 남는다 (애완동물이 걸어가도 하트는 따라가지 않는다).
    /// 그림은 빌더가 미리 놓은 렌더러를 돌려 쓴다 (모자라면 가장 오래된 것을 다시 쓴다). 지역이 바뀌면 전부 끈다. 시간은 게임 시간(Time.time)이고 LateUpdate 는 할당하지 않는다.
    /// 수치는 CreatureFeelSettings 에 있다.
    /// </summary>
    public sealed class HeartPops : MonoBehaviour
    {
        // 톡 튀어나오는 몫 (떠 있는 시간에 대한 비율) 과, 시작하는 크기, 다 커지기 직전에 넘는 크기.
        private const float PopShare = 0.2f;
        private const float PopFromScale = 0.4f;
        private const float PopOvershoot = 0.25f;

        // 이 몫이 지난 뒤부터 옅어진다.
        private const float FadeFromShare = 0.55f;

        // 하트마다 옆으로 옮기는 몫 (황금비의 소수부): 이어지는 둘이 늘 서로 떨어진다.
        private const float SpreadStep = 0.618034f;

        private const float Half = 0.5f;

        [SerializeField] private CreatureFeelSettings _feel;
        [Tooltip("Pooled heart renderers. Sorted over the marks above the heads. Saved disabled.")]
        [SerializeField] private SpriteRenderer[] _hearts = new SpriteRenderer[0];

        private EventBus _bus;

        // 미리 받아 둔다: 오브젝트마다 transform 을 처음 물을 때 할당이 있다 (실측).
        private Transform[] _places;
        private Vector3[] _origins;
        private float[] _starts;
        private float[] _scales;
        private int _next;
        private int _activeCount;

        /// <summary>지금 떠 있는 (차례를 기다리는 것 포함) 하트의 수 (시험이 본다).</summary>
        public int ActiveCount => _activeCount;

        /// <summary>지금까지 띄운 하트의 수 (시험이 본다).</summary>
        public int PopCount { get; private set; }

        private void Awake()
        {
            _bus = Services.Get<EventBus>();
            _places = new Transform[_hearts.Length];
            _origins = new Vector3[_hearts.Length];
            _starts = new float[_hearts.Length];
            _scales = new float[_hearts.Length];
            for (int i = 0; i < _hearts.Length; i++)
            {
                _places[i] = _hearts[i].transform;
            }
        }

        private void OnEnable()
        {
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void LateUpdate()
        {
            if (_activeCount == 0)
            {
                return;
            }

            float now = Time.time;
            for (int i = 0; i < _hearts.Length; i++)
            {
                if (_hearts[i].enabled)
                {
                    Tick(i, (now - _starts[i]) / _feel.HeartSeconds);
                }
            }
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
            HideAll();
        }

        /// <summary>
        /// 그 점(머리 끝, 월드)에서 하트 count 개가 차례로 떠오른다. 여럿이면 옆으로 벌어진다. scale 은 하트의 배율이다 (1 이 제 크기). 할당이 없다.
        /// </summary>
        public void Pop(Vector3 at, int count, float scale)
        {
            for (int i = 0; i < count && _hearts.Length > 0; i++)
            {
                int index = _next;
                _next = (_next + 1) % _hearts.Length;
                SpriteRenderer heart = _hearts[index];

                // 하나면 가운데, 여럿이면 황금비로 좌우에 흩는다 (왼쪽부터 차례로 놓으면 사선으로 줄을 선다).
                float side = count > 1 ? (Mathf.Repeat((i + Half) * SpreadStep, 1f) - Half) * _feel.HeartSpread : 0f;
                _origins[index] = new Vector3(at.x + side, at.y, _places[index].position.z);
                _starts[index] = Time.time + i * _feel.HeartStaggerSeconds;
                _scales[index] = scale;
                PopCount++;

                // 제 차례까지는 보이지 않는다.
                heart.color = Color.clear;
                _places[index].position = _origins[index];
                if (!heart.enabled)
                {
                    heart.enabled = true;
                    _activeCount++;
                }
            }
        }

        // 하트 하나: 작게 시작해 살짝 넘었다 제 크기가 되고, 처음에 빨리 떠올라 천천히 멎으며 옅어진다.
        private void Tick(int index, float progress)
        {
            if (progress < 0f)
            {
                return;
            }

            SpriteRenderer heart = _hearts[index];
            if (progress >= 1f)
            {
                heart.enabled = false;
                _activeCount--;
                return;
            }

            float grown = Mathf.Clamp01(progress / PopShare);
            float size = (Mathf.Lerp(PopFromScale, 1f, grown) + Mathf.Sin(grown * Mathf.PI) * PopOvershoot) * _scales[index];
            float left = 1f - progress;
            _places[index].position = _origins[index] + Vector3.up * (_feel.HeartRise * (1f - left * left));
            _places[index].localScale = new Vector3(size, size, 1f);
            heart.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(FadeFromShare, 1f, progress));
        }

        private void HideAll()
        {
            for (int i = 0; i < _hearts.Length; i++)
            {
                // 씬이 내려갈 때는 먼저 파괴됐을 수 있다.
                if (_hearts[i] != null)
                {
                    _hearts[i].enabled = false;
                }
            }

            _activeCount = 0;
        }

        // 옛 지역의 자리에 남은 하트를 새 지역에 그리지 않는다.
        private void OnRegionEntered(RegionEntered message)
        {
            HideAll();
        }
    }
}
