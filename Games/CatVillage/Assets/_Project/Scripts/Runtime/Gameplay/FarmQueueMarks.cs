using UnityEngine;
using CatGames.CatVillage.Data;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 밭 끌기의 예약 칸에 발자국을 찍는다. 발자국은 끈 방향을 보고, 다음 차례의 칸이 더 진하다. 고양이가 그 칸의 일을 하면 사라진다.
    /// 발자국은 Awake 에서 본(자식 하나)을 예약 상한만큼 복제해 둔 작은 풀이고, 같은 그림·재질이라 한 번에 그려진다. Show 는 할당이 없다.
    /// </summary>
    public sealed class FarmQueueMarks : MonoBehaviour
    {
        // 발자국 그림은 발가락이 위(+y)를 본다. 끈 방향의 각도에서 이만큼 돌려 맞춘다.
        private const float SpriteForwardDegrees = 90f;

        [SerializeField] private SpriteRenderer _template;
        [SerializeField] private GameSettings _settings;
        [SerializeField] private Color _color = new Color(1f, 0.957f, 0.886f, 1f);
        [SerializeField, Range(0f, 1f)] private float _nextAlpha = 0.92f;
        [SerializeField, Range(0f, 1f)] private float _restAlpha = 0.6f;

        private SpriteRenderer[] _marks;

        /// <summary>지금 보이는 발자국의 수.</summary>
        public int VisibleCount { get; private set; }

        private void Awake()
        {
            // 첫 칸은 탭이 맡으므로 남은 예약은 상한보다 하나 적다. 넉넉히 상한만큼 둔다.
            int count = _settings.FarmDragMaxCells;
            _marks = new SpriteRenderer[count];
            _template.enabled = false;
            Transform root = transform;
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer mark = Instantiate(_template, root);
                mark.enabled = false;
                _marks[i] = mark;
            }
        }

        /// <summary>index 번째 발자국 (0 이 다음 차례). 보이지 않으면 enabled 가 false 다.</summary>
        public SpriteRenderer GetMark(int index)
        {
            return _marks[index];
        }

        /// <summary>남은 예약 칸마다 발자국을 그 지역의 칸 위에 놓고 나머지는 숨긴다. region 이 없으면 모두 숨긴다.</summary>
        public void Show(FarmDragQueue queue, Region region)
        {
            int shown = region == null ? 0 : Mathf.Min(queue.PendingCount, _marks.Length);
            for (int i = 0; i < shown; i++)
            {
                Vector2Int cell = queue.GetPending(i);
                Vector2Int previous = queue.GetPendingPrevious(i);
                Vector2Int direction = cell - previous;
                float degrees = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - SpriteForwardDegrees;

                SpriteRenderer mark = _marks[i];
                Transform markTransform = mark.transform;
                markTransform.SetPositionAndRotation(region.CellToWorld(cell), Quaternion.Euler(0f, 0f, degrees));
                Color color = _color;
                color.a = i == 0 ? _nextAlpha : _restAlpha;
                mark.color = color;
                mark.enabled = true;
            }

            for (int i = shown; i < VisibleCount; i++)
            {
                _marks[i].enabled = false;
            }

            VisibleCount = shown;
        }
    }
}
