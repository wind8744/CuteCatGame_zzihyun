using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>판이 아닌 장면 (첫 장면과 엔딩) 의 바탕: 방과 빈 당구대, 어둠. 때가 흐르고, 누르면 다음 마디로 건너뛴다.</summary>
    internal abstract class TableScene
    {
        private readonly GameObject _root;
        private readonly RoomView _room;
        private readonly SpriteRenderer _dark;

        /// <param name="ends">마디마다 끝나는 때 (초). 마지막 것이 장면의 끝이다.</param>
        protected TableScene(PoolShapesAsset shapes, TableStyle style, PoolTable table, NightSky sky, float[] ends)
        {
            Ends = ends;
            Table = table;
            _root = new GameObject(GetType().Name);
            Room = new SpritePen(_root.transform, shapes.Material, "Room");
            Pen = new SpritePen(_root.transform, shapes.Material, "Table");
            _room = new RoomView(Room, style, sky, (float)table.Width, (float)table.Length);
            Pen.Add("Table", style.Table, ViewOrder.Table, Color.white);
            for (int i = 0; i < table.PocketCount; i++)
            {
                const float RimSize = 1.22f;
                ref readonly Pocket hole = ref table.PocketAt(i);
                var place = new Vector2((float)hole.X, (float)hole.Y);
                float across = (float)hole.Radius * 2f;
                SpritePen.Put(Pen.Add("Hole", shapes.Disc, ViewOrder.Hole, PoolPalette.Hole), place, across);
                SpritePen.Put(Pen.Add("HoleRim", shapes.Ring, ViewOrder.HoleRim, PoolPalette.Lamp), place, across * RimSize);
            }

            _dark = Room.Add("Dark", shapes.Square, ViewOrder.Dark, PoolPalette.Night);
        }

        /// <summary>흐른 초.</summary>
        public float Time { get; private set; }

        public bool IsOver => Time >= Ends[Ends.Length - 1];
        protected float[] Ends { get; }
        protected PoolTable Table { get; }
        protected SpritePen Room { get; }
        protected SpritePen Pen { get; }

        /// <summary>지금 마디의 끝으로 건너뛴다.</summary>
        public void Skip()
        {
            foreach (float end in Ends)
            {
                if (end <= Time) continue;
                Time = end;
                return;
            }
        }

        public void Draw(TableLayout layout, float seconds)
        {
            Time = Mathf.Min(Time + seconds, Ends[Ends.Length - 1]);
            _room.Draw(layout);
            Vector2 low = layout.ToTable(Vector2.zero);
            Vector2 high = layout.ToTable(layout.Screen);

            // 늘인 네모는 가장자리가 번진다. 번진 데가 화면 밖에 오게 넉넉히 덮는다.
            const float Beyond = 0.5f;
            SpritePen.Cover(_dark, Rect.MinMaxRect(low.x - Beyond, low.y - Beyond, high.x + Beyond, high.y + Beyond));
            SpritePen.Fade(_dark, Darkness);
            Play(layout, seconds);
        }

        public virtual void Release()
        {
            Object.Destroy(_root);
        }

        /// <summary>창턱의 초크가 제자리에 있나.</summary>
        protected void ShowChalk(bool isThere) => _room.ShowChalk(isThere);

        /// <summary>지금 방이 얼마나 어두운가 0–1.</summary>
        protected abstract float Darkness { get; }

        protected abstract void Play(TableLayout layout, float seconds);

        /// <summary>from 부터 to 까지의 때에서 지금이 어디쯤인가 0–1.</summary>
        protected float ShareOf(float from, float to) => Mathf.Clamp01((Time - from) / (to - from));
    }
}
