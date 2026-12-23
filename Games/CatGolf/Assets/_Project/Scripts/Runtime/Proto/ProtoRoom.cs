using UnityEngine;
using CatGames.CatGolf.Sim;
using CatGames.CatGolf.View;

namespace CatGames.CatGolf.Proto
{
    /// <summary>임시 판의 방 (S1b): 홀의 배치를 도형으로 그린다. 홀을 열 때 한 번 만들고 그 뒤로 바뀌지 않는다.</summary>
    internal sealed class ProtoRoom
    {
        private const float BookLength = 0.6f;
        private const float BookThickness = 0.3f;
        private const float StripeGap = 0.55f;
        private const float StripeWidth = 0.06f;
        private const float OtherCatScale = 0.95f;

        private readonly ProtoPen _pen;

        public ProtoRoom(ProtoShapes shapes, Transform parent, Material material, HoleData hole, ShotTuning tuning)
        {
            _pen = new ProtoPen(shapes, parent, material, "Room");
            DrawFloor(hole);
            foreach (ZoneData zone in hole.Zones) DrawZone(zone);
            foreach (WallSegment wall in hole.Walls) DrawWall(wall, (float)tuning.WallHalfThickness);
            foreach (PusherData nabi in hole.Nabis) DrawPusher(nabi);
            DrawCup(hole, (float)tuning.CupRadius);
            Vector2 tee = new Vector2((float)hole.TeeX, (float)hole.TeeY);
            _pen.Stamp("Tee", shapes.Disc, ProtoPalette.Fade(Color.white, 0.22f), ProtoPalette.ZoneMarkOrder, tee, Vector2.one * 0.9f);
        }

        public Transform Root => _pen.Root;

        private void DrawFloor(HoleData hole)
        {
            Rect floor = HoleFraming.BoundsOf(hole);
            _pen.Stamp("Floor", _pen.Shapes.Square, ProtoPalette.Floor, ProtoPalette.FloorOrder, floor.center, floor.size);
        }

        private void DrawZone(ZoneData zone)
        {
            if (zone.IsCircle)
            {
                DrawCatnip(new Vector2((float)zone.X1, (float)zone.Y1), (float)zone.X2);
                return;
            }

            bool isFoil = zone.Kind == ZoneKind.Foil;
            var min = new Vector2((float)zone.X1, (float)zone.Y1);
            var max = new Vector2((float)zone.X2, (float)zone.Y2);
            Color fill = isFoil ? ProtoPalette.Foil : ProtoPalette.Fade(ProtoPalette.Sun, 0.75f);
            _pen.Stamp(zone.Kind.ToString(), _pen.Shapes.Square, fill, ProtoPalette.ZoneOrder, (min + max) * 0.5f, max - min);
            Color stripe = isFoil ? ProtoPalette.FoilCrease : ProtoPalette.SunRay;

            // 은박지는 구김이 엇갈리고, 볕은 한쪽으로 비스듬하다. 색이 아니라 무늬로도 갈린다.
            for (float shift = StripeGap - (max.y - min.y); shift < max.x - min.x; shift += StripeGap)
            {
                DrawStripe(min, max, shift, false, stripe);
                if (isFoil) DrawStripe(min, max, shift, true, stripe);
            }
        }

        private void DrawStripe(Vector2 min, Vector2 max, float shift, bool isMirrored, Color color)
        {
            Vector2 size = max - min;
            float from = Mathf.Max(shift, 0f);
            float to = Mathf.Min(shift + size.y, size.x);
            if (to - from < StripeWidth) return;
            var a = new Vector2(from, from - shift);
            var b = new Vector2(to, to - shift);
            if (isMirrored)
            {
                a.x = size.x - a.x;
                b.x = size.x - b.x;
            }

            LineRenderer line = _pen.AddLine("Stripe", color, StripeWidth, ProtoPalette.ZoneMarkOrder);
            line.numCapVertices = 0;
            line.positionCount = 2;
            line.SetPosition(0, min + a);
            line.SetPosition(1, min + b);
        }

        private void DrawCatnip(Vector2 center, float radius)
        {
            const int Leaves = 5;
            _pen.Stamp("Catnip", _pen.Shapes.Disc, ProtoPalette.Catnip, ProtoPalette.ZoneOrder, center, Vector2.one * radius * 2f);
            for (int i = 0; i < Leaves; i++)
            {
                float degrees = i * 360f / Leaves;
                Vector2 place = center + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * Vector2.up) * radius * 0.5f;
                _pen.Stamp("Leaf", _pen.Shapes.Disc, ProtoPalette.Leaf, ProtoPalette.ZoneMarkOrder, place, new Vector2(radius * 0.32f, radius * 0.72f), degrees);
            }
        }

        private void DrawWall(WallSegment wall, float half)
        {
            var from = new Vector2((float)wall.X1, (float)wall.Y1);
            var to = new Vector2((float)wall.X2, (float)wall.Y2);
            Vector2 along = to - from;
            float length = along.magnitude;
            float degrees = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            if (wall.IsHigh)
            {
                _pen.Stamp("HighWall", _pen.Shapes.Square, ProtoPalette.HighWall, ProtoPalette.WallOrder, (from + to) * 0.5f, new Vector2(length + half * 2f, half * 2f), degrees);
                return;
            }

            // 낮은 것은 토막 난 책 더미라 벽과 모양부터 다르다
            int count = Mathf.Max(1, Mathf.RoundToInt(length / BookLength));
            for (int i = 0; i < count; i++)
            {
                Vector2 place = from + along * ((i + 0.5f) / count);
                _pen.Stamp("LowWall", _pen.Shapes.Square, ProtoPalette.Book(i), ProtoPalette.WallOrder, place, new Vector2(length / count * 0.88f, BookThickness), degrees);
            }
        }

        private void DrawPusher(PusherData cat)
        {
            const int Prints = 3;
            var place = new Vector2((float)cat.X, (float)cat.Y);
            _pen.Stamp("PusherZone", _pen.Shapes.Ring, ProtoPalette.Fade(ProtoPalette.OtherCat, 0.8f), ProtoPalette.ZoneMarkOrder, place, Vector2.one * (float)cat.Radius * 2f);
            Transform body = _pen.AddCat("Nabi", ProtoPalette.OtherCat, ProtoPalette.OtherCatEar, ProtoPalette.OtherCatOrder, out _);
            ProtoPen.Put(body, place, OtherCatScale);
            Vector2 toward = Quaternion.Euler(0f, 0f, (float)cat.DirectionDegrees) * Vector2.right;
            for (int i = 0; i < Prints; i++)
            {
                Vector2 print = place + toward * ((float)cat.Radius + 0.35f + i * 0.5f);
                _pen.Stamp("Print", _pen.Shapes.Triangle, ProtoPalette.OtherCat, ProtoPalette.ZoneMarkOrder, print, new Vector2(0.42f, 0.3f), (float)cat.DirectionDegrees - 90f);
            }
        }

        private void DrawCup(HoleData hole, float radius)
        {
            const float PoleHeight = 1.15f;
            var cup = new Vector2((float)hole.CupX, (float)hole.CupY);
            _pen.Stamp("CupRim", _pen.Shapes.Disc, Color.white, ProtoPalette.CupOrder, cup, Vector2.one * (radius + 0.07f) * 2f);
            _pen.Stamp("Cup", _pen.Shapes.Disc, ProtoPalette.Cup, ProtoPalette.CupOrder + 1, cup, Vector2.one * radius * 2f);
            _pen.Stamp("Pole", _pen.Shapes.Square, Color.white, ProtoPalette.CupOrder + 2, cup + Vector2.up * PoleHeight * 0.5f, new Vector2(0.07f, PoleHeight));
            _pen.Stamp("Flag", _pen.Shapes.Triangle, ProtoPalette.Flag, ProtoPalette.CupOrder + 2, cup + new Vector2(0.3f, PoleHeight - 0.2f), new Vector2(0.46f, 0.6f), -90f);
        }
    }
}
