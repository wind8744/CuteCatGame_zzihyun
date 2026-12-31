using CatGames.CatPool.Core;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 판에서 일어난 일을 세었다가, 끝나면 칠판에 적을 한 줄을 고른다 (허브 §11). 정말 일어난 일만 적는다. 진 까닭을 가르치는 글은 여기뿐이라, 졌을 때는 그것부터 본다.
    /// 껐다가 이어 한 판은 앞을 모르므로 고양이의 이야기만 한다.
    /// </summary>
    public sealed class MatchTale
    {
        private const int Many = 3;
        private const int FewShots = 7;
        private const int ManyShots = 17;
        private const int Behind = 2;
        private const int Twice = 2;

        private int _seats;
        private int _moves;
        private int _cueByCats;
        private int _straight;
        private int _eaten;
        private int _gifts;
        private int _mostBehind;

        // 눈길이 가리킨 구멍을 두고 다른 데 앉았다가, 저쪽의 바로 다음 샷에 거기로 먹힌 수
        private int _leftOpen;
        private int _warned = PoolMatch.NoSeat;
        private bool _isWarnedShot;

        // 지금 차례가 시작될 때 내가 앞선 점수. 판이 끝나면 마지막 차례의 것이다.
        private int _aheadAtTurn;
        private int _shooter;
        private bool _hasMouseHole;
        private bool _isWhole;

        /// <summary>새 판이다. isWhole 이 아니면 앞을 못 본 판이다.</summary>
        public void Begin(bool isWhole)
        {
            _seats = 0;
            _moves = 0;
            _cueByCats = 0;
            _straight = 0;
            _eaten = 0;
            _gifts = 0;
            _mostBehind = 0;
            _leftOpen = 0;
            _warned = PoolMatch.NoSeat;
            _isWarnedShot = false;
            _aheadAtTurn = 0;
            _shooter = PoolMatch.NoSide;
            _hasMouseHole = false;
            _isWhole = isWhole;
        }

        /// <summary>일어난 일 하나를 센다. 할당하지 않는다.</summary>
        public void Note(MatchPlay play, in PlayMoment moment)
        {
            bool isMine = moment.Side == MatchPlay.Me;
            int ahead = play.ScoreOf(MatchPlay.Me) - play.ScoreOf(MatchPlay.Rival);
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                    if (_isWarnedShot) _warned = PoolMatch.NoSeat;
                    _isWarnedShot = !isMine && _warned != PoolMatch.NoSeat;
                    if (moment.Side == _shooter) break;
                    _shooter = moment.Side;
                    _aheadAtTurn = ahead;
                    break;
                case PlayMomentKind.Seated:
                    if (!isMine) break;
                    _seats++;
                    if (moment.HasMoved) _moves++;
                    _warned = play.WarnedPocket != play.Match.SeatOf(MatchPlay.Me) ? play.WarnedPocket : PoolMatch.NoSeat;
                    _isWarnedShot = false;
                    break;
                case PlayMomentKind.Pocketed:
                    if (moment.Ball == BallSet.Cue) break;
                    if (isMine) _straight++;
                    if (_isWarnedShot && moment.Other == _warned)
                    {
                        _leftOpen++;
                        _isWarnedShot = false;
                        _warned = PoolMatch.NoSeat;
                    }

                    if (play.Setup.Table.PocketAt(moment.Other).FacesY) _hasMouseHole = true;
                    break;
                case PlayMomentKind.Tapped:
                    if (moment.Ball == BallSet.Cue)
                    {
                        if (play.Match.LastShot.Shooter == MatchPlay.Me) _cueByCats++;
                    }
                    else if (isMine)
                    {
                        _eaten++;
                    }
                    else if (play.Match.LastShot.Shooter == MatchPlay.Me)
                    {
                        _gifts++;
                    }

                    break;
            }

            if (-ahead > _mostBehind) _mostBehind = -ahead;
        }

        /// <summary>끝난 판의 한 줄 (GameText 의 키).</summary>
        /// <param name="cat">상대의 이름 (Rival.Cat).</param>
        public string Choose(MatchPlay play, string cat, bool isHard)
        {
            bool isWon = play.Match.Winner == MatchPlay.Me;
            return (_isWhole ? isWon ? OfWin(play, isHard) : OfLoss(play) : null) ?? OfCat(cat, isWon, play.Match.ShotCount % 2 == 0);
        }

        private string OfLoss(MatchPlay play)
        {
            int mine = play.Match.ScoreOf(MatchPlay.Me);
            if (_leftOpen >= Twice) return GameText.TaleLeftOpen;
            if (_moves == 0 && _seats > 1) return GameText.TaleStayed;
            if (_cueByCats >= Many) return GameText.TaleCueFell;
            if (_gifts >= Many) return GameText.TaleGifts;
            if (mine == 0) return GameText.TaleNothing;
            if (_aheadAtTurn > 0) return GameText.TaleWasAhead;
            return mine == play.Setup.Rack.Target - 1 ? GameText.TaleOneShort : null;
        }

        private string OfWin(MatchPlay play, bool isHard)
        {
            int target = play.Setup.Rack.Target;
            int theirs = play.Match.ScoreOf(MatchPlay.Rival);
            if (isHard) return GameText.TaleHardWon;
            if (_mostBehind >= Behind) return GameText.TaleTurned;
            if (theirs == 0) return GameText.TaleShutOut;
            if (_straight == 0) return GameText.TaleAllPaw;
            if (_eaten == 0) return GameText.TaleNoPaw;
            if (_hasMouseHole) return GameText.TaleMouseHole;
            if (theirs == target - 1) return GameText.TaleByOne;
            if (play.Match.ShotCount <= FewShots) return GameText.TaleShort;
            return play.Match.ShotCount >= ManyShots ? GameText.TaleLong : null;
        }

        private static string OfCat(string cat, bool isWon, bool isFirst)
        {
            return GameText.TaleOf(cat, isWon, isFirst ? 1 : 2);
        }
    }
}
