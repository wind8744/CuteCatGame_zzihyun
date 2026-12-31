using UnityEngine;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 겨눔선과 흰 공 뒤에 선 앞다리. 선은 ShotPreview 가 준 점만 잇는다: 흰 공의 길, 유령 공, 갈라지는 두 짧은 선.
    /// 짧은 선이 앉은 고양이에 닿으면 화살촉 대신 그 편의 색으로 가로막는 빗장이 선다. 흰 공이 구멍으로 곧장 가면 선이 구멍에서 끝난다.
    /// </summary>
    internal sealed class AimView
    {
        private const float CueWidth = 0.009f;
        private const float ObjectWidth = 0.016f;
        private const float ArrowSize = 0.045f;
        private const float CuePawGap = 0.05f;
        private const float CuePawPull = 0.11f;
        private const float LegLength = 0.17f;
        private const float LegUnit = 0.24f;
        private const float CuffWidth = 0.03f;
        private const float CuffLength = 0.06f;
        private const float BarWidth = 0.024f;
        private const float BarLength = 0.1f;

        private readonly MatchSetup _setup;
        private readonly SpriteRenderer _cueLine;
        private readonly SpriteRenderer _cueAfter;
        private readonly SpriteRenderer _objectLine;
        private readonly SpriteRenderer _objectArrow;
        private readonly SpriteRenderer _ghost;
        private readonly SpriteRenderer _leg;
        private readonly SpriteRenderer _cuff;
        private readonly SpriteRenderer _bar;
        private readonly CatLooksAsset.Look _mine;
        private readonly CatLooksAsset.Look _rival;

        public AimView(SpritePen pen, PoolShapesAsset shapes, MatchSetup setup, CatLooksAsset.Look mine, CatLooksAsset.Look rival)
        {
            _setup = setup;
            _mine = mine;
            _rival = rival;
            _cueLine = pen.Add("CueLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _cueAfter = pen.Add("CueAfter", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectLine = pen.Add("ObjectLine", shapes.Square, ViewOrder.Line, PoolPalette.Line);
            _objectArrow = pen.Add("ObjectArrow", shapes.Chevron, ViewOrder.Arrow, PoolPalette.Line);
            _ghost = pen.Add("Ghost", shapes.Ring, ViewOrder.Ghost, PoolPalette.Line);
            _leg = pen.AddPanel("CueLeg", mine.Leg, ViewOrder.CueLeg, mine.Tint);
            _cuff = pen.AddPanel("CueCuff", shapes.Arm, ViewOrder.CueCuff, PoolPalette.Of(MatchPlay.Me));
            _bar = pen.AddPanel("Bar", shapes.Arm, ViewOrder.Arrow, Color.white);
        }

        /// <summary>흰 공을 치는 앞다리의 뿌리: 고양이가 서는 데.</summary>
        public static Vector2 LegRoot(PoolTable table, Vector2 cue, Vector2 toward, float power) => TipAt(table, cue, toward, power, out float length) - toward * length;

        /// <param name="power">지금 당긴 세기 0–1.</param>
        /// <param name="isPulling">띠를 당기고 있다.</param>
        /// <param name="isCatThere">고양이가 흰 공 뒤에 닿았다. 뛰어오는 동안 다리만 먼저 서 있지 않는다.</param>
        public void Draw(MatchPlay play, float power, bool isPulling, bool isCatThere)
        {
            DrawLine(play);
            bool isRival = play.Stage == PlayStage.RivalAim;
            bool isShown = isCatThere && (isRival || (play.Stage == PlayStage.Aim && isPulling));
            SpritePen.Show(_leg, isShown);
            SpritePen.Show(_cuff, isShown);
            if (!isShown) return;

            const float RivalPull = 0.5f;
            BallSet balls = play.Match.Balls;
            var cue = new Vector2((float)balls.X(BallSet.Cue), (float)balls.Y(BallSet.Cue));
            var toward = new Vector2((float)play.AimX, (float)play.AimY);
            Vector2 tip = TipAt(_setup.Table, cue, toward, isRival ? RivalPull : power, out float length);
            SpritePen.PutLeg(_leg, tip, toward, length, LegUnit * length / LegLength);
            CatLooksAsset.Look look = isRival ? _rival : _mine;
            if (_leg.sprite != look.Leg) _leg.sprite = look.Leg;
            _leg.color = look.Tint;

            // 다리 끝의 띠가 누구의 앞발인지 말한다
            SpritePen.Resize(_cuff, tip - toward * (length - CuffWidth * 0.5f), new Vector2(CuffWidth, CuffLength * length / LegLength), CuffWidth);
            SpritePen.Turn(_cuff, toward);
            _cuff.color = PoolPalette.Of(isRival ? MatchPlay.Rival : MatchPlay.Me);
        }

        // 흰 공이 난간에 붙어 뒤가 좁으면 덜 물러나고 앞다리를 통째로 작게 그린다: 화면 밖으로 잘리지 않는다
        private static Vector2 TipAt(PoolTable table, Vector2 cue, Vector2 toward, float power, out float length)
        {
            const float Outside = 0.105f;
            const float LeastShare = 0.55f;
            float room = Mathf.Min(
                RoomBehind(cue.x, toward.x, (float)table.Width, Outside),
                RoomBehind(cue.y, toward.y, (float)table.Length, Outside)) - CuePawGap;
            float pull = Mathf.Clamp(room - LegLength * LeastShare, 0f, CuePawPull * power);
            length = Mathf.Clamp(room - pull, LegLength * LeastShare * 0.5f, LegLength);
            return cue - toward * (CuePawGap + pull);
        }

        private static float RoomBehind(float at, float toward, float size, float outside)
        {
            const float Still = 1e-3f;
            if (Mathf.Abs(toward) < Still) return float.PositiveInfinity;
            return toward > 0f ? (at + outside) / toward : (at - size - outside) / toward;
        }

        private void DrawLine(MatchPlay play)
        {
            ShotPreview preview = play.Preview;
            bool isShown = play.HasLine;
            bool isBall = isShown && preview.Hit == ShotEventKind.Ball;
            SpritePen.Show(_cueLine, isShown);
            SpritePen.Show(_cueAfter, isShown && preview.Hit != ShotEventKind.Pocketed);
            SpritePen.Show(_ghost, isShown);
            SpritePen.Show(_objectLine, isBall);
            bool isBarred = isShown && TryBar(play, preview);
            SpritePen.Show(_bar, isBarred);
            SpritePen.Show(_objectArrow, isBall && !isBarred);
            if (!isShown) return;

            Color color = play.Stage == PlayStage.Aim ? PoolPalette.Line : PoolPalette.Of(MatchPlay.Rival);
            BallSet balls = play.Match.Balls;
            var cue = new Vector2((float)balls.X(BallSet.Cue), (float)balls.Y(BallSet.Cue));
            var ghost = new Vector2((float)preview.GhostX, (float)preview.GhostY);
            const float AfterAlpha = 0.6f;
            SpritePen.Stretch(_cueLine, cue, ghost, CueWidth);
            SpritePen.Stretch(_cueAfter, ghost, new Vector2((float)preview.CueEndX, (float)preview.CueEndY), CueWidth);
            SpritePen.Put(_ghost, ghost, (float)_setup.Tuning.BallRadius * 2f);
            SpritePen.Tint(_cueLine, color, 1f);
            SpritePen.Tint(_cueAfter, color, AfterAlpha);
            SpritePen.Tint(_ghost, color, 1f);
            if (!isBall) return;
            var from = new Vector2((float)balls.X(preview.HitIndex), (float)balls.Y(preview.HitIndex));
            var to = new Vector2((float)preview.ObjectEndX, (float)preview.ObjectEndY);
            Vector2 way = to - from;

            // 공의 앞머리가 가는 길을 그린다. 한가운데에서 그리면 얇게 맞을 때의 짧은 선이 공에 가려 안 보인다.
            Vector2 front = way.normalized * (float)_setup.Tuning.BallRadius;
            SpritePen.Stretch(_objectLine, from + front, to + front, ObjectWidth);
            SpritePen.Tint(_objectLine, color, 1f);
            SpritePen.Put(_objectArrow, to + front, ArrowSize);
            SpritePen.Turn(_objectArrow, way);
            SpritePen.Tint(_objectArrow, color, 1f);
        }

        // 흰 공이, 또는 맞은 공의 짧은 선이 앉은 고양이의 배에 닿으면 닿은 데에 빗장을 놓는다
        private bool TryBar(MatchPlay play, ShotPreview preview)
        {
            const float Touching = 1e-3f;
            if (preview.Hit != ShotEventKind.Cat && preview.Hit != ShotEventKind.Ball) return false;
            Vector2 ball = preview.Hit == ShotEventKind.Cat
                ? new Vector2((float)preview.GhostX, (float)preview.GhostY)
                : new Vector2((float)preview.ObjectEndX, (float)preview.ObjectEndY);
            var belly = (float)_setup.Tuning.CatRadius;
            for (int side = 0; side < PoolMatch.Sides; side++)
            {
                ref readonly Pocket hole = ref _setup.Table.PocketAt(play.Match.SeatOf(side));
                var middle = new Vector2((float)hole.X, (float)hole.Y);
                Vector2 away = ball - middle;
                if (away.magnitude > belly + (float)_setup.Tuning.BallRadius + Touching) continue;
                SpritePen.Resize(_bar, middle + away.normalized * (belly + BarWidth * 0.5f), new Vector2(BarWidth, BarLength), BarWidth);
                SpritePen.Turn(_bar, away);
                _bar.color = PoolPalette.Of(side);
                return true;
            }

            return false;
        }
    }
}
