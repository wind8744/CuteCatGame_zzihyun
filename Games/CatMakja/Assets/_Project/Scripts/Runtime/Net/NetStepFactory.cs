using System;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 턴의 차림으로 넷 스텝을 만든다. 자리의 성격·수준·소품은 차림의 번호가 이 기기의 SimConfig 에서 가리키는 것이다
    /// (데이터가 다른 빌드끼리는 방에 들어올 때의 지문과 프레임 0 해시가 가른다). 온라인에는 변형 규칙이 없다 (M2 §1).
    /// </summary>
    public sealed class NetStepFactory : INetSimFactory
    {
        private readonly SimConfig _config;
        private readonly FeelTuning _feel;

        public NetStepFactory(SimConfig config, FeelTuning feel)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _feel = feel ?? throw new ArgumentNullException(nameof(feel));
        }

        public INetSim Create(TurnSetup setup)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            if (!setup.IsValid() || setup.Course >= _config.Courses.Length || setup.SeatCount < 1) return null;
            for (int i = 0; i < setup.SeatCount; i++)
            {
                if (setup.Persona(i) >= _config.Personas.Length || setup.Level(i) >= _config.Levels.Length) return null;
            }

            var runner = new TurnRunner(_config.With(_config.Courses[setup.Course].Name));
            int blockerCount = setup.SeatCount - 1;
            var blockers = new Seat[blockerCount];
            for (int i = 0; i < blockerCount; i++)
            {
                blockers[i] = SeatAt(setup, 1 + i);
            }

            runner.Setup(SeatAt(setup, World.RunnerIndex), blockers, blockerCount);
            for (int i = 0; i < setup.SeatCount; i++)
            {
                if (setup.IsInputSeat(i)) runner.SeatHuman(i);
            }

            var step = new NetStep(runner, _feel);
            step.Begin(setup.Seed, setup.HasChallenge ? setup.Challenge : (TurnRecord?)null);
            return step;
        }

        private Seat SeatAt(TurnSetup setup, int seat)
        {
            AiPersona persona = _config.Personas[setup.Persona(seat)];
            AiLevel level = _config.Levels[setup.Level(seat)];
            return new Seat(persona, level, false, setup.Item(seat));
        }
    }
}
