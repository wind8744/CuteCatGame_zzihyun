using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기를 보고 무엇을 말할지 고른다 (허브 §12.1). 경기를 읽기만 하고 바꾸지 않는다. 언제 말할지는 CommentaryDesk 가 정한다.
    /// 중계는 기록이다: 확정된 사건과 확정된 세계 (IMatchState.Confirmed) 를 본다. 되돌아갈 수 있는 것을 말하지 않는다.
    /// 카드와 가운데의 알림이 글을 보이는 동안에는 말하지 않는다: 글 둘이 다투면 둘 다 못 읽는다.
    /// </summary>
    public sealed class Commentator
    {
        private readonly IMatchState _match;
        private readonly CommentarySetAsset _set;
        private readonly CommentaryDesk _desk;
        private readonly float _rushSeconds;
        private bool _isRushTold;
        private int _dozing;

        public Commentator(IMatchState match, CommentarySetAsset set, CommentaryDesk desk, float rushSeconds)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _set = set != null ? set : throw new ArgumentNullException(nameof(set));
            _desk = desk ?? throw new ArgumentNullException(nameof(desk));
            _rushSeconds = rushSeconds;
        }

        /// <summary>구간이 바뀌었다.</summary>
        public void OnStageChanged()
        {
            switch (_match.Stage)
            {
                case MatchStage.Prep:
                    _isRushTold = false;
                    _dozing = 0;
                    if (!_match.PlayerRuns) TellStart();
                    break;
                case MatchStage.HalfEnd:
                    TurnRecord first = _match.FirstRecord;
                    _desk.Offer(first.Finished ? CommentaryKind.Finish : CommentaryKind.Held, World.RunnerIndex, NumberText.ToHundredths(first.Seconds));
                    break;
                case MatchStage.MatchEnd:
                    TellResult();
                    break;

                // 내가 달리는 턴의 준비에는 물러선 상대 둘이 자막의 자리에 선다. 카메라가 제자리로 돌아오는 달리기의 시작에 말한다.
                case MatchStage.Run:
                    if (_match.PlayerRuns) TellStart();
                    break;

                // 끝난 순간의 한 줄은 다시 보기 위에서도 이어진다. 다시 보는 사건은 여기로 오지 않는다.
                case MatchStage.Replay:
                    break;
                default:
                    _desk.Clear();
                    break;
            }
        }

        private void TellStart()
        {
            _desk.Offer(_match.Half == 0 ? CommentaryKind.Opening : CommentaryKind.SecondHalf, World.RunnerIndex);
        }

        /// <summary>시뮬레이션의 사건 하나.</summary>
        public void OnSimEvent(SimEvent e)
        {
            if (_match.Stage != MatchStage.Run) return;
            if (TryDescribe(_match.Confirmed, e, out CommentaryKind kind, out int cat)) _desk.Offer(kind, cat);
        }

        /// <summary>그 사건이 어떤 말거리이고 누구의 일인가. 말할 것이 없는 사건이면 false 다. 달리는 동안의 한 줄과, 그 장면을 다시 말하는 한 줄이 같은 표를 쓴다.</summary>
        public static bool TryDescribe(World world, in SimEvent e, out CommentaryKind kind, out int cat)
        {
            kind = default;
            cat = e.Actor;
            switch (e.Type)
            {
                case SimEventType.Hit:
                    kind = KindOfHit(e);
                    return true;
                case SimEventType.Whiff:
                    kind = CommentaryKind.Whiff;
                    return true;
                case SimEventType.Clash:
                    kind = CommentaryKind.Clash;
                    return true;
                case SimEventType.Bowl when world.GetCat(e.Actor).Team == world.GetCat(e.Target).Team:
                    kind = CommentaryKind.Bowl;
                    return true;
                case SimEventType.ArmorOn:
                    kind = CommentaryKind.Grit;
                    return true;
                case SimEventType.CucumberScare:
                    kind = (e.Flags & SimEvent.FlagOwnItem) != 0 ? CommentaryKind.OwnCucumber : CommentaryKind.Cucumber;
                    cat = e.Target;
                    return true;
                case SimEventType.BoxCollapse:
                    kind = CommentaryKind.BoxCollapse;
                    return true;
                case SimEventType.Fall:
                    kind = CommentaryKind.Fall;
                    return true;
                case SimEventType.ItemUsed when (ItemKind)(int)e.Value == ItemKind.Vacuum:
                    kind = CommentaryKind.Vacuum;
                    return true;
                case SimEventType.SpringLaunch:
                    kind = CommentaryKind.Spring;
                    cat = e.Target;
                    return true;
                case SimEventType.YarnHit:
                    kind = CommentaryKind.Yarn;
                    cat = e.Target;
                    return true;
                case SimEventType.HazardBump:
                    kind = CommentaryKind.Hazard;
                    cat = e.Target;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>한 프레임. deltaTime 은 화면의 시간이다 (히트스톱과 슬로모션에도 흐른다).</summary>
        public void Tick(float deltaTime)
        {
            _desk.Tick(deltaTime);
            if (_match.Stage != MatchStage.Run) return;
            WatchNaps();
            float left = MatchClock.SecondsLeft(_match.Confirmed);
            if (!_isRushTold && left <= _rushSeconds)
            {
                _isRushTold = true;

                // 기록이 짧아 시작부터 막판이면 새 소식이 아니다
                if (_match.StageTime > _rushSeconds * 0.5f) _desk.Offer(CommentaryKind.Rush, World.RunnerIndex);
            }

            if (_desk.QuietSeconds >= _set.QuietSeconds) _desk.Offer(CommentaryKind.Quiet, World.RunnerIndex);
        }

        private void WatchNaps()
        {
            for (int i = 0; i < _match.Confirmed.CatCount; i++)
            {
                bool isDozing = _match.IsDozing(i);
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
            TurnRecord first = _match.FirstRecord;
            TurnRecord second = _match.SecondRecord;

            // 결과 카드에 적히는 차이와 같은 수를 말한다
            MatchMargin margin = MatchMargin.Between(ScoreOf(first), ScoreOf(second), MatchRules.IsTie(first, second));
            bool isPassed = margin.Kind == MarginKind.TimeLeft;
            if (margin.Kind == MarginKind.Tie) _desk.Offer(CommentaryKind.Tie, World.RunnerIndex);
            else if (margin.IsTimed && margin.Seconds <= _set.CloseSeconds) _desk.Offer(CommentaryKind.CloseCall, World.RunnerIndex, margin.Hundredths);
            else if (isPassed) _desk.Offer(_match.PlayerWon ? CommentaryKind.Overtake : CommentaryKind.Overtaken, World.RunnerIndex, margin.Hundredths);
            else if (!_match.PlayerWon) _desk.Offer(CommentaryKind.Lost, _match.FocusCat);
            else if (second.Finished) _desk.Offer(CommentaryKind.Finish, World.RunnerIndex, NumberText.ToHundredths(second.Seconds));
            else _desk.Offer(_match.PlayerRuns ? CommentaryKind.Overtake : CommentaryKind.Held, World.RunnerIndex);
        }

        private static TeamScore ScoreOf(TurnRecord record)
        {
            return new TeamScore(record.Finished, record.Seconds, record.Progress);
        }
    }
}
