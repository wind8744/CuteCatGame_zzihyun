using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기를 보고 무엇을 말할지 고른다 (허브 §12.1). 경기를 읽기만 하고 바꾸지 않는다. 언제 말할지는 CommentaryDesk 가 정한다.
    /// 카드와 가운데의 알림이 글을 보이는 동안에는 말하지 않는다: 글 둘이 다투면 둘 다 못 읽는다.
    /// </summary>
    public sealed class Commentator
    {
        private readonly MatchDirector _director;
        private readonly CommentarySetAsset _set;
        private readonly CommentaryDesk _desk;
        private readonly float _rushSeconds;
        private bool _isRushTold;
        private int _dozing;

        public Commentator(MatchDirector director, CommentarySetAsset set, CommentaryDesk desk, float rushSeconds)
        {
            _director = director ?? throw new ArgumentNullException(nameof(director));
            _set = set != null ? set : throw new ArgumentNullException(nameof(set));
            _desk = desk ?? throw new ArgumentNullException(nameof(desk));
            _rushSeconds = rushSeconds;
        }

        /// <summary>구간이 바뀌었다.</summary>
        public void OnStageChanged()
        {
            switch (_director.Stage)
            {
                case MatchStage.Prep:
                    _isRushTold = false;
                    _dozing = 0;
                    _desk.Offer(_director.Half == 0 ? CommentaryKind.Opening : CommentaryKind.SecondHalf, World.RunnerIndex);
                    break;
                case MatchStage.HalfEnd:
                    TurnRecord first = _director.FirstRecord;
                    _desk.Offer(first.Finished ? CommentaryKind.Finish : CommentaryKind.Held, World.RunnerIndex, NumberText.ToHundredths(first.Seconds));
                    break;
                case MatchStage.MatchEnd:
                    TellResult();
                    break;

                // 끝난 순간의 한 줄은 다시 보기 위에서도 이어진다. 다시 보는 사건은 여기로 오지 않는다.
                case MatchStage.Run:
                case MatchStage.Replay:
                    break;
                default:
                    _desk.Clear();
                    break;
            }
        }

        /// <summary>시뮬레이션의 사건 하나.</summary>
        public void OnSimEvent(SimEvent e)
        {
            if (_director.Stage != MatchStage.Run) return;
            bool isOwn = (e.Flags & SimEvent.FlagOwnItem) != 0;
            switch (e.Type)
            {
                case SimEventType.Hit:
                    _desk.Offer(KindOfHit(e), e.Actor);
                    break;
                case SimEventType.Whiff:
                    _desk.Offer(CommentaryKind.Whiff, e.Actor);
                    break;
                case SimEventType.Clash:
                    _desk.Offer(CommentaryKind.Clash, e.Actor);
                    break;
                case SimEventType.Bowl when _director.World.GetCat(e.Actor).Team == _director.World.GetCat(e.Target).Team:
                    _desk.Offer(CommentaryKind.Bowl, e.Actor);
                    break;
                case SimEventType.ArmorOn:
                    _desk.Offer(CommentaryKind.Grit, e.Actor);
                    break;
                case SimEventType.CucumberScare:
                    _desk.Offer(isOwn ? CommentaryKind.OwnCucumber : CommentaryKind.Cucumber, e.Target);
                    break;
                case SimEventType.BoxCollapse:
                    _desk.Offer(CommentaryKind.BoxCollapse, e.Actor);
                    break;
                case SimEventType.Fall:
                    _desk.Offer(CommentaryKind.Fall, e.Actor);
                    break;
                case SimEventType.ItemUsed when (ItemKind)(int)e.Value == ItemKind.Vacuum:
                    _desk.Offer(CommentaryKind.Vacuum, e.Actor);
                    break;
                case SimEventType.SpringLaunch:
                    _desk.Offer(CommentaryKind.Spring, e.Target);
                    break;
                case SimEventType.YarnHit:
                    _desk.Offer(CommentaryKind.Yarn, e.Target);
                    break;
                case SimEventType.HazardBump:
                    _desk.Offer(CommentaryKind.Hazard, e.Target);
                    break;
            }
        }

        /// <summary>한 프레임. deltaTime 은 화면의 시간이다 (히트스톱과 슬로모션에도 흐른다).</summary>
        public void Tick(float deltaTime)
        {
            _desk.Tick(deltaTime);
            if (_director.Stage != MatchStage.Run) return;
            WatchNaps();
            float left = MatchClock.SecondsLeft(_director.World);
            if (!_isRushTold && left <= _rushSeconds)
            {
                _isRushTold = true;

                // 기록이 짧아 시작부터 막판이면 새 소식이 아니다
                if (_director.StageTime > _rushSeconds * 0.5f) _desk.Offer(CommentaryKind.Rush, World.RunnerIndex);
            }

            if (_desk.QuietSeconds >= _set.QuietSeconds) _desk.Offer(CommentaryKind.Quiet, World.RunnerIndex);
        }

        private void WatchNaps()
        {
            for (int i = 0; i < _director.World.CatCount; i++)
            {
                bool isDozing = _director.IsDozing(i);
                if (isDozing && (_dozing & (1 << i)) == 0) _desk.Offer(CommentaryKind.Nap, i);
                _dozing = isDozing ? _dozing | (1 << i) : _dozing & ~(1 << i);
            }
        }

        private static CommentaryKind KindOfHit(in SimEvent e)
        {
            if ((e.Flags & SimEvent.FlagOwnGoal) != 0) return CommentaryKind.OwnGoal;
            if ((e.Flags & SimEvent.FlagCharged) != 0) return CommentaryKind.Charged;
            return e.Target == World.RunnerIndex ? CommentaryKind.Block : CommentaryKind.Shove;
        }

        // 하나만 고른다: 비긴 것, 간발, 기록을 넘어 끝난 것, 우리가 진 것, 그다음이 어떻게 끝났는지
        private void TellResult()
        {
            TurnRecord first = _director.FirstRecord;
            TurnRecord second = _director.SecondRecord;

            // 결과 카드에 적히는 차이와 같은 수를 말한다
            MatchMargin margin = MatchMargin.Between(ScoreOf(first), ScoreOf(second), MatchRules.IsTie(first, second));
            bool isPassed = margin.Kind == MarginKind.TimeLeft;
            if (margin.Kind == MarginKind.Tie) _desk.Offer(CommentaryKind.Tie, World.RunnerIndex);
            else if (margin.IsTimed && margin.Seconds <= _set.CloseSeconds) _desk.Offer(CommentaryKind.CloseCall, World.RunnerIndex, margin.Hundredths);
            else if (isPassed) _desk.Offer(_director.PlayerWon ? CommentaryKind.Overtake : CommentaryKind.Overtaken, World.RunnerIndex, margin.Hundredths);
            else if (!_director.PlayerWon) _desk.Offer(CommentaryKind.Lost, _director.PlayerCat);
            else if (second.Finished) _desk.Offer(CommentaryKind.Finish, World.RunnerIndex, NumberText.ToHundredths(second.Seconds));
            else _desk.Offer(_director.PlayerRuns ? CommentaryKind.Overtake : CommentaryKind.Held, World.RunnerIndex);
        }

        private static TeamScore ScoreOf(TurnRecord record)
        {
            return new TeamScore(record.Finished, record.Seconds, record.Progress);
        }
    }
}
