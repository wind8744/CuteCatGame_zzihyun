#if UNITY_EDITOR
using UnityEngine;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>그리기 바로 전의 칠판을 프레임마다 본다. 막 만든 당구대가 아직 놓이지 않은 채 한 프레임 보이면 센다.</summary>
    [DefaultExecutionOrder(32000)]
    internal sealed class BoardWatch : MonoBehaviour
    {
        // 칠판은 화면의 위쪽에 선다. 놓이기 전에는 원점에 있다.
        private const float Lowest = 0.75f;

        public int Boards { get; private set; }
        public int Misplaced { get; private set; }

        private void LateUpdate()
        {
            foreach (SpriteRenderer shape in FindObjectsByType<SpriteRenderer>())
            {
                if (shape.name != "Board" || !shape.enabled) continue;
                Boards++;
                if (Camera.main.WorldToViewportPoint(shape.bounds.center).y < Lowest) Misplaced++;
            }
        }
    }
}
#endif
