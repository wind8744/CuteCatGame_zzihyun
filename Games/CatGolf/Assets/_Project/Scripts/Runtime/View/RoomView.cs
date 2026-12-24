using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>홀의 움직이지 않는 것: 방 밖의 무늬, 구운 방, 티, 컵, 모찌의 방석. 홀을 열 때 한 번 만든다. 움직이는 장치는 GimmickView 가 그린다.</summary>
    internal sealed class RoomView
    {
        // 가장 넓은 화면(정사각형에 가까운 iPad 의 창)과 다가간 카메라까지 덮는다. 무늬 한 칸은 4 u 다.
        private const float BackdropSize = 48f;
        private const float BackdropTile = 4f;

        public RoomView(PlayArtAsset art, Transform parent, HoleData hole, Sprite picture, bool isFlipped, Sprite backdrop)
        {
            var pen = new SpritePen(parent, art.SpriteMaterial, "Room");
            Vector2 center = HoleFraming.BoundsOf(hole).center;
            SpriteRenderer around = pen.Add("Backdrop", backdrop, ViewOrder.Backdrop);
            around.drawMode = SpriteDrawMode.Tiled;
            around.size = Vector2.one * BackdropSize;
            around.transform.localPosition = new Vector2(0f, Mathf.Round(center.y / BackdropTile) * BackdropTile);

            // 방 그림의 축은 방의 원점이라 뒤집으면 뒤집은 배치와 맞는다. 티와 컵은 그림에 없고 아래에서 따로 놓는다.
            pen.Add("Floor", picture, ViewOrder.Floor).flipX = isFlipped;
            SpritePen.Put(pen.Add("Tee", art.TeeMat, ViewOrder.Mat).transform, new Vector2((float)hole.TeeX, (float)hole.TeeY));
            SpritePen.Put(pen.Add("Cup", art.CupHole, ViewOrder.Cup).transform, new Vector2((float)hole.CupX, (float)hole.CupY));
            foreach (MochiData mochi in hole.Mochis)
            {
                SpritePen.Put(pen.Add("Cushion", art.MochiCushion, ViewOrder.Mat).transform, new Vector2((float)mochi.X, (float)mochi.Y));
            }
        }
    }
}
