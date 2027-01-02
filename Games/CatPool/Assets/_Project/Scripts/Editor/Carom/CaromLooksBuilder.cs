using System;
using System.Linq;
using CatGames.CatPool.Data;
using CatGames.CatPool.Progress;
using CatGames.CatPool.View;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatPool.Editor
{
    /// <summary>옆 당구대의 그림과 연출의 때를 에셋으로 묶는다 (PoolLooksBuilder 와 같은 꼴). 두 번 돌려도 같다. 때와 손의 값은 에셋에서 고친 것을 지킨다.</summary>
    internal static class CaromLooksBuilder
    {
        private const string Group = "Carom";

        private static readonly string[] s_digits = { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine" };

        public static void Build()
        {
            PoolDataBuilder.LoadOrCreate<CaromFeelAsset>(CaromPaths.Feel);
            var art = PoolDataBuilder.LoadOrCreate<CaromArtAsset>(CaromPaths.Art);
            SceneFields.Fill(art, ("_pillow", Find("Pillow")), ("_tipBall", Find("TipBall")), ("_bead", Find("Bead")));
            SceneFields.FillArray(art, "_tables", Enum.GetValues(typeof(ClothChoice)).Cast<ClothChoice>().Select(FindTable).ToArray());
            SceneFields.FillArray(art, "_balls", Find("BallMine"), Find("BallRival"), Find("BallRed"));
            SceneFields.FillArray(art, "_dots", Find("DotMine"), Find("DotRival"), Find("DotRed"));
            SceneFields.FillArray(art, "_digits", s_digits.Select(Find).ToArray());
        }

        // 천마다 그림 한 장이 아틀라스 한 쪽이라 묶음이 따로다. 초록은 공과 함께 있다.
        private static UnityEngine.Sprite FindTable(ClothChoice cloth)
        {
            return cloth == ClothChoice.Green ? Find("Table") : PoolArtBuilder.Art(Group + "Cloth" + cloth, Group + "_Table" + cloth);
        }

        private static UnityEngine.Sprite Find(string name) => PoolArtBuilder.Art(Group, Group + "_" + name);
    }
}
