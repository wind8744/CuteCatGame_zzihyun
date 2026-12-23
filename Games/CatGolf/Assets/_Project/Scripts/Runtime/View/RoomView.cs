using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>
    /// 홀의 움직이지 않는 것: 방 밖의 무늬, 바닥, 티, 컵, 모찌의 방석. 홀을 열 때 한 번 만든다.
    /// 구운 그림이 없는 홀은 바닥과 벽을 ShapeRoom 이 도형으로 그린다. 움직이는 장치는 GimmickView 가 그린다.
    /// </summary>
    internal sealed class RoomView
    {
        // 가장 넓은 화면(정사각형에 가까운 iPad 의 창)과 다가간 카메라까지 덮는다. 무늬 한 칸은 4 u 다.
        private const float BackdropSize = 48f;
        private const float BackdropTile = 4f;

        public RoomView(PlayArtAsset art, ShapeSprites shapes, Transform parent, HoleData hole, ShotTuning tuning, Sprite picture, Sprite courseBackdrop)
        {
            var pen = new SpritePen(parent, art.SpriteMaterial, "Room");
            if (picture != null)
            {
                Vector2 center = HoleFraming.BoundsOf(hole).center;
                SpriteRenderer backdrop = pen.Add("Backdrop", courseBackdrop != null ? courseBackdrop : art.Backdrop, ViewOrder.Backdrop);
                backdrop.drawMode = SpriteDrawMode.Tiled;
                backdrop.size = Vector2.one * BackdropSize;
                backdrop.transform.localPosition = new Vector2(0f, Mathf.Round(center.y / BackdropTile) * BackdropTile);
                pen.Add("Floor", picture, ViewOrder.Floor);
            }
            else
            {
                new ShapeRoom(shapes, pen.Root, art.SpriteMaterial, hole, tuning);
            }

            SpritePen.Put(pen.Add("Tee", art.TeeMat, ViewOrder.Mat).transform, new Vector2((float)hole.TeeX, (float)hole.TeeY));
            SpritePen.Put(pen.Add("Cup", art.CupHole, ViewOrder.Cup).transform, new Vector2((float)hole.CupX, (float)hole.CupY));
            foreach (MochiData mochi in hole.Mochis)
            {
                SpritePen.Put(pen.Add("Cushion", art.MochiCushion, ViewOrder.Mat).transform, new Vector2((float)mochi.X, (float)mochi.Y));
            }
        }
    }
}
