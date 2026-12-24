using System;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>판에 진짜 시뮬 (넷 스텝) 을 올린다: 게임의 시작값 글로 기기마다 따로 데이터를 만들고, 코스·소품·AI 자리의 성격·후반 여부를 씨앗으로 고른다.</summary>
    internal static class RealBed
    {
        public const string StartValuesPath = "Assets/_Project/Scripts/Editor/Data/MakjaStartValues.ini";

        private const string TakeOverPersona = "Hero";
        private const string TakeOverLevel = "Normal";
        private const string HumanPersona = "Human";
        private const int ItemKinds = 6;

        /// <summary>configText 는 시작값 글 (SimConfigText). timeLimit 이 양수면 턴의 제한 시간을 그만큼으로 줄인다 (빨리 도는 시험).</summary>
        public static void Apply(BedOptions o, uint seed, string configText, float timeLimit)
        {
            SimConfig probe = SimConfigText.Parse(configText);
            var r = new FakeRandom(seed ^ 0xC0FFEEu);
            int hero = IndexOf(probe, TakeOverPersona);
            int normal = Array.FindIndex(probe.Levels, l => l.Name == TakeOverLevel);
            if (hero < 0 || normal < 0) throw new BedException("시작값에 넘겨받을 성격이나 수준이 없다");
            o.Course = r.Below(probe.Courses.Length);
            for (int s = 0; s < TurnSetup.MaxSeats; s++)
            {
                bool isHand = s < o.SeatCount && o.Owners[s] >= 0 && o.Owners[s] < o.Devices;
                o.Personas[s] = hero;
                o.Levels[s] = normal;
                o.Items[s] = (ItemKind)r.Below(ItemKinds);
                if (isHand) continue;

                // AI 자리는 사람 흉내 (Human) 만 빼고 아무 성격과 수준이나
                do
                {
                    o.Personas[s] = r.Below(probe.Personas.Length);
                }
                while (probe.Personas[o.Personas[s]].Name == HumanPersona);
                o.Levels[s] = r.Below(probe.Levels.Length);
            }

            if (r.Chance(0.4)) o.Challenge = new TurnRecord(r.Chance(0.5), 500 + r.Below(1500), (float)r.Range(0.2, 1.0));
            o.Factory = _ => new NetStepFactory(Config(configText, timeLimit), Feel());
        }

        /// <summary>기기 하나의 데이터 한 벌 (기기마다 따로 읽는다).</summary>
        public static SimConfig Config(string configText, float timeLimit)
        {
            SimConfig config = SimConfigText.Parse(configText);
            if (timeLimit > 0f) config.Tuning.TimeLimit = timeLimit;
            return config;
        }

        /// <summary>SO_FeelSettings_Main 의 값 (같은지는 에디터 시험이 본다).</summary>
        public static FeelTuning Feel()
        {
            return new FeelTuning
            {
                HitStopShove = 0.05f,
                HitStopChargeMin = 0.08f,
                HitStopChargeMax = 0.12f,
                HitStopCap = 0.12f,
                HitStopRepeatWindow = 0.25f,
                HitStopRepeatScale = 0.5f,
                SlowScale = 0.35f,
                SlowSeconds = 0.6f,
                SlowPerTurn = 2,
                SlowRestSeconds = 1.5f,
                SlowFinishRange = 1.1f,
                SlowClockSeconds = 1.5f,
                SlowRivalRange = 1.6f,
                SlowBlockRange = 2f,
            };
        }

        private static int IndexOf(SimConfig config, string persona)
        {
            return Array.FindIndex(config.Personas, p => p.Name == persona);
        }
    }
}
