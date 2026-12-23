using UnityEngine;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.View
{
    /// <summary>홀의 배치를 도형으로 그린다. 홀을 열 때 한 번 만들고 그 뒤로 바뀌지 않는다.</summary>
    internal sealed class ShapeRoom
    {
        private const float BookLength = 0.6f;
        private const float BookThickness = 0.3f;
        private const float StripeGap = 0.55f;
        private const float StripeWidth = 0.06f;
        private const float OtherCatScale = 0.95f;
        private const float WaveGap = 0.5f;
        private const float WaveStep = 0.12f;
        private const float WaveInset = 0.15f;
        private const float WaveHeight = 0.07f;
        private const float WaveTurns = 7f;
        private const float MarkGap = 0.75f;
        private const float GrainSize = 0.1f;
        private const float SlopeMarkWidth = 0.34f;

        // 가파를수록 표시가 길다 (끄는 힘 1 u/s² 에)
        private const float SlopeMarkLength = 0.16f;
        private const float BoxSize = 0.95f;
        private const float BoxHole = 0.66f;

        private readonly ShapePen _pen;

        public ShapeRoom(ShapeSprites shapes, Transform parent, Material material, HoleData hole, ShotTuning tuning)
        {
            _pen = new ShapePen(shapes, parent, material, "Room");
            DrawFloor(hole);
            foreach (ZoneData zone in hole.Zones) DrawZone(zone);
            foreach (WallSegment wall in hole.Walls) DrawWall(wall, (float)tuning.WallHalfThickness);
            foreach (BoxData box in hole.Boxes) DrawBoxes(box);
            foreach (MochiData mochi in hole.Mochis) DrawMochi(mochi);
            foreach (PusherData nabi in hole.Nabis) DrawPusher("Nabi", nabi, ShapePalette.OtherCat, ShapePalette.OtherCatEar);
            foreach (PusherData kkami in hole.Kkamis) DrawPusher("Kkami", kkami, ShapePalette.Kkami, ShapePalette.KkamiEar);
            DrawCup(hole, (float)tuning.CupRadius);
            Vector2 tee = new Vector2((float)hole.TeeX, (float)hole.TeeY);
            _pen.Stamp("Tee", shapes.Disc, ShapePalette.Fade(Color.white, 0.22f), ShapePalette.ZoneMarkOrder, tee, Vector2.one * 0.9f);
        }

        public Transform Root => _pen.Root;

        private void DrawFloor(HoleData hole)
        {
            Rect floor = HoleFraming.BoundsOf(hole);
            _pen.Stamp("Floor", _pen.Shapes.Square, ShapePalette.Floor, ShapePalette.FloorOrder, floor.center, floor.size);
        }

        private void DrawZone(ZoneData zone)
        {
            if (zone.IsCircle)
            {
                DrawCatnip(new Vector2((float)zone.X1, (float)zone.Y1), (float)zone.X2);
                return;
            }

            var min = new Vector2((float)zone.X1, (float)zone.Y1);
            var max = new Vector2((float)zone.X2, (float)zone.Y2);
            _pen.Stamp(zone.Kind.ToString(), _pen.Shapes.Square, FillOf(zone.Kind), ShapePalette.ZoneOrder, (min + max) * 0.5f, max - min);

            // 색이 아니라 무늬로도 갈린다
            switch (zone.Kind)
            {
                case ZoneKind.Water:
                    DrawWaves(min, max);
                    break;
                case ZoneKind.Sand:
                    DrawMarks(min, max, _pen.Shapes.Disc, ShapePalette.SandGrain, Vector2.one * GrainSize, 0f);
                    break;
                case ZoneKind.Slope:
                    float degrees = Mathf.Atan2((float)zone.PullY, (float)zone.PullX) * Mathf.Rad2Deg - 90f;
                    float length = SlopeMarkLength * new Vector2((float)zone.PullX, (float)zone.PullY).magnitude;
                    DrawMarks(min, max, _pen.Shapes.Triangle, ShapePalette.SlopeMark, new Vector2(SlopeMarkWidth, length), degrees);
                    break;
                case ZoneKind.Foil:
                    DrawStripes(min, max, false, ShapePalette.FoilCrease);
                    DrawStripes(min, max, true, ShapePalette.FoilCrease);
                    break;
                default:
                    DrawStripes(min, max, false, ShapePalette.SunRay);
                    break;
            }
        }

        private static Color FillOf(ZoneKind kind)
        {
            switch (kind)
            {
                case ZoneKind.Water: return ShapePalette.Water;
                case ZoneKind.Sand: return ShapePalette.Sand;
                case ZoneKind.Slope: return ShapePalette.Slope;
                case ZoneKind.Foil: return ShapePalette.Foil;
                default: return ShapePalette.Fade(ShapePalette.Sun, 0.75f);
            }
        }

        private void DrawWaves(Vector2 min, Vector2 max)
        {
            int rows = Mathf.Max(1, Mathf.FloorToInt((max.y - min.y) / WaveGap));
            int points = Mathf.Max(2, Mathf.CeilToInt((max.x - min.x - 2f * WaveInset) / WaveStep));
            for (int row = 0; row < rows; row++)
            {
                LineRenderer wave = _pen.AddLine("Wave", ShapePalette.Wave, StripeWidth, ShapePalette.ZoneMarkOrder);
                wave.positionCount = points;
                float y = Mathf.Lerp(min.y, max.y, (row + 0.5f) / rows);
                for (int i = 0; i < points; i++)
                {
                    float x = Mathf.Lerp(min.x + WaveInset, max.x - WaveInset, i / (points - 1f));
                    wave.SetPosition(i, new Vector3(x, y + WaveHeight * Mathf.Sin(x * WaveTurns)));
                }
            }
        }

        // 구역을 고르게 채운 표시. 줄마다 반 칸씩 엇갈린다.
        private void DrawMarks(Vector2 min, Vector2 max, Sprite shape, Color color, Vector2 size, float degrees)
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt((max.y - min.y) / MarkGap));
            int columns = Mathf.Max(1, Mathf.RoundToInt((max.x - min.x) / MarkGap));
            for (int row = 0; row < rows; row++)
            {
                float shift = row % 2 == 0 ? 0.25f : 0.75f;
                for (int column = 0; column < columns; column++)
                {
                    var place = new Vector2(Mathf.Lerp(min.x, max.x, (column + shift) / columns), Mathf.Lerp(min.y, max.y, (row + 0.5f) / rows));
                    _pen.Stamp("Mark", shape, color, ShapePalette.ZoneMarkOrder, place, size, degrees);
                }
            }
        }

        private void DrawStripes(Vector2 min, Vector2 max, bool isMirrored, Color color)
        {
            for (float shift = StripeGap - (max.y - min.y); shift < max.x - min.x; shift += StripeGap) DrawStripe(min, max, shift, isMirrored, color);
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

            LineRenderer line = _pen.AddLine("Stripe", color, StripeWidth, ShapePalette.ZoneMarkOrder);
            line.numCapVertices = 0;
            line.positionCount = 2;
            line.SetPosition(0, min + a);
            line.SetPosition(1, min + b);
        }

        private void DrawCatnip(Vector2 center, float radius)
        {
            const int Leaves = 5;
            _pen.Stamp("Catnip", _pen.Shapes.Disc, ShapePalette.Catnip, ShapePalette.ZoneOrder, center, Vector2.one * radius * 2f);
            for (int i = 0; i < Leaves; i++)
            {
                float degrees = i * 360f / Leaves;
                Vector2 place = center + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * Vector2.up) * radius * 0.5f;
                _pen.Stamp("Leaf", _pen.Shapes.Disc, ShapePalette.Leaf, ShapePalette.ZoneMarkOrder, place, new Vector2(radius * 0.32f, radius * 0.72f), degrees);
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
                _pen.Stamp("HighWall", _pen.Shapes.Square, ShapePalette.HighWall, ShapePalette.WallOrder, (from + to) * 0.5f, new Vector2(length + half * 2f, half * 2f), degrees);
                return;
            }

            // 낮은 것은 토막 난 책 더미라 벽과 모양부터 다르다
            int count = Mathf.Max(1, Mathf.RoundToInt(length / BookLength));
            for (int i = 0; i < count; i++)
            {
                Vector2 place = from + along * ((i + 0.5f) / count);
                _pen.Stamp("LowWall", _pen.Shapes.Square, ShapePalette.Book(i), ShapePalette.WallOrder, place, new Vector2(length / count * 0.88f, BookThickness), degrees);
            }
        }

        private void DrawPusher(string name, PusherData cat, Color fur, Color ears)
        {
            const int Prints = 3;
            var place = new Vector2((float)cat.X, (float)cat.Y);
            _pen.Stamp("PusherZone", _pen.Shapes.Ring, ShapePalette.Fade(fur, 0.8f), ShapePalette.ZoneMarkOrder, place, Vector2.one * (float)cat.Radius * 2f);
            Transform body = _pen.AddCat(name, fur, ears, ShapePalette.OtherCatOrder, out _);
            ShapePen.Put(body, place, OtherCatScale);
            Vector2 toward = Quaternion.Euler(0f, 0f, (float)cat.DirectionDegrees) * Vector2.right;
            for (int i = 0; i < Prints; i++)
            {
                Vector2 print = place + toward * ((float)cat.Radius + 0.35f + i * 0.5f);
                _pen.Stamp("Print", _pen.Shapes.Triangle, fur, ShapePalette.ZoneMarkOrder, print, new Vector2(0.42f, 0.3f), (float)cat.DirectionDegrees - 90f);
            }
        }

        // 자는 고양이: 배가 둥글고 눈을 감았다. 공을 품는 크기 그대로 그린다.
        private void DrawMochi(MochiData cat)
        {
            var place = new Vector2((float)cat.X, (float)cat.Y);
            float size = (float)cat.Radius * 2f;
            _pen.Stamp("Mochi", _pen.Shapes.Disc, ShapePalette.Mochi, ShapePalette.OtherCatOrder, place, Vector2.one * size);
            _pen.Stamp("MochiEarLeft", _pen.Shapes.Triangle, ShapePalette.MochiEar, ShapePalette.OtherCatOrder + 1, place + new Vector2(-0.2f, 0.42f) * size, Vector2.one * size * 0.2f, 20f);
            _pen.Stamp("MochiEarRight", _pen.Shapes.Triangle, ShapePalette.MochiEar, ShapePalette.OtherCatOrder + 1, place + new Vector2(0.2f, 0.42f) * size, Vector2.one * size * 0.2f, -20f);
            var eye = new Vector2(0.16f, 0.035f) * size;
            _pen.Stamp("MochiEyeLeft", _pen.Shapes.Square, ShapePalette.Ink, ShapePalette.OtherCatOrder + 1, place + new Vector2(-0.15f, 0.2f) * size, eye);
            _pen.Stamp("MochiEyeRight", _pen.Shapes.Square, ShapePalette.Ink, ShapePalette.OtherCatOrder + 1, place + new Vector2(0.15f, 0.2f) * size, eye);
        }

        // 들어가는 상자는 입이 검고, 나오는 상자에는 나올 쪽의 세모가 있다
        private void DrawBoxes(BoxData box)
        {
            var enter = new Vector2((float)box.InX, (float)box.InY);
            var exit = new Vector2((float)box.OutX, (float)box.OutY);
            _pen.Stamp("BoxIn", _pen.Shapes.Square, ShapePalette.Box, ShapePalette.CupOrder, enter, Vector2.one * BoxSize);
            _pen.Stamp("BoxMouth", _pen.Shapes.Disc, ShapePalette.BoxMouth, ShapePalette.CupOrder + 1, enter, Vector2.one * BoxHole);
            _pen.Stamp("BoxOut", _pen.Shapes.Square, ShapePalette.Box, ShapePalette.CupOrder, exit, Vector2.one * BoxSize);
            _pen.Stamp("BoxArrow", _pen.Shapes.Triangle, ShapePalette.BoxMouth, ShapePalette.CupOrder + 1, exit, Vector2.one * BoxHole, (float)box.OutDegrees - 90f);
        }

        private void DrawCup(HoleData hole, float radius)
        {
            const float PoleHeight = 1.15f;
            var cup = new Vector2((float)hole.CupX, (float)hole.CupY);
            _pen.Stamp("CupRim", _pen.Shapes.Disc, Color.white, ShapePalette.CupOrder, cup, Vector2.one * (radius + 0.07f) * 2f);
            _pen.Stamp("Cup", _pen.Shapes.Disc, ShapePalette.Cup, ShapePalette.CupOrder + 1, cup, Vector2.one * radius * 2f);
            _pen.Stamp("Pole", _pen.Shapes.Square, Color.white, ShapePalette.CupOrder + 2, cup + Vector2.up * PoleHeight * 0.5f, new Vector2(0.07f, PoleHeight));
            _pen.Stamp("Flag", _pen.Shapes.Triangle, ShapePalette.Flag, ShapePalette.CupOrder + 2, cup + new Vector2(0.3f, PoleHeight - 0.2f), new Vector2(0.46f, 0.6f), -90f);
        }
    }
}
