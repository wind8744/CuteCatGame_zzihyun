using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기를 HUD 와 카드가 그릴 모습으로 읽는다 (MatchFrame, MatchEnded). 진행도 저장도 모르고 경기를 읽는 창만 본다:
    /// 혼자 하는 경기의 진입점 (GameSession) 과 온라인 경기의 진입점이 같은 것을 불러 EventBus 로 낸다.
    /// 자리와 게이지는 화면에 보이는 세계에서, 판정은 확정된 끝 (IsTurnOver) 에서 읽는다. 할당하지 않는다.
    /// </summary>
    public static class MatchReadout
    {
        // 장치의 가운데가 화면 밖으로 이만큼 나가기 전에는 몸과 제 느낌표가 보인다 (화면 높이에 대한 비율)
        private const float HazardSeenMargin = 0.05f;

        /// <summary>한 프레임의 경기 모습.</summary>
        public static MatchFrame Frame(MatchFeed feed)
        {
            IMatchState state = feed.State;
            World world = state.World;
            float left = MatchClock.SecondsLeft(world);

            // 내가 판에 없는 턴에는 화면이 따라가는 고양이의 자리에서 보고, 내 손의 것 (모으기, 쿨다운, 소품) 은 비운다
            bool isIn = state.PlayerCat >= 0;
            CatBody me = world.GetCat(state.FocusCat);
            float maxCooldown = me.LungeCharged ? world.Tuning.ChargeCooldown : world.Tuning.ShoveCooldown;
            bool countsDown = world.HasChallenge && world.Challenge.Finished;
            bool hasHazard = FindHazard(feed, world, me, out Vector2 hazardView);
            bool isHolding = isIn && (me.State == CatState.Charge || me.State == CatState.Windup);
            return new MatchFrame
            {
                Stage = state.Stage,
                IsPractice = feed.IsPractice,
                StageTime = state.StageTime,
                CanSkip = state.CanSkip,
                Half = state.Half,
                PlayerRuns = state.PlayerRuns,
                PrepSecondsLeft = world.PrepSecondsLeft,
                ClockSeconds = countsDown ? left : world.ClockSeconds,
                SecondsLeft = left,
                IsRush = state.Stage == MatchStage.Run && left <= feed.Feel.RushSeconds,
                Progress = world.Progress,
                RunnerPlace = Place(world, World.RunnerIndex),
                BlockerPlaceA = Place(world, 1),
                BlockerPlaceB = Place(world, 2),
                HasGhost = state.Half == 1,
                GhostPlace = state.GhostProgress,
                HasRecordPlace = state.Half == 1 && !state.FirstRecord.Finished,
                RecordPlace = state.FirstRecord.Progress,
                Verdict = Verdict(state),
                RunnerView = feed.ViewOf(World.RunnerIndex),
                BlockerViewA = View(feed, world, 1),
                BlockerViewB = View(feed, world, 2),
                RunnerAway = new Vector2(world.Runner.X - me.X, world.Runner.Y - me.Y),
                Ours = Score(state, state.PlayerRunsFirst),
                Theirs = Score(state, !state.PlayerRunsFirst),
                Charge = isHolding ? Mathf.Clamp01(me.HoldTime / world.Tuning.ChargeMaxHold) : 0f,
                ChargeReadyAt = world.Tuning.ChargeMinHold / world.Tuning.ChargeMaxHold,
                Cooldown = isIn && maxCooldown > 0f ? Mathf.Clamp01(me.Cooldown / maxCooldown) : 0f,
                Item = state.PlayerItem,
                ItemUses = isIn ? me.ItemUses : 0,
                ItemUsesFull = isIn ? me.ItemUsesFull : 0,
                Map = world.Course.Map,
                HasHazard = hasHazard,
                HazardView = hazardView,
                IsItemReady = isIn && state.Stage == MatchStage.Run && me.ItemReady && !me.Boxed && me.State == CatState.Free,
                CardLeft = state.CardLeft,
                CanEmote = state.CanEmote,
                IsResting = !isIn,
                IsWaiting = state.IsWaiting,
                ResumeSecondsLeft = feed.ResumeSecondsLeft,
                ResumeSeconds = feed.Feel.ResumeSeconds,
            };
        }

        /// <summary>승패가 난 경기를 결과 카드가 그릴 모습으로.</summary>
        public static MatchEnded End(IMatchState state)
        {
            return new MatchEnded(
                state.PlayerWon, MatchRules.IsTie(state.FirstRecord, state.SecondRecord),
                Score(state, state.PlayerRunsFirst), Score(state, !state.PlayerRunsFirst),
                state.PlayerTrack, state.EnemyTrack);
        }

        /// <summary>후반이 어떻게 끝났는가. 끝이 확정되기 전에는 None 이다: 예측의 세계가 먼저 끝나 있어도 판정을 보이지 않는다.</summary>
        public static RecordVerdict Verdict(IMatchState state)
        {
            if (state.Half == 0 || !state.IsTurnOver) return RecordVerdict.None;
            if (MatchRules.IsTie(state.FirstRecord, state.SecondRecord)) return RecordVerdict.Tied;
            return state.PlayerWon == state.PlayerRuns ? RecordVerdict.Broken : RecordVerdict.Held;
        }

        // 먼저 달린 팀의 기록은 전반의 것, 나중 팀은 후반의 것이다. 달리는 동안에는 지금까지 간 거리다.
        private static TeamScore Score(IMatchState state, bool ranFirst)
        {
            if (ranFirst ? state.HasFirstRecord : state.HasSecondRecord)
            {
                TurnRecord record = ranFirst ? state.FirstRecord : state.SecondRecord;
                return new TeamScore(record.Finished, record.Seconds, record.Progress);
            }

            bool isRunning = state.Half == (ranFirst ? 0 : 1);
            return isRunning ? new TeamScore(false, 0f, state.World.Progress) : default;
        }

        // 화면 밖에 있고 내 쪽으로 오며 가까운 장치. 화면 안의 것은 바닥의 길 표시가 알린다.
        private static bool FindHazard(MatchFeed feed, World world, CatBody me, out Vector2 view)
        {
            view = default;
            float nearest = feed.Feel.HazardPointerRange;
            bool isFound = false;
            for (int i = 0; i < world.MoverCount; i++)
            {
                Mover mover = world.GetMover(i);
                float away = mover.Y - me.Y;
                if (mover.Phase != HazardPhase.Active || Mathf.Abs(away) >= nearest || mover.DirY * away >= 0f) continue;
                Vector2 at = feed.ToView(new Vector2(mover.X, mover.Y));
                if (at.y > -HazardSeenMargin && at.y < 1f + HazardSeenMargin) continue;
                nearest = Mathf.Abs(away);
                view = at;
                isFound = true;
            }

            return isFound;
        }

        private static float Place(World world, int cat)
        {
            return cat < world.CatCount ? Mathf.Clamp01(world.GetCat(cat).Y / world.Course.Length) : 0f;
        }

        private static Vector2 View(MatchFeed feed, World world, int cat)
        {
            return cat < world.CatCount ? feed.ViewOf(cat) : MatchFrame.Nowhere;
        }
    }
}
