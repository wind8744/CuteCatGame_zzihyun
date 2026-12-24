using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>경기를 읽는 창 (M2 S4a): 혼자 하는 경기의 배역이 감독의 줄세우기와 같은 자리를 답하고, 내 고양이의 가중이 1 이면 큰 장면이 보는 사람과 무관하다.</summary>
    public sealed class MatchReadTests
    {
        private const float Frame = SimTuning.Dt;
        private const int MaxFrames = 60 * 150;
        private const uint Seed = 5u;
        private const int Matches = 12;

        private FeelSettingsAsset _feel;
        private SimConfig _config;

        [SetUp]
        public void SetUp()
        {
            _feel = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            _config = MakjaDataBuilder.ReadStartValues();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_feel);
        }

        [Test]
        public void SoloCast_InBothTurns_SeatsTheCatsWhereTheDirectorDoes([Values(true, false)] bool playerRunsFirst)
        {
            PersonaAsset hero = Load(BalanceReport.Hero);
            PersonaAsset partner = Load(BalanceReport.Kkami);
            PersonaAsset enemyRunner = Load(BalanceReport.Nabi);
            PersonaAsset enemyMate = Load(BalanceReport.Mochi);
            var seats = new Dictionary<CatSpec, PersonaAsset>();
            var lineup = new MatchLineup(Seat(hero, seats), Seat(partner, seats), Seat(enemyRunner, seats), Seat(enemyMate, seats), _config.Level(BalanceReport.Normal));
            var director = new MatchDirector(_config, lineup, _feel);

            // 내 고양이의 그림은 고른 털이다: 주인공의 기본 그림과 다른 것을 준다
            CatLookAsset fur = partner.Look;
            Assert.AreNotSame(hero.Look, fur, "전제");
            var cast = new SoloCast(hero, fur, partner, enemyRunner, enemyMate);
            cast.Watch(director);
            Assert.AreEqual(4, cast.Count);
            CollectionAssert.AreEqual(new[] { hero, partner, enemyRunner, enemyMate }, new[] { cast.Get(0), cast.Get(1), cast.Get(2), cast.Get(3) });

            director.Begin(Seed, playerRunsFirst);
            ExpectSeats(director, cast, seats, hero, fur, playerRunsFirst ? partner : enemyMate);
            var input = new SimInput { MoveY = 1f };
            for (int i = 0; i < MaxFrames && director.Half == 0; i++)
            {
                director.Skip();
                director.Tick(Frame, input);
            }

            Assert.AreEqual(1, director.Half, "전제: 후반까지 왔다");
            ExpectSeats(director, cast, seats, hero, fur, playerRunsFirst ? enemyMate : partner);
        }

        [Test]
        public void Highlight_WithPlayerScaleOne_IsTheSameWhoeverWatches()
        {
            int turns = 0;
            int weighted = 0;
            for (int m = 0; m < Matches; m++)
            {
                var match = new StagedMatch(_config, _feel, m);
                MatchDirector director = match.Director;
                World world = director.World;
                var runner = new HighlightWatch(1f);
                var blocker = new HighlightWatch(1f);
                var nobody = new HighlightWatch(1f);
                var mine = new HighlightWatch(_feel.ReplayPlayerScale);
                int ticks = 0;
                int clock = -1;
                float prep = -1f;

                // 세계가 한 틱 나아갔으면 그 틱의 사건을 본다. 히트스톱의 프레임에는 나아가지 않는다: 같은 사건을 두 번 보지 않는다.
                void Observe()
                {
                    if (world.ClockTicks == clock && world.PrepSecondsLeft == prep) return;
                    clock = world.ClockTicks;
                    prep = world.PrepSecondsLeft;
                    ticks++;
                    runner.Observe(world, ticks);
                    blocker.Observe(world, ticks);
                    nobody.Observe(world, ticks);
                    mine.Observe(world, ticks);
                }

                director.StageChanged += () =>
                {
                    switch (director.Stage)
                    {
                        case MatchStage.Prep:
                            runner.BeginTurn(World.RunnerIndex);
                            blocker.BeginTurn(2);
                            nobody.BeginTurn(MatchSeat.Absent);
                            mine.BeginTurn(director.PlayerCat);
                            break;
                        case MatchStage.HalfEnd:
                        case MatchStage.MatchEnd:
                            // 턴을 끝낸 틱의 사건도 그 턴의 것이다
                            Observe();
                            turns++;
                            string where = "경기 " + m + " 턴 " + director.Half;
                            Assert.AreEqual(director.BestMoment.Score, mine.Best.Score, "전제: 감독이 보는 것과 같은 것을 본다. " + where);
                            if (mine.Best.Score != nobody.Best.Score) weighted++;
                            ExpectSame(nobody.Best, runner.Best, where);
                            ExpectSame(nobody.Best, blocker.Best, where);
                            break;
                    }
                };
                match.Begin();
                match.Play(Observe);
            }

            Assert.AreEqual(Matches * 2, turns, "전제: 턴마다 견줬다");
            Assert.Greater(weighted, 0, "전제: 혼자 하는 경기의 가중은 장면의 점수를 바꾼다");
        }

        private static void ExpectSame(Highlight expected, Highlight actual, string where)
        {
            Assert.AreEqual(expected.Score, actual.Score, where);
            Assert.AreEqual(expected.FirstTick, actual.FirstTick, where);
            Assert.AreEqual(expected.LastTick, actual.LastTick, where);
            Assert.AreEqual(expected.Star, actual.Star, where);
            Assert.AreEqual(expected.Kind, actual.Kind, where);
        }

        private static void ExpectSeats(MatchDirector director, SoloCast cast, Dictionary<CatSpec, PersonaAsset> seats, PersonaAsset hero, CatLookAsset fur, PersonaAsset cheering)
        {
            World world = director.World;
            string turn = "턴 " + director.Half;
            for (int i = 0; i < world.CatCount; i++)
            {
                PersonaAsset seated = seats[world.GetCat(i).Spec];
                Assert.AreSame(seated, cast.PersonaOf(i), turn + " 자리 " + i);
                Assert.AreSame(seated == hero ? fur : seated.Look, cast.LookOf(i), turn + " 자리 " + i + " 의 그림");
            }

            Assert.AreSame(hero, cast.PersonaOf(director.PlayerCat), turn + ": 내 자리에는 내가 선다");
            Assert.AreSame(cheering.Look, cast.CheerLook, turn + ": 달리는 편의 남은 하나가 응원한다");
        }

        private static AiPersona Seat(PersonaAsset asset, Dictionary<CatSpec, PersonaAsset> seats)
        {
            AiPersona persona = asset.ToSim();
            seats.Add(persona.Spec, asset);
            return persona;
        }

        private static PersonaAsset Load(string name)
        {
            PersonaAsset asset = AssetDatabase.LoadAssetAtPath<PersonaAsset>(MakjaPaths.Persona(name));
            Assert.IsNotNull(asset, name);
            return asset;
        }
    }
}
