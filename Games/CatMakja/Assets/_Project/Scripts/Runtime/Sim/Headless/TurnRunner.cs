using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>두뇌만으로 턴 하나를 끝까지 돌린다. 게임과 같은 세계, 같은 두뇌다 (허브 §14.1).</summary>
    public sealed class TurnRunner : ISimState
    {
        private readonly SimConfig _config;
        private readonly World _world;
        private readonly TeamBoard _board;
        private readonly IBrain[] _brains = new IBrain[World.MaxCats];
        private readonly CatSpec[] _blockerSpecs = new CatSpec[World.MaxBlockers];
        private readonly SimInput[] _inputs = new SimInput[World.MaxCats];
        private readonly bool[] _human = new bool[World.MaxCats];
        private readonly ItemKind[] _kinds = new ItemKind[World.MaxCats];
        private readonly int[] _uses = new int[World.MaxCats];
        private CatSpec _runnerSpec;
        private int _blockerCount;

        public TurnRunner(SimConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _world = new World(config.Tuning, config.Course, config.Items, config.Hazards);
            _board = new TeamBoard(config.Ai);
        }

        public World World => _world;
        public TeamBoard Board => _board;

        /// <summary>그 자리의 두뇌 (사람 자리면 대기 중인 두뇌). 온라인의 그림이 졸음, 한눈팔기, 지키러 가는 자리를 읽는다.</summary>
        public IBrain BrainOf(int cat)
        {
            return _brains[cat];
        }

        /// <summary>자리를 정한다. blockers 의 앞에서 blockerCount 개를 쓴다.</summary>
        public void Setup(Seat runner, Seat[] blockers, int blockerCount)
        {
            _runnerSpec = runner.Persona.Spec;
            _brains[World.RunnerIndex] = runner.MakeBrain(_config.Ai, _board, true);
            _kinds[World.RunnerIndex] = runner.Item;
            _uses[World.RunnerIndex] = runner.ItemUses;
            _blockerCount = blockerCount;
            for (int i = 0; i < blockerCount; i++)
            {
                Seat seat = blockers[i];
                _blockerSpecs[i] = seat.Persona.Spec;
                _kinds[1 + i] = seat.Item;
                _uses[1 + i] = seat.ItemUses;
                _human[1 + i] = seat.Persona.IsHuman;
                _brains[1 + i] = seat.MakeBrain(_config.Ai, _board, false);
            }
        }

        /// <summary>Setup 뒤에 cat 자리를 사람 자리로 바꾸고 정해진 손을 앉힌다 (골든 트레이스의 대본 입력). 짝꿍 AI 가 양보한다.</summary>
        public void SetHuman(int cat, IBrain hand)
        {
            _brains[cat] = hand ?? throw new ArgumentNullException(nameof(hand));
            _human[cat] = true;
        }

        /// <summary>
        /// Setup 뒤에 cat 자리를 턴 시작에 사람이 앉는 자리로 표시한다 (온라인, M2 §3.1). Setup 이 앉힌 두뇌는 그대로 남아 대기한다:
        /// 상태 한 벌의 배치가 턴 내내 같아, 사람이 나간 프레임에 TakeOver 로 그 두뇌가 이어받아도 복사가 그 프레임을 가로지른다.
        /// 그 자리의 입력은 Step(hands, handMask) 가 밖에서 받는다. 짝꿍 AI 가 양보한다.
        /// </summary>
        public void SeatHuman(int cat)
        {
            if (_brains[cat] == null) throw new InvalidOperationException("Setup 이 두뇌를 앉힌 자리만 사람 자리로 표시한다: " + cat);
            _human[cat] = true;
        }

        /// <summary>
        /// 사람이 앉아 있던 cat 자리를 이 틱부터 대기 두뇌가 맡는다. 걷기 직전에 부른다: 두뇌는 지금의 세계를 보고 새로 준비하고, 칠판의 사람 표시가 내려간다.
        /// 같은 (씨앗, 틱의 세계) 면 어느 기기에서나, 되감아 다시 돌 때도 같은 준비다.
        /// </summary>
        public void TakeOver(int cat, uint seed)
        {
            _board.SetHuman(cat, false);
            _brains[cat].Reset(_world, cat, seed);
        }

        /// <summary>턴 하나. challenge 가 있으면 후반이다 (결과가 정해지는 순간 끝난다).</summary>
        public TurnRecord Run(uint seed, TurnRecord? challenge, TurnStats stats)
        {
            Begin(seed, challenge);
            stats?.Clear();
            while (Step())
            {
                stats?.Observe(_world);
            }

            stats?.Observe(_world);
            stats?.Finish(_world);
            return _world.Record;
        }

        /// <summary>
        /// 상태 한 벌 (M2 §3.1): 세계, 막는 편 칠판, 자리마다의 두뇌 (사람 자리의 손 포함). 자리와 소품은 Setup 이 정하는 설정이다.
        /// 같은 Setup 으로 Begin 한 다른 TurnRunner 에 SimState.Copy 로 옮기면 그 뒤의 걸음이 바이트와 사건까지 같다.
        /// </summary>
        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _world.Visit(ref v);
            _board.Visit(ref v);
            for (int i = 0; i < _world.CatCount; i++)
            {
                _brains[i].Visit(ref v);
            }
        }

        /// <summary>턴을 차린다. 그 뒤 Step 을 끝날 때까지 부른다.</summary>
        public void Begin(uint seed, TurnRecord? challenge)
        {
            _world.Begin(_runnerSpec, _blockerSpecs, _blockerCount, 0);
            _world.SetMutator(_config.Mutator);
            if (challenge.HasValue) _world.SetChallenge(challenge.Value);
            _board.Reset();
            int cats = _world.CatCount;
            for (int i = 0; i < cats; i++)
            {
                _board.SetHuman(i, _human[i]);
                _world.GiveItem(i, _kinds[i], _uses[i] > 0 ? _uses[i] : _config.Items.UsesOf(_kinds[i]));
                _brains[i].Reset(_world, i, seed);
            }
        }

        /// <summary>한 틱. 턴이 아직 안 끝났으면 참.</summary>
        public bool Step()
        {
            return Step(null, 0);
        }

        /// <summary>
        /// 한 틱. handMask 의 비트가 선 자리는 hands 의 입력을 쓰고 그 자리의 두뇌는 생각하지 않는다 (온라인의 사람 자리). 나머지는 두뇌가 낸다.
        /// </summary>
        public bool Step(SimInput[] hands, int handMask)
        {
            int cats = _world.CatCount;
            for (int i = 0; i < cats; i++)
            {
                _inputs[i] = (handMask & (1 << i)) != 0 ? hands[i] : _brains[i].Think(_world);
            }

            _world.Step(_inputs);
            return _world.Phase != TurnPhase.Done;
        }
    }
}
