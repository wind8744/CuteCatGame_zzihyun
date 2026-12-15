using System;

namespace CatGames.CatMakja.Sim.Stickers
{
    /// <summary>
    /// 경기를 지켜보며 솜씨와 사고 스티커를 가린다. 시뮬레이션의 사건과 몸 상태만 보고, 세계를 바꾸지 않는다.
    /// 진행 스티커(Champion 부터)는 저장된 것으로 정해지므로 여기서 보지 않는다.
    /// 매 틱 Observe 를 부른다. 할당이 없다.
    /// </summary>
    public sealed class StickerWatch
    {
        /// <summary>0.1초: 이 안쪽으로 이기면 사진 판독이다 (틱).</summary>
        public const int PhotoTicks = 6;

        /// <summary>결승선까지 이만큼 남기고 세웠으면 코앞이다 (m).</summary>
        public const float LastInchMeters = 3f;

        /// <summary>내가 날린 뒤 이 안에 지나가던 것에 또 밀려야 손을 빌린 것이다 (초).</summary>
        public const float HelpSeconds = 2f;

        /// <summary>날아가는 몸과 이보다 가까우면 머리 위다 (m).</summary>
        public const float OverheadRange = 0.9f;

        /// <summary>무너뜨린 상자의 가운데에서 이 안쪽으로 지나야 그 자리로 지난 것이다 (상자 너비의 몫).</summary>
        public const float NewGapHalf = 0.5f;

        private const int PartnerCat = 2;
        private const int NoTick = int.MinValue / 2;
        private const int BlocksForWall = 2;
        private const int FallsToLaugh = 2;
        private const int StrikesInARow = 3;

        // 우리가 달릴 때 막는 상대는 이 둘이다
        private const int BothEnemies = (1 << 1) | (1 << PartnerCat);

        // 상대마다: 내가 날린 때와 내 오이에 놀란 때
        private readonly int[] _shovedAt = new int[World.MaxCats];
        private readonly int[] _scaredAt = new int[World.MaxCats];

        // 길목마다: 내가 무너뜨린 상자의 자리. 너비가 0 이면 없다.
        private GapData[] _opened = Array.Empty<GapData>();

        private StickerSet _earned;
        private bool _playerRuns;
        private int _me;
        private bool _wasKnocked;
        private int _falls;
        private int _strikes;

        // 내가 날려서 아직 구르고 있는 상대들과, 그 가운데 앞으로 날려 준 깃발 고양이 (고양이 번호가 비트 자리)
        private int _sentByMe;
        private bool _isSentAhead;

        // 이번에 나는 동안 머리 위를 지난 상대들
        private int _flownOver;
        private int _boxBlocks;
        private int _swept;

        /// <summary>이 경기에서 지금까지 얻은 것.</summary>
        public StickerSet Earned => _earned;

        public void BeginMatch()
        {
            _earned = default;
        }

        /// <summary>턴이 차려졌다. 우리가 달리면 나는 깃발 고양이이고, 막으면 첫 번째 막는 고양이다.</summary>
        public void BeginTurn(World world, bool playerRuns)
        {
            if (_opened.Length < world.ChokeCount) _opened = new GapData[world.ChokeCount];
            Array.Clear(_opened, 0, _opened.Length);
            for (int i = 0; i < World.MaxCats; i++)
            {
                _shovedAt[i] = NoTick;
                _scaredAt[i] = NoTick;
            }

            _playerRuns = playerRuns;
            _me = playerRuns ? World.RunnerIndex : 1;
            _wasKnocked = false;
            _falls = 0;
            _strikes = 0;
            _sentByMe = 0;
            _isSentAhead = false;
            _flownOver = 0;
            _boxBlocks = 0;
            _swept = 0;
        }

        /// <summary>틱 하나가 끝났다.</summary>
        public void Observe(World world)
        {
            CatBody me = world.GetCat(_me);
            _wasKnocked |= me.State == CatState.Air || me.State == CatState.Fall || me.State == CatState.Startle;
            if (me.State == CatState.Fly) _flownOver |= EnemiesBelow(world, me);

            SimEventBuffer events = world.Events;
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                Read(world, e);
            }

            // 내가 날린 상대가 멈추면 그 뒤의 일은 내가 한 것이 아니다
            for (int i = 0; i < world.CatCount; i++)
            {
                CatState state = world.GetCat(i).State;
                if (state != CatState.Air && state != CatState.Roll) _sentByMe &= ~(1 << i);
            }

            if ((_sentByMe & (1 << World.RunnerIndex)) == 0) _isSentAhead = false;
        }

        /// <summary>경기가 끝났다: 두 기록으로 정해지는 것을 가린다. ours 는 우리가 달린 기록이다.</summary>
        public void EndMatch(TurnRecord ours, TurnRecord theirs, bool playerRanFirst, bool playerWon, float courseLength)
        {
            if (!playerWon) return;
            bool isBothHome = ours.Finished && theirs.Finished;
            int lead = theirs.Ticks - ours.Ticks;
            if (!playerRanFirst && isBothHome && lead > 0 && lead <= PhotoTicks) Earn(StickerId.PhotoFinish);
            if (!theirs.Finished && (1f - theirs.Progress) * courseLength <= LastInchMeters) Earn(StickerId.LastInch);
        }

        private void Read(World world, in SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Hit:
                    if (e.Actor == _me) ReadMyHit(world, e);
                    break;
                case SimEventType.Bowl:
                    if ((_sentByMe & (1 << e.Actor)) == 0) break;
                    if (_playerRuns && IsEnemy(e.Target) && ++_strikes == StrikesInARow) Earn(StickerId.TripleStrike);
                    else if (!_playerRuns && e.Target == PartnerCat) Earn(StickerId.BowledPartner);
                    break;
                case SimEventType.YarnHit:
                    if (e.Actor == _me && IsEnemy(e.Target) && (e.Flags & SimEvent.FlagReturned) != 0) Earn(StickerId.YarnReturn);
                    break;
                case SimEventType.ItemUsed:
                    if (e.Actor != _me) break;
                    _boxBlocks = 0;
                    _swept = 0;
                    break;
                case SimEventType.ItemBlocked:
                    if (e.Target == _me && (ItemKind)(int)e.Value == ItemKind.Box && ++_boxBlocks == BlocksForWall) Earn(StickerId.BoxWall);
                    break;
                case SimEventType.SpringLaunch:
                    if (e.Actor == _me && IsEnemy(e.Target)) Earn(StickerId.LentSpring);

                    // 상대의 발판에 실려 간 것도 건드려진 것이다
                    if (e.Target == _me && e.Actor != _me) _wasKnocked = true;
                    if (e.Target == _me) _flownOver = 0;
                    break;
                case SimEventType.SpringLand:
                    if (e.Actor == _me && _flownOver == BothEnemies) Earn(StickerId.SpringOver);
                    break;
                case SimEventType.CucumberScare:
                    if (e.Actor != _me) break;
                    if (e.Target == _me) Earn(StickerId.OwnCucumber);
                    else if (IsEnemy(e.Target)) _scaredAt[e.Target] = world.Tick;
                    break;
                case SimEventType.VacuumBump:
                    if (e.Actor != _me || !IsEnemy(e.Target)) break;
                    _swept |= 1 << e.Target;
                    if (_swept == BothEnemies) Earn(StickerId.VacuumSweep);
                    break;
                case SimEventType.VacuumCrash:
                    if (e.Actor == _me) Earn(StickerId.VacuumCrash);
                    break;
                case SimEventType.BoxCollapse:
                    if (e.Actor == _me) _opened[e.Target] = SpanOf(world, e);
                    break;
                case SimEventType.ChokePassed:
                    ReadChokePassed(world, e);
                    break;
                case SimEventType.HazardBump:
                    if (IsEnemy(e.Target) && world.Tick - _shovedAt[e.Target] <= SimTuning.Ticks(HelpSeconds)) Earn(StickerId.PassingHelp);
                    break;
                case SimEventType.Fall:
                    if (e.Actor == _me) _falls++;
                    break;
                case SimEventType.Finish:
                    if (!_playerRuns) break;
                    if (!_wasKnocked) Earn(StickerId.Untouched);
                    if (_falls >= FallsToLaugh) Earn(StickerId.FellAndFinished);
                    break;
            }
        }

        private void ReadMyHit(World world, in SimEvent e)
        {
            _sentByMe |= 1 << e.Target;
            _isSentAhead = (e.Flags & SimEvent.FlagOwnGoal) != 0;
            if (world.Tick - _scaredAt[e.Target] < SimTuning.Ticks(world.Items.CucumberStunSeconds)) Earn(StickerId.CucumberCombo);
            _shovedAt[e.Target] = world.Tick;
            const int Both = SimEvent.FlagCharged | SimEvent.FlagCounter;
            if ((e.Flags & Both) == Both) Earn(StickerId.HeavyCounter);
        }

        private void ReadChokePassed(World world, in SimEvent e)
        {
            if (!_playerRuns)
            {
                if (_isSentAhead) Earn(StickerId.OwnGoal);
                return;
            }

            GapData opened = _opened[e.Target];
            if (opened.Width > 0f && MathF.Abs(e.X - opened.Center) <= opened.Width * NewGapHalf) Earn(StickerId.NewGap);
        }

        private int EnemiesBelow(World world, CatBody me)
        {
            int below = 0;
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody other = world.GetCat(i);
                if (!IsEnemy(i) || !other.Grounded) continue;
                float dx = other.X - me.X;
                float dy = other.Y - me.Y;
                if (dx * dx + dy * dy <= OverheadRange * OverheadRange) below |= 1 << i;
            }

            return below;
        }

        private static GapData SpanOf(World world, in SimEvent e)
        {
            for (int i = 0; i < world.BoxCount; i++)
            {
                if (world.BoxChoke(i) == e.Target && world.BoxSpan(i).Center == e.X) return world.BoxSpan(i);
            }

            return default;
        }

        private bool IsEnemy(int cat)
        {
            return _playerRuns ? cat != World.RunnerIndex : cat == World.RunnerIndex;
        }

        private void Earn(StickerId id)
        {
            _earned = _earned.With(id);
        }
    }
}
