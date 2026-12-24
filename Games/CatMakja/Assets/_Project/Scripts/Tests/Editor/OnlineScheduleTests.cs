using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>
    /// 일정의 같음 (M2 검토 2.2): 오프라인의 감독 (초의 시계) 을 60 프레임으로 돌린 것과 온라인의 넷 스텝 (프레임 일정) 이 같은 규칙으로
    /// 판을 멈추고 늦추는지 본다. 두 판의 세계는 다르다 (감독과 넷 스텝은 두뇌를 따로 앉힌다). 그래서 멈춤마다 "그 틱의 사건이 정한 길이" 를
    /// 한 가지 잣대 (FeelRules 를 프레임으로 센 것) 로 재고, 넷 스텝은 잣대와 꼭 같고 감독은 한 프레임 안인지 본다
    /// (감독은 실시간 뺄셈이라 0.05 초가 3 이나 4 프레임이 된다).
    /// </summary>
    public sealed class OnlineScheduleTests
    {
        private const float Frame = 1f / 60f;
        private const int MaxFrames = 60 * 200;
        private const uint Seed = 77u;
        private const int Turns = 8;

        private FeelSettingsAsset _feel;
        private SimConfig _config;

        [SetUp]
        public void SetUp()
        {
            _feel = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<FeelSettingsAsset>(MakjaPaths.FeelSettings));
            _config = MakjaDataBuilder.ReadStartValues();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_feel);
        }

        // 멈춤 하나: 잣대가 말한 프레임 수와 실제로 멈춘 프레임 수
        private readonly struct Stop
        {
            public Stop(int expected, int actual, bool isNearWindowEdge)
            {
                Expected = expected;
                Actual = actual;
                IsNearWindowEdge = isNearWindowEdge;
            }

            public int Expected { get; }
            public int Actual { get; }

            // 앞의 멈춤에서 꼭 0.25 초쯤 지났다: "되풀이인가" 가 초의 시계와 프레임의 시계에서 갈릴 수 있다
            public bool IsNearWindowEdge { get; }
        }

        // 잣대: 걸은 틱의 사건들이 정하는 멈춤의 프레임 수. 감독과 넷 스텝의 규칙을 프레임으로 옮긴 것이다.
        private sealed class Yardstick
        {
            private readonly FeelTuning _feel;
            private readonly SimTuning _tuning;
            private readonly int _window;
            private int _since;

            public Yardstick(FeelTuning feel, SimTuning tuning)
            {
                _feel = feel;
                _tuning = tuning;
                _window = SimTuning.Ticks(feel.HitStopRepeatWindow);
                _since = _window;
            }

            public bool WasNearEdge { get; private set; }

            public void PassFrame()
            {
                if (_since < _window + 2) _since++;
            }

            public int Frames(List<SimEvent> events)
            {
                int frames = 0;
                WasNearEdge = false;
                foreach (SimEvent e in events)
                {
                    if (!FeelRules.TryHitStop(e, _tuning, _feel, _since < _window, out float seconds)) continue;
                    if (Math.Abs(_since - _window) <= 1) WasNearEdge = true;
                    int n = seconds > 0f ? SimTuning.Ticks(seconds) : 0;
                    if (n > frames) frames = n;
                    _since = 0;
                }

                return frames;
            }
        }

        [Test]
        public void HitStops_OfflineAtSixtyFramesAndNetStep_FollowOneRule()
        {
            var feel = new FeelTuning();
            _feel.CopyTo(feel);
            var offline = new List<Stop>();
            var online = new List<Stop>();
            for (uint seed = Seed; seed < Seed + Turns; seed++)
            {
                OfflineStops(feel, seed, offline);
                OnlineStops(feel, seed, online);
            }

            Assert.Greater(offline.Count, 10, "전제: 오프라인 판에 멈춤이 있다");
            Assert.Greater(online.Count, 10, "전제: 온라인 판에 멈춤이 있다");
            foreach (Stop stop in online)
            {
                Assert.AreEqual(stop.Expected, stop.Actual, "넷 스텝의 멈춤이 규칙과 다르다");
            }

            int checkedStops = 0;
            foreach (Stop stop in offline)
            {
                if (stop.IsNearWindowEdge) continue;
                checkedStops++;
                Assert.That(stop.Actual, Is.InRange(stop.Expected - 1, stop.Expected + 1), "감독의 멈춤이 규칙에서 한 프레임 넘게 벗어난다");
            }

            Assert.Greater(checkedStops, 10);
            TestContext.WriteLine("멈춤: 오프라인 " + offline.Count + " (견준 것 " + checkedStops + "), 온라인 " + online.Count);
        }

        [Test]
        public void SlowMotion_OfflineAtSixtyFramesAndNetStep_LastTheSameWithinOneFrame()
        {
            // 멈춤은 끄고, 깃발 고양이가 올라가기만 하면 결정 장면이게 한다: 두 판 모두 턴 초반에 슬로모션이 걸린다
            var serialized = new SerializedObject(_feel);
            serialized.FindProperty("_hitStopShove").floatValue = 0f;
            serialized.FindProperty("_hitStopChargeMin").floatValue = 0f;
            serialized.FindProperty("_hitStopChargeMax").floatValue = 0f;
            serialized.FindProperty("_slowFinishRange").floatValue = 100000f;
            serialized.FindProperty("_slowClockSeconds").floatValue = 100000f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var feel = new FeelTuning();
            _feel.CopyTo(feel);

            // 오프라인: 슬로모션마다 (화면 프레임 수, 그동안 걸은 틱 수), 그리고 두 슬로모션 사이의 프레임 수
            MatchDirector director = NewDirector(Seed, true);
            var input = new SimInput { MoveY = 1f, AimAssist = true };
            var offFrames = new List<int>();
            var offTicks = new List<int>();
            int frames = 0;
            int ticks = 0;
            int gap = 0;
            int offGap = -1;
            for (int i = 0; i < MaxFrames && director.Half == 0 && director.Stage != MatchStage.HalfEnd; i++)
            {
                bool wasSlow = director.IsSlow;
                int tick = director.World.Tick;
                director.Tick(Frame, input);
                if (wasSlow)
                {
                    frames++;
                    ticks += director.World.Tick - tick;
                    if (director.IsSlow) continue;
                    offFrames.Add(frames);
                    offTicks.Add(ticks);
                    frames = 0;
                    ticks = 0;
                    gap = 0;
                }
                else
                {
                    gap++;
                    if (director.IsSlow && offFrames.Count == 1) offGap = gap;
                }
            }

            NetStep step = NewStep(feel, Seed);
            var inputs = new PackedInput[TurnSetup.MaxSeats];
            inputs[0] = PackedInput.Pack(input);
            var onFrames = new List<int>();
            var onTicks = new List<int>();
            frames = 0;
            ticks = 0;
            gap = 0;
            int onGap = -1;
            while (!step.IsDone && step.Frame < MaxFrames)
            {
                bool wasSlow = step.IsSlow;
                step.Advance(inputs, 1, 0);
                if (wasSlow)
                {
                    frames++;
                    if (step.Walked) ticks++;
                    if (step.IsSlow) continue;
                    onFrames.Add(frames);
                    onTicks.Add(ticks);
                    frames = 0;
                    ticks = 0;
                    gap = 0;
                }
                else
                {
                    gap++;
                    if (step.IsSlow && onFrames.Count == 1) onGap = gap;
                }
            }

            Assert.AreEqual(2, onFrames.Count, "넷 스텝: 한 턴에 두 번");
            Assert.AreEqual(onFrames.Count, offFrames.Count, "슬로모션의 횟수가 다르다");
            for (int i = 0; i < onFrames.Count; i++)
            {
                Assert.That(offFrames[i], Is.InRange(onFrames[i] - 1, onFrames[i] + 1), "슬로모션의 길이 (프레임)");
                Assert.That(offTicks[i], Is.InRange(onTicks[i] - 1, onTicks[i] + 1), "슬로모션 동안 걸은 틱");
            }


            // 쉼 1.5 초 = 90 프레임. 그 뒤 언제 다시 걸리는지는 판마다 다르다 (깃발 고양이가 올라가는 틱이어야 한다).
            Assert.GreaterOrEqual(onGap, 90, "넷 스텝의 쉼");
            Assert.GreaterOrEqual(offGap, 89, "감독의 쉼");
            TestContext.WriteLine($"슬로모션: 오프라인 {offFrames[0]} 프레임에 {offTicks[0]} 틱, 온라인 {onFrames[0]} 프레임에 {onTicks[0]} 틱, 쉼 {offGap} / {onGap} 프레임");
        }

        // 감독을 60 프레임으로 전반 끝까지 돌리며 멈춤을 모은다
        private void OfflineStops(FeelTuning feel, uint seed, List<Stop> stops)
        {
            MatchDirector director = NewDirector(seed, false);
            var yardstick = new Yardstick(feel, _config.Tuning);
            var events = new List<SimEvent>();
            director.SimEventRaised += events.Add;
            int expected = 0;
            int stopped = 0;
            bool isNearEdge = false;
            for (int i = 0; i < MaxFrames && director.Half == 0 && director.Stage != MatchStage.HalfEnd; i++)
            {
                int tick = director.World.Tick;
                bool wasStopped = director.HitStopActive;
                events.Clear();
                director.Tick(Frame, Hand(i));
                yardstick.PassFrame();
                if (wasStopped) stopped++;
                if (director.World.Tick == tick) continue;

                // 다시 걸었다: 앞의 멈춤이 끝났다
                if (expected > 0) stops.Add(new Stop(expected, stopped, isNearEdge));
                stopped = 0;
                expected = yardstick.Frames(events);
                isNearEdge = yardstick.WasNearEdge;
            }
        }

        private void OnlineStops(FeelTuning feel, uint seed, List<Stop> stops)
        {
            NetStep step = NewStep(feel, seed);
            var yardstick = new Yardstick(feel, _config.Tuning);
            var events = new List<SimEvent>();
            var inputs = new PackedInput[TurnSetup.MaxSeats];
            int expected = 0;
            int stopped = 0;
            while (!step.IsDone && step.Frame < MaxFrames)
            {
                // 슬로모션이 건너뛴 프레임은 멈춤이 아니다: 멈춤으로 지나간 프레임만 센다
                bool wasStopped = step.IsStopped;
                inputs[0] = PackedInput.Pack(Hand(step.Frame));
                step.Advance(inputs, 1, 0);
                yardstick.PassFrame();
                if (wasStopped) stopped++;
                if (!step.Walked) continue;

                if (expected > 0) stops.Add(new Stop(expected, stopped, false));
                stopped = 0;
                events.Clear();
                for (int i = 0; i < step.EventCount; i++)
                {
                    events.Add(step.GetEvent(i));
                }

                expected = yardstick.Frames(events);
            }
        }

        // 앞으로 가며 밀치기를 쥐었다 놓는 손 (부딪침이 자주 난다)
        private static SimInput Hand(int frame)
        {
            return new SimInput { MoveX = ((frame / 50) % 3) - 1, MoveY = 1f, Shove = (frame / 18) % 2 == 0, AimAssist = true };
        }

        private MatchDirector NewDirector(uint seed, bool isStaged)
        {
            var lineup = new MatchLineup(
                _config.Persona(BalanceReport.Hero), _config.Persona(BalanceReport.Kkami),
                _config.Persona(BalanceReport.Nabi), _config.Persona(BalanceReport.Mochi),
                _config.Level(BalanceReport.Normal), false);
            // 결정 장면을 살피는 눈은 카드가 있는 경기에만 있다
            var director = new MatchDirector(_config, lineup, _feel, isStaged);
            director.Begin(seed, true, false);
            while (director.Stage != MatchStage.Prep && director.Stage != MatchStage.Run) director.Tick(Frame, default);
            return director;
        }

        // 깃발 고양이 자리만 손이고 막는 고양이 둘은 AI 다 (오프라인의 전반과 같은 짜임)
        private NetStep NewStep(FeelTuning feel, uint seed)
        {
            SimConfig config = MakjaDataBuilder.ReadStartValues();
            var setup = new TurnSetup { Turn = 1, Seed = seed, Delay = 2, SeatCount = 3, Course = Array.IndexOf(config.Courses, config.Course) };
            setup.SetSeat(0, 0, PersonaIndex(config, BalanceReport.Hero), LevelIndex(config), ItemKind.None);
            setup.SetSeat(1, TurnSetup.NoOwner, PersonaIndex(config, BalanceReport.Kkami), LevelIndex(config), ItemKind.None);
            setup.SetSeat(2, TurnSetup.NoOwner, PersonaIndex(config, BalanceReport.Nabi), LevelIndex(config), ItemKind.None);
            var step = (NetStep)new NetStepFactory(config, feel).Create(setup);
            Assert.IsNotNull(step, "차림이 맞지 않는다");
            return step;
        }

        private static int PersonaIndex(SimConfig config, string name)
        {
            return Array.FindIndex(config.Personas, p => p.Name == name);
        }

        private static int LevelIndex(SimConfig config)
        {
            return Array.FindIndex(config.Levels, l => l.Name == BalanceReport.Normal);
        }
    }
}
