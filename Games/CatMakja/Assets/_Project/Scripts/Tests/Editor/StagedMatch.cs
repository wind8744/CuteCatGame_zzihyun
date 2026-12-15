using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>카드가 있는 경기를 화면 없이 돌린다. 내 고양이도 두뇌가 맡는다: 사람이 하는 판처럼 온갖 일이 일어난다.</summary>
    internal sealed class StagedMatch
    {
        public const float Frame = SimTuning.Dt;

        private const int MaxFrames = 60 * 200;

        private readonly RunnerBrain _runner;
        private readonly BlockerBrain _blocker;
        private readonly uint _seed;
        private readonly bool _runsFirst;
        private int _thoughtAt = -1;
        private int _half = -1;
        private SimInput _input;

        /// <summary>index 마다 코스, 난이도, 소품, 순서, 상대가 돌아간다.</summary>
        public StagedMatch(SimConfig config, FeelSettingsAsset feel, int index, bool isStaged = true)
        {
            string[] levels = { BalanceReport.Easy, BalanceReport.Normal, BalanceReport.Hard };
            string[] rivals = { BalanceReport.Nabi, BalanceReport.Mochi, BalanceReport.Kkami };
            SimConfig own = config.With(config.Courses[index % config.Courses.Length].Name);
            AiPersona hero = own.Persona(BalanceReport.Hero);
            AiLevel normal = own.Level(BalanceReport.Normal);
            var lineup = new MatchLineup(
                hero, own.Persona(rivals[index % 3]), own.Persona(rivals[(index + 1) % 3]), own.Persona(rivals[(index + 2) % 3]), own.Level(levels[index / 3 % 3]), true)
            {
                PlayerItem = (ItemKind)(1 + index % 5),
            };
            _seed = 100u + (uint)index * 7919u;
            _runsFirst = index % 2 == 0;
            var profile = new AiProfile(hero, normal);
            _runner = new RunnerBrain(own.Ai, profile);
            _blocker = new BlockerBrain(own.Ai, profile, new TeamBoard(own.Ai));
            Director = new MatchDirector(own, lineup, feel, isStaged);
        }

        public MatchDirector Director { get; }

        public void Begin()
        {
            Director.Begin(_seed, _runsFirst);
        }

        /// <summary>결과까지 돌린다. 카드와 훑기는 바로 넘기고, 다시 보기는 끝까지 본다.</summary>
        public void Play(Action eachFrame = null)
        {
            for (int i = 0; Director.Stage != MatchStage.Result; i++)
            {
                if (i >= MaxFrames) throw new InvalidOperationException("경기가 끝나지 않는다");
                if (Director.Stage != MatchStage.Replay) Director.Skip();
                Step(Frame);
                eachFrame?.Invoke();
            }
        }

        /// <summary>한 프레임. 생각은 틱마다 한 번만 한다 (히트스톱과 느린 순간에는 앞의 입력을 쥐고 있는다).</summary>
        public void Step(float deltaTime)
        {
            World world = Director.World;
            IBrain brain = Director.PlayerRuns ? _runner : _blocker;
            if (_half != Director.Half)
            {
                _half = Director.Half;
                brain.Reset(world, Director.PlayerCat, _seed + (uint)_half);
                _thoughtAt = -1;
            }

            if (Director.Stage == MatchStage.Run && world.ClockTicks != _thoughtAt)
            {
                _thoughtAt = world.ClockTicks;
                _input = brain.Think(world);
                if (_input.Item) Director.QueueItem();
            }

            Director.Tick(deltaTime, Director.Stage == MatchStage.Run ? _input : default);
        }
    }
}
