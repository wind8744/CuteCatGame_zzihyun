using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>사건 하나로는 볼 수 없는 경기의 소리: 이어지는 소리, 느린 순간, 다시 보기, 이어 하기의 셈, 거절, 목소리의 쉬는 시간.</summary>
    public sealed class MatchMomentSoundTests : SoundTestBase
    {
        private const int MaxMatches = 12;
        private static readonly string[] ReplaySounds = { "SFX_Replay_In", "SFX_Replay_Loop", "SFX_Replay_Hit" };

        [UnityTest]
        public IEnumerator Replay_PlaysOnlyItsOwnSounds()
        {
            yield return OpenSoundMatch();
            for (int match = 0; Director.Stage != MatchStage.Replay; match++)
            {
                Assert.Less(match, MaxMatches, "전제: 몇 판 안에 다시 볼 장면이 나온다");
                while (Director.Stage != MatchStage.Replay && Director.Stage != MatchStage.Result)
                {
                    Heard.Clear();

                    // 실제보다 훨씬 빨리 돌아 자리가 가득 찬다: 앞 프레임의 소리를 치운다
                    Player.StopAllSounds();
                    Match.Advance(Frame, ScriptedPlayer.Think(Director));
                }

                yield return null;
                if (Director.Stage == MatchStage.Result) Match.Restart();
            }

            CollectionAssert.Contains(Heard, "SFX_Replay_In");
            Heard.RemoveAll(name => !name.StartsWith("SFX_Replay_", StringComparison.Ordinal));
            while (Director.Stage == MatchStage.Replay)
            {
                CollectionAssert.IsSubsetOf(Heard, ReplaySounds, "본 경기의 소리가 다시 울린다");
                Match.Advance(Frame, default);
            }

            foreach (string name in ReplaySounds) Assert.AreEqual(1, CountHeard(name), name);
            Assert.AreEqual(1, CountHeard("SFX_Replay_Out"));
        }

        [UnityTest]
        public IEnumerator Slow_SinksTheMusic_AndBringsItBack()
        {
            yield return OpenSoundMatch();
            float before = 1f;
            for (int match = 0; !Director.IsSlow; match++)
            {
                Assert.Less(match, MaxMatches, "전제: 몇 판 안에 느린 순간이 나온다");
                while (!Director.IsSlow && Director.Stage != MatchStage.Result)
                {
                    Player.StopAllSounds();
                    Step();
                }

                yield return null;
                if (!Director.IsSlow) Match.Restart();
            }

            CollectionAssert.Contains(Heard, "SFX_Slow_In");
            Assert.Less(Player.MusicDip, 1f, "음악이 물러난다");

            // 막판이면 1.06 × 0.85, 아니면 0.85
            yield return WaitUntil(() => Player.MusicPitch < before, "가라앉은 음악");
            float low = Player.MusicPitch;
            while (Director.IsSlow && Director.Stage == MatchStage.Run) Match.Advance(Frame, default);
            if (Director.Stage != MatchStage.Run) yield break;
            Match.Advance(Frame, default);
            yield return WaitUntil(() => Player.MusicPitch >= before, "돌아온 음악");
            Assert.Greater(Player.MusicPitch, low);
        }

        [UnityTest]
        public IEnumerator Resume_CountsThree_ThenLetsTheSoundsGo()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);
            Match.enabled = true;
            yield return Tap(PauseButton);
            Assert.IsTrue(Player.IsPaused);
            Heard.Clear();
            yield return Tap(ResumeButton);
            Assert.Greater(Match.ResumeSecondsLeft, 0f, "전제: 셋을 센다");
            while (Match.ResumeSecondsLeft > 0f)
            {
                Assert.IsTrue(Player.IsPaused, "세는 동안 멈춘 소리가 먼저 흐른다");
                yield return null;
            }

            yield return null;
            Assert.AreEqual(3, CountHeard("SFX_UI_Count"));
            Assert.IsFalse(Player.IsPaused);
        }

        [UnityTest]
        public IEnumerator Item_WithNoneLeft_IsRefused()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);
            CatBody me = Director.World.GetCat(Director.PlayerCat);
            Director.World.GiveItem(Director.PlayerCat, ItemKind.Cucumber, 1);
            Match.PressItem();
            for (int i = 0; i < MaxFrames && me.ItemUses > 0; i++) Match.Advance(Frame, default);

            Assert.AreEqual(0, me.ItemUses, "전제: 다 썼다");
            yield return new WaitForSecondsRealtime(0.5f);
            Heard.Clear();
            Match.PressItem();
            Assert.AreEqual(1, CountHeard("SFX_UI_Deny"));
            Match.PressItem();
            Assert.AreEqual(1, CountHeard("SFX_UI_Deny"), "연달아 눌러도 다다다 울리지 않는다");
        }

        [UnityTest]
        public IEnumerator Decided_OnlyTheClockRunningOut_IsABuzzer()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);
            Director.World.SetChallenge(new TurnRecord(true, 1200, 1f));
            Heard.Clear();
            Raise(Make(SimEventType.Decided, Director.PlayerCat));
            CollectionAssert.AreEqual(new[] { "SFX_Match_TimeUp" }, Heard);

            Player.StopAllSounds();
            Director.World.SetChallenge(new TurnRecord(false, 3600, 0.4f));
            Heard.Clear();
            Raise(Make(SimEventType.Decided, Director.PlayerCat));
            CollectionAssert.AreEqual(new[] { "SFX_Match_Broken" }, Heard, "못 닿은 기록을 넘은 것은 부저가 아니다");
        }

        [UnityTest]
        public IEnumerator Voices_OneCat_SaysOneThingAtATime()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);
            yield return new WaitForSecondsRealtime(1f);
            Heard.Clear();
            int me = Director.PlayerCat;
            for (int i = 0; i < 5; i++)
            {
                Raise(Make(SimEventType.YarnHit, me, 1f));
                yield return new WaitForSecondsRealtime(0.06f);
            }

            Assert.AreEqual(1, CountHeard("SFX_Nabi_Startle"), "잇달아 맞아도 한 번만 놀란다");
            Raise(Make(SimEventType.SpringLaunch, me));
            Assert.AreEqual(1, CountHeard("SFX_Nabi_Fling"), "날아가는 비명은 하던 말을 끊고 나온다");
        }

        [UnityTest]
        public IEnumerator Loops_FollowWhatIsOnTheCourse()
        {
            yield return OpenSoundMatch();
            yield return HearIn("MarketA", "SFX_Boot_Step", null);
            yield return HearIn("LivingA", "SFX_Vacuum_Loop", null);
            yield return HearIn("AlleyA", "SFX_GiantYarn_Roll", "GiantYarn");

            // 순한 맛의 모찌는 자리에서 존다
            yield return HearIn("AlleyA", "SFX_Mochi_Purr", null, Enumerable.Range(0, Menu.LevelCount).First(Menu.IsGentle));
        }

        [UnityTest]
        public IEnumerator Balloon_OnTheBouncyDay_FliesWithAWhistle()
        {
            yield return OpenSoundMatch();
            yield return HearIn("AlleyA", "SFX_Balloon_Fly", "Balloon");
        }

        [UnityTest]
        public IEnumerator Gaze_AtTheFish_SaysMeow()
        {
            yield return OpenSoundMatch();
            for (int match = 0; match < MaxMatches; match++)
            {
                ChooseCourse(match % 2 == 0 ? "MarketA" : "MarketB");
                while (Director.Stage != MatchStage.Result)
                {
                    Heard.Clear();
                    Player.StopAllSounds();
                    Step();
                    int cat = Enumerable.Range(0, Director.World.CatCount).FirstOrDefault(i => Director.IsGazing(i));
                    if (Director.Stage != MatchStage.Run || !Director.IsGazing(cat)) continue;
                    Assert.IsTrue(Heard.Exists(name => name.EndsWith("_Meow", StringComparison.Ordinal)), "한눈을 팔기 시작하며 말을 건다");
                    yield break;
                }

                yield return null;
            }

            Assert.Fail("전제: 시장에서 한눈을 판다");
        }

        private IEnumerator HearIn(string course, string sound, string mutator, int level = -1)
        {
            var choice = new FreeChoice { Level = level < 0 ? Menu.NormalLevel : level };
            while (Menu.GetCourse(choice.Course).CourseName != course) choice.Course++;
            if (mutator != null)
            {
                choice.Mutator = 1;
                while (!Menu.GetMutator(choice.Mutator).MutatorName.StartsWith(mutator, StringComparison.Ordinal)) choice.Mutator++;
            }

            Heard.Clear();
            for (int match = 0; match < MaxMatches && !Heard.Contains(sound); match++)
            {
                // 모찌가 상대로 막는 조합까지 돌아본다
                choice.Partner = match % Menu.CatCount;
                choice.SwapsEnemies = match / Menu.CatCount % 2 == 1;
                Match.Play(MatchPlan.ForFree(Menu, choice));
                while (Director.Stage != MatchStage.Result && !Heard.Contains(sound)) Step();
                yield return null;
            }

            Assert.Contains(sound, Heard, course + " " + mutator);
        }
    }
}
