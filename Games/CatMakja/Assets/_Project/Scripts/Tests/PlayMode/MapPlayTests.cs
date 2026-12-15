using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Audio;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>실제 Game 씬의 맵 넷: 대진 카드에서 고르기, 한 경기가 끝까지 가기, 장치의 예고가 먼저 보이기, 할당 0 (허브 §9, M1 S4).</summary>
    public sealed class MapPlayTests : GameSceneTestBase
    {
        private const float Frame = 1f / 60f;
        private const int MatchFrames = 60 * 150;
        private const int MeasuredFrames = 600;
        private const int Patience = 60 * 30;
        private const string CourseChip = CardsCanvas + "/Lineup/Card/NextCourse";
        private const string RivalsChip = CardsCanvas + "/Lineup/Card/NextRivals";
        private static readonly string[] Courses = { "AlleyA", "AlleyB", "RooftopA", "RooftopB", "MarketA", "MarketB", "LivingA", "LivingB" };

        [UnityTest]
        public IEnumerator Lineup_CourseChipTapped_GoesRoundEveryCourseAndKeepsTheCardAndItem()
        {
            yield return OpenLineup();
            Match.ChooseItem(ItemKind.Cucumber);
            for (int i = 1; i <= Courses.Length; i++)
            {
                yield return Tap(CourseChip);
                Assert.AreEqual(Courses[i % Courses.Length], Director.World.Course.Name);
                Assert.AreEqual(MatchStage.Lineup, Director.Stage, "고르는 누름은 카드를 넘기지 않는다");
                Assert.AreEqual(ItemKind.Cucumber, Director.PlayerItem, "고른 소품은 그대로다");
                string shown = CourseChip + "/Map_" + Director.World.Course.Map;
                Assert.AreEqual(1f, Find(shown).GetComponent<CanvasGroup>().alpha, "맵의 이름이 보인다");
            }
        }

        [UnityTest]
        public IEnumerator Lineup_RivalsChipTapped_ChangesTheFourCats()
        {
            yield return OpenLineup();
            var pairs = new HashSet<string>();
            for (int i = 0; i < 3; i++)
            {
                pairs.Add(Match.GetPersona(1).name + "+" + Match.GetPersona(2).name);
                Assert.AreSame(
                    Match.EnemyRunner.Look.Poses.GetSprite(CatPose.Stand), Find(CardsCanvas + "/Lineup/Card/Them/Cat_Nabi").GetComponent<Image>().sprite, "카드의 그림도 바뀐다");
                yield return Tap(RivalsChip);
                Assert.AreEqual(MatchStage.Lineup, Director.Stage);
            }

            Assert.AreEqual(3, pairs.Count);
            Assert.AreEqual(0, Match.Rivals, "한 바퀴 돌아온다");
        }

        [UnityTest]
        public IEnumerator Match_OnEveryCourse_PlaysToTheResult()
        {
            foreach (string course in Courses)
            {
                yield return OpenLineup();
                Match.enabled = false;
                ChooseCourse(course);
                Assert.AreEqual(1, Object.FindObjectsByType<PaintedMatchView>().Length);
                var halves = new HashSet<int>();
                for (int i = 0; i < MatchFrames && Director.Stage != MatchStage.Result; i++)
                {
                    Match.Advance(Frame, ScriptedPlayer.Think(Director));
                    if (Director.Stage == MatchStage.Run) halves.Add(Director.Half);
                }

                Assert.AreEqual(MatchStage.Result, Director.Stage, course + ": 경기가 끝나지 않는다");
                Assert.AreEqual(2, halves.Count, course);
                Assert.IsTrue(Director.FirstRecord.Finished || Director.SecondRecord.Finished || Director.FirstRecord.Progress > 0.5f, course);
            }
        }

        [UnityTest]
        public IEnumerator Music_EveryMap_PlaysAMatchTrack()
        {
            yield return OpenLineup();
            var player = Services.Get<SoundPlayer>();
            var tracks = new HashSet<string>();
            foreach (string course in Courses)
            {
                ChooseCourse(course);
                yield return null;
                Assert.That(player.CurrentMusic.name, Does.StartWith("BGM_Match_"), course);
                tracks.Add(player.CurrentMusic.name);
            }

            Assert.AreEqual(2, tracks.Count, "맵을 옮기면 곡도 바뀐다");
        }

        [UnityTest]
        public IEnumerator Wind_BeforeItBlows_TheLaundryAndWarningShow()
        {
            yield return OpenRun("RooftopA");
            PaintedMatchView view = Object.FindAnyObjectByType<PaintedMatchView>();
            Assert.AreEqual(0, view.WindStrength(0));
            AdvanceUntil(() => Director.World.GetWind(0, out _) == HazardPhase.Warn);
            Assert.AreEqual(1, view.WindStrength(0), "불기 전에 빨래가 먼저 나부낀다");
            AdvanceUntil(() => Director.World.GetWind(0, out _) == HazardPhase.Active);
            Assert.AreEqual(2, view.WindStrength(0));
        }

        [UnityTest]
        public IEnumerator Boot_BeforeItComes_ItsPathShows()
        {
            yield return OpenRun("MarketA");
            PaintedMatchView view = Object.FindAnyObjectByType<PaintedMatchView>();
            Mover boot = Director.World.GetMover(0);
            Assert.AreEqual(MoverKind.Boot, boot.Kind);
            AdvanceUntil(() => boot.Phase == HazardPhase.Warn);
            Assert.IsFalse(view.IsHazardShown(0, out bool isWarned), "몸은 아직 없다");
            Assert.IsTrue(isWarned, "지나갈 길이 먼저 보인다");
            AdvanceUntil(() => boot.Phase == HazardPhase.Active);
            Assert.IsTrue(view.IsHazardShown(0, out _));
        }

        [UnityTest]
        public IEnumerator Patrol_Always_ShowsItselfAndWhereItGoes()
        {
            yield return OpenRun("LivingA");
            PaintedMatchView view = Object.FindAnyObjectByType<PaintedMatchView>();
            for (int i = 0; i < MeasuredFrames && Director.Stage == MatchStage.Run; i++)
            {
                Match.Advance(Frame, default);
                Assert.IsTrue(view.IsHazardShown(0, out bool isWarned));
                Assert.IsTrue(isWarned, "가는 쪽이 늘 보인다");
            }
        }

        [UnityTest]
        public IEnumerator Pointer_PatrolComingFromOffScreen_IsPointedAt()
        {
            yield return OpenRun("LivingA");
            CanvasGroup pointer = Find(HudCanvas + "/HazardPointer").GetComponent<CanvasGroup>();
            Assert.AreEqual(0f, pointer.alpha);
            CatBody me = Director.World.Runner;

            // 순찰이 올라오는 동안 그 위쪽, 화면 하나 너머에 선다
            Mover patrol = Director.World.GetMover(0);
            me.X = -2.6f;
            me.Y = patrol.Y + 17f;
            for (int i = 1; i < Director.World.CatCount; i++) Director.World.GetCat(i).Y = Director.World.Course.Length - i;

            // 카메라가 따라 올라와 청소기가 화면 아래로 벗어난다
            AdvanceUntil(() => ViewY(patrol) < -0.2f && patrol.DirY > 0f);
            Assert.AreEqual(1f, pointer.alpha, "화면 밖에서 다가오는 것을 가리킨다");

            AdvanceUntil(() => ViewY(patrol) > 0.05f);
            Assert.AreEqual(0f, pointer.alpha, "화면 안의 것은 가리키지 않는다");
        }

        private static float ViewY(Mover mover)
        {
            return Match.ToView(new Vector2(mover.X, mover.Y)).y;
        }

        [UnityTest]
        public IEnumerator Fall_FromTheRoof_HidesTheCatThenBringsItBack()
        {
            yield return OpenRun("RooftopA");
            CatBody me = Director.World.Runner;
            CatView cat = Object.FindAnyObjectByType<PaintedMatchView>().GetCat(World.RunnerIndex);
            me.X = 3f;
            me.Y = 21f;
            me.Vx = 8f;
            me.State = CatState.Air;
            me.StateTicks = SimTuning.TicksPerSecond;
            AdvanceUntil(() => me.State == CatState.Fall);
            AdvanceUntil(() => me.State == CatState.Free);
            Match.Advance(Frame, default);
            Assert.IsFalse(Director.World.IsVoid(me.X, me.Y));
            Assert.AreEqual(1f, cat.Animator.Renderer.color.a, 0.01f);
            Assert.IsTrue(cat.Animator.Renderer.enabled);
        }

        [UnityTest]
        public IEnumerator Frames_OnEveryMap_AllocateNothing()
        {
            foreach (string course in new[] { "RooftopA", "MarketA", "LivingA" })
            {
                yield return OpenLineup();
                Match.enabled = false;
                ChooseCourse(course);
                MatchRunner match = Match;
                for (int i = 0; i < MatchFrames && Director.Stage != MatchStage.Result; i++) match.Advance(Frame, ScriptedPlayer.Think(match.Director));
                match.Restart();
                while (match.Director.Stage != MatchStage.Run) match.Advance(Frame, default);
                TestDelegate frames = () =>
                {
                    for (int i = 0; i < MeasuredFrames; i++) match.Advance(Frame, ScriptedPlayer.Think(match.Director));
                };

                Assert.That(frames, Is.Not.AllocatingGCMemory(), course);
                Assert.AreEqual(MatchStage.Run, match.Director.Stage, "전제: 잰 동안 경기가 돌았다");
            }
        }

        private IEnumerator OpenLineup()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Assert.AreEqual(MatchStage.Lineup, Director.Stage);
            yield return null;
        }

        private IEnumerator OpenRun(string course)
        {
            yield return OpenLineup();
            Match.enabled = false;
            ChooseCourse(course);
            while (Director.Stage != MatchStage.Run)
            {
                Match.Advance(Frame, default);
                if (Director.CanSkip) Match.Skip();
            }
        }

        private static void AdvanceUntil(System.Func<bool> condition)
        {
            for (int i = 0; i < Patience && !condition(); i++) Match.Advance(Frame, default);
            Assert.IsTrue(condition(), "기다린 일이 오지 않았다");
        }
    }
}
