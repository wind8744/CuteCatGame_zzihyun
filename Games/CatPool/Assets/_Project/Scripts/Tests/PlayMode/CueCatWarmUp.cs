#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.View;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 할당을 재기 전에 치러 나온 고양이를 네 쪽으로 한 번씩 뛰게 한다. 그림을 고르는 메서드는 처음 불릴 때 Mono 가 컴파일하며 글 하나를 할당하는데 (프로세스마다 한 번),
    /// 위로 뛰는 것은 공과 자리에 따라 판의 뒤에야 처음 나오기도 해서 재는 가운데 1 이 섞였다 (M2 S6). 되풀이하는 할당은 이것으로 가려지지 않는다.
    /// </summary>
    internal sealed class CueCatWarmUp
    {
        private const float Frame = 1f / 60f;
        private const int FramesOut = 30;
        private static readonly Vector2[] s_ways = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        private readonly GameObject _root = new GameObject(nameof(CueCatWarmUp));
        private readonly CueCat _cat;
        private readonly Vector2 _middle;

        public CueCatWarmUp(TablePlan plan, PoolShapesAsset shapes)
        {
            var looks = AssetDatabase.LoadAssetAtPath<CatLooksAsset>("Assets/_Project/Data/SO_CatLooks_Main.asset");
            var art = AssetDatabase.LoadAssetAtPath<TableArtAsset>("Assets/_Project/Data/SO_TableArt_Main.asset");
            var style = new TableStyle(art, looks, default, false);
            var pen = new SpritePen(_root.transform, shapes.Material, "Cats");
            _cat = new CueCat(pen, plan, new PrintView(pen, shapes, style, plan), style.Mine, style.Mine, 0);
            _middle = new Vector2((float)plan.Width, (float)plan.Length) * 0.5f;
        }

        /// <summary>한 번에 모두: 만들고, 뛰고, 치운다.</summary>
        public static void Once(TablePlan plan, PoolShapesAsset shapes)
        {
            var warm = new CueCatWarmUp(plan, shapes);
            warm.Run();
            warm.Clear();
        }

        /// <summary>네 쪽마다 뛰어나와 치고, 구르는 동안 돌아간다.</summary>
        public void Run()
        {
            const float Far = 0.4f;
            const float Power = 0.5f;
            foreach (Vector2 way in s_ways)
            {
                Vector2 home = _middle - way * Far;
                for (int i = 0; i < FramesOut; i++) _cat.Draw(true, home, default, _middle, way, Power, float.PositiveInfinity, Frame);
                _cat.Strike(home, default, _middle, way);
                for (int i = 0; i < FramesOut; i++) _cat.Draw(false, home, default, _middle, way, 0f, i * Frame, Frame);
            }
        }

        public void Clear()
        {
            _cat.Release();
            Object.Destroy(_root);
        }
    }
}
#endif
