using System.Collections;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 조종 걸음(M10d S1) 시험의 부모: 몸의 자리와 열린 방향을 재는 도우미. 가상 게임패드·키보드(Pad, Keys, HoldStick, HoldKeys)는 SceneTestBase 에 있다 (M10d S4a).
    /// </summary>
    public abstract class SteerTestBase : SceneTestBase
    {
        // 걷는 중인지 볼 때 이만큼(칸)은 움직여야 한다.
        protected const float WalkedCells = 0.3f;

        // 서 있는지 볼 때 허용하는 흔들림 (월드 단위).
        protected const float StillTolerance = 0.0001f;

        /// <summary>몸의 자리 (격자 좌표: 칸 (x, y) 가 [x, x+1) × [y, y+1)).</summary>
        protected Vector2 BodyPosition => World.CurrentRegion.WorldToGrid(Player.transform.position);

        /// <summary>그 칸에서 그 방향으로 cells 칸이 전부 걸을 수 있으면 true.</summary>
        protected bool IsOpenRun(Vector2Int from, Vector2Int direction, int cells)
        {
            WalkGrid grid = World.CurrentRegion.WalkGrid;
            for (int i = 1; i <= cells; i++)
            {
                if (!grid.IsWalkable(from + direction * i))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>그 칸에서 cells 칸이 곧게 열린 첫 방향 (오른쪽, 왼쪽, 위, 아래 순). 없으면 실패한다.</summary>
        protected Vector2Int OpenDirection(Vector2Int from, int cells)
        {
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            for (int i = 0; i < directions.Length; i++)
            {
                if (IsOpenRun(from, directions[i], cells))
                {
                    return directions[i];
                }
            }

            Assert.Fail(from + " 에서 " + cells + " 칸 곧게 열린 방향이 없다");
            return default;
        }

        /// <summary>스틱을 direction 으로 밀고 고양이가 WalkedCells 넘게 걸을 때까지 기다린다 (걷기가 시작됐다는 전제).</summary>
        protected IEnumerator SteerUntilWalking(Vector2Int direction)
        {
            Vector2 start = BodyPosition;
            HoldStick(direction);
            yield return PlayModeTestHelpers.WaitUntil(
                () => (BodyPosition - start).magnitude > WalkedCells, "스틱을 " + direction + " 쪽으로 밀어 걷기 시작함");
        }
    }
}
