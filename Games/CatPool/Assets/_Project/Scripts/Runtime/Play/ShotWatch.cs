using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>한 판을 지켜보며 내 샷마다 기록 하나를 남긴다. 맞은 공이 간 쪽은 치기 직전의 겨눔선(본게임과 같은 계산)에서 읽는다.</summary>
    public sealed class ShotWatch
    {
        private const double ToDegrees = 180.0 / Math.PI;

        private readonly MatchPlay _play;
        private readonly ShotLog _log;
        private readonly string _rival;
        private bool _hasShot;

        public ShotWatch(MatchPlay play, ShotLog log, string rival)
        {
            _play = play;
            _log = log;
            _rival = rival;
            play.Happened += OnHappened;
        }

        /// <summary>그만 지켜본다. 판을 치울 때 부른다.</summary>
        public void Stop()
        {
            _play.Happened -= OnHappened;
        }

        /// <summary>치기 직전에 부른다.</summary>
        public void Note(double power)
        {
            PoolMatch match = _play.Match;
            ShotPreview preview = _play.Preview;
            double cueX = match.Balls.X(BallSet.Cue);
            double cueY = match.Balls.Y(BallSet.Cue);
            double distance = Length(preview.GhostX - cueX, preview.GhostY - cueY);
            int ball = preview.Hit == ShotEventKind.Ball ? preview.HitIndex : BallSet.None;
            int pocket = BallSet.None;
            double went = 0.0;
            double off = 0.0;
            if (ball != BallSet.None)
            {
                double x = match.Balls.X(ball);
                double y = match.Balls.Y(ball);
                went = Heading(preview.ObjectEndX - x, preview.ObjectEndY - y);
                pocket = FindAimed(x, y, went, out off);
            }

            _hasShot = true;
            _log.Add(new ShotNote(
                _rival, match.ShotCount, (float)Heading(_play.AimX, _play.AimY), (float)power, (float)distance, ball, (float)went, pocket, (float)off, (float)_play.StageTime));
        }

        // 상대가 막은 구멍은 노리지 않는다. 내 고양이의 구멍은 받기로 노린다.
        private int FindAimed(double x, double y, double went, out double off)
        {
            PoolTable table = _play.Setup.Table;
            int aimed = BallSet.None;
            off = double.PositiveInfinity;
            for (int i = 0; i < table.PocketCount; i++)
            {
                if (i == _play.Match.SeatOf(MatchPlay.Rival)) continue;
                double turn = went - Heading(table.PocketAt(i).X - x, table.PocketAt(i).Y - y);
                if (turn > 180.0) turn -= 360.0;
                if (turn < -180.0) turn += 360.0;
                if (Math.Abs(turn) >= Math.Abs(off)) continue;
                off = turn;
                aimed = i;
            }

            return aimed;
        }

        private void OnHappened(PlayMoment moment)
        {
            if (moment.Kind == PlayMomentKind.Seated && moment.Side == MatchPlay.Me && _hasShot) _log.AddSeat(_play.Match.SeatOf(MatchPlay.Me));
            if (moment.Kind == PlayMomentKind.Won) _log.Save();
        }

        private static double Heading(double x, double y) => Math.Atan2(x, y) * ToDegrees;

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
    }
}
