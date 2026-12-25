using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.UI;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>앱을 아무 때나 떠났다 오기, 떠난 채로 꺼지기, 저장을 쓸 수 없을 때, 맵을 읽지 못할 때 (M1 §4).</summary>
    public sealed class LeaveAndReturnTests : GameSceneTestBase
    {
        private const string Round = "Qualifier";
        private const string BracketStart = BracketCanvas + "/Card/StartButton";
        private const string Notice = TitleMenu + "/SaveNotice";
        private const int MaxFrames = 60 * 400;
        private const int MaxMatches = 30;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryTitlePage_LeftAndReturned_StaysWhereItWas([ValueSource(nameof(Pages))] TitlePage page)
        {
            SeedEverythingOpen();
            yield return BootToTitle();
            yield return OpenPage(page);
            var player = Services.Get<SoundPlayer>();
            AudioClip song = player.CurrentMusic;

            LeaveApp();
            Assert.IsTrue(player.IsSuspended);
            Assert.IsTrue(File.Exists(Services.Get<SaveSystem>().FilePath), "떠날 때 저장한다");
            ReturnToApp();
            yield return null;
            yield return null;
            yield return null;

            Assert.AreEqual(page, Object.FindAnyObjectByType<TitleScreen>().Page);
            Assert.IsFalse(player.IsSuspended);
            Assert.AreSame(song, player.CurrentMusic);
            Assert.IsTrue(player.IsMusicPlaying, "돌아왔는데 곡이 없다");

            yield return Relaunch(SystemLanguage.English);
            yield return BootToTitle();
            Assert.AreEqual(TitlePage.Menu, Object.FindAnyObjectByType<TitleScreen>().Page);
            Assert.IsTrue(Services.Get<CampaignProgress>().IsEndingSeen, "진행을 잃었다");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryMoment_LeftAndReturned_WaitsThenGoesOn_AndKilledKeepsOnlyWhatWasDecided(
            [Values("Lineup", "Sweep", "Prep", "Run", "Slow", "HalfEnd", "Replay", "Swap", "SecondRun", "MatchEnd", "ResultRace", "Result")] string moment)
        {
            yield return OpenCupMatch();
            yield return StepTo(moment);
            bool isOver = moment == "ResultRace" || moment == "Result";
            bool isDecided = isOver || moment == "MatchEnd";
            MatchStage stage = Director.Stage;
            var player = Services.Get<SoundPlayer>();
            Match.enabled = true;
            bool hadMusic = player.IsMusicPlaying;

            LeaveApp();
            Assert.IsTrue(player.IsSuspended);
            int ticks = Director.World.ClockTicks;
            float stageTime = Director.StageTime;
            ReturnToApp();
            for (int i = 0; i < 10; i++) yield return null;

            Assert.IsFalse(player.IsSuspended);
            Assert.AreEqual(hadMusic, player.IsMusicPlaying, "돌아온 뒤의 곡이 다르다");
            Assert.AreEqual(!isOver, Match.IsPaused, "하던 경기만 멈춰 기다린다");
            if (!isOver)
            {
                Assert.AreEqual(ticks, Director.World.ClockTicks, "돌아왔더니 시계가 갔다");
                Assert.AreEqual(stageTime, Director.StageTime);
                Assert.IsTrue(player.IsPaused, "멈춘 동안 효과음이 난다");
                yield return Tap(ResumeButton);
                yield return WaitUntil(() => Director.StageTime > stageTime || Director.Stage != stage, "이어지기");
                yield return null;
                Assert.IsFalse(player.IsPaused, "이어졌는데 효과음이 멈춰 있다");
            }
            else
            {
                yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            }

            // 떠난 채로 꺼진다
            LeaveApp();
            bool hasWon = Services.Get<CampaignProgress>().IsWon(Round);
            int losses = Services.Get<CampaignProgress>().LossesIn(Round);
            if (isDecided) Assert.AreEqual(Director.PlayerWon ? (true, 0) : (false, 1), (hasWon, losses), "정해진 승패가 적혀 있지 않다");
            yield return Relaunch(SystemLanguage.English);
            Assert.AreEqual((hasWon, losses), (Services.Get<CampaignProgress>().IsWon(Round), Services.Get<CampaignProgress>().LossesIn(Round)));
            yield return BootToTitle();
            yield return Tap(StartButton);
            Find(BracketStart);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RewardCard_LeftAndKilled_KeepsTheItem()
        {
            yield return OpenCupMatch();
            for (int i = 0; ; i++)
            {
                Assert.Less(i, MaxMatches, "이기지 못했다");
                yield return FinishMatch();
                bool hasWon = Director.PlayerWon;
                yield return Tap(RematchButton);
                if (hasWon) break;
            }

            Find(RewardCanvas + "/Content/Card/TakeButton");
            LeaveApp();
            ReturnToApp();
            yield return null;
            yield return null;
            Find(RewardCanvas + "/Content/Card/TakeButton");
            Assert.IsFalse(IsShown(ResumeButton), "받는 카드 위에 멈춤 창이 떴다");

            LeaveApp();
            yield return Relaunch(SystemLanguage.English);
            Assert.IsTrue(Services.Get<CampaignProgress>().IsWon(Round));
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketStart);
            yield return WaitForScene(SceneNames.Game);
            Assert.AreEqual(1, Services.Get<GameFlow>().Round, "다음 판이 열려 있다");
        }

        [UnityTest]
        public IEnumerator Practice_LeftInEveryScene_ComesBackToTheSameScene()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return WaitForScene(SceneNames.Game);
            var practice = Object.FindAnyObjectByType<PracticeSession>();
            for (int i = 0; i < 5; i++)
            {
                practice.Open(i);
                yield return null;
                LeaveApp();
                ReturnToApp();
                yield return null;
                yield return null;
                Assert.IsTrue(Match.IsPaused, i + " 번째 장면");
                yield return Tap(ResumeButton);
                Assert.IsFalse(Match.IsPaused);
                Assert.AreEqual(i, practice.Index);
            }

            LeaveApp();
            yield return Relaunch(SystemLanguage.English);
            Assert.IsFalse(Services.Get<PlayerProfile>().IsPracticeDone);
            Assert.AreEqual("Tuxedo", Services.Get<PlayerProfile>().Fur, "고른 털은 남는다");
        }

        /// <summary>타이틀에서 경기로 가는 도중에 떠났다 와도 닿는다.</summary>
        [UnityTest]
        public IEnumerator SceneChange_LeftInTheMiddle_StillArrives()
        {
            yield return BootToTitle();
            yield return Tap(MapPickerButton);
            yield return WaitUntil(IsSettled, "화면이 자리 잡기");
            Vector2 start = CenterOf(FreeCard + "/StartButton");
            Touch(1, TouchPhase.Began, start);
            yield return null;
            Touch(1, TouchPhase.Ended, start);
            for (int i = 0; i < 30 && SceneManager.GetActiveScene().name == SceneNames.Title; i++)
            {
                LeaveApp();
                ReturnToApp();
                yield return null;
            }

            yield return WaitForScene(SceneNames.Game);
            Assert.IsNotNull(Director);
            Assert.IsFalse(Services.Get<SoundPlayer>().IsSuspended);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator SaveBlocked_GameGoesOnAndTitleSaysSo_UntilItWorksAgain()
        {
            yield return OpenCupMatch();

            // 저장 폴더의 자리에 파일을 두면 디스크가 찬 것처럼 쓰기가 전부 실패한다
            string folder = Path.GetDirectoryName(Services.Get<SaveSystem>().FilePath);
            string aside = folder + ".aside";
            if (Directory.Exists(folder)) Directory.Move(folder, aside);
            File.WriteAllText(folder, "blocked");
            LogAssert.ignoreFailingMessages = true;
            yield return FinishMatch();
            bool hasWon = Director.PlayerWon;
            Assert.IsTrue(Services.Get<SaveSystem>().IsFailing);
            LeaveApp();
            ReturnToApp();
            yield return Tap(ToTitleButton);
            yield return WaitForScene(SceneNames.Title);
            yield return Tap(BracketCanvas + "/Card/BackButton");
            Find(Notice);
            StringAssert.Contains("save", Find(Notice).GetComponentInChildren<TMPro.TMP_Text>().text.ToLowerInvariant());
            Assert.AreEqual(hasWon, Services.Get<CampaignProgress>().IsWon(Round), "켜져 있는 동안은 진행이 이어진다");

            // 자리가 나면 다음에 저절로 적고 말이 사라진다
            File.Delete(folder);
            if (Directory.Exists(aside)) Directory.Move(aside, folder);
            LogAssert.ignoreFailingMessages = false;
            yield return ReopenTitle();
            yield return null;
            Assert.IsFalse(IsShown(Notice));
            Assert.IsFalse(Services.Get<SaveSystem>().IsFailing);
            yield return Relaunch(SystemLanguage.English);
            Assert.AreEqual(hasWon, Services.Get<CampaignProgress>().IsWon(Round), "막혔던 동안의 진행도 적혔다");
        }

        [UnityTest]
        public IEnumerator MapMissing_ComesBackToTheTitleAndSaysSo_ThenWorksAgain()
        {
            yield return BootToTitle();
            var locators = new System.Collections.Generic.List<IResourceLocator>(Addressables.ResourceLocators);
            LogAssert.ignoreFailingMessages = true;
            try
            {
                foreach (IResourceLocator locator in locators) Addressables.RemoveResourceLocator(locator);
                yield return Tap(MapPickerButton);
                yield return Tap(FreeCard + "/StartButton");
                yield return WaitUntil(() => Services.Get<GameFlow>().IsMapMissing, "맵을 읽지 못함");
                yield return WaitForScene(SceneNames.Title);
                Find(Notice);
                StringAssert.Contains("restart the app", Find(Notice).GetComponentInChildren<TMPro.TMP_Text>().text.ToLowerInvariant());
            }
            finally
            {
                foreach (IResourceLocator locator in locators) Addressables.AddResourceLocator(locator);
                LogAssert.ignoreFailingMessages = false;
            }

            yield return TouchStart();
            Assert.IsFalse(Services.Get<GameFlow>().IsMapMissing);
            yield return SkipTo(MatchStage.Run);
        }

        // 온라인의 화면 둘 (문, 방) 은 뺀다: 방 서비스가 있어야 열리고, 거기서는 떠날 때 저장하지 않는 것이 규칙이다 (M2 검토 8.5).
        // 그 둘의 떠났다 돌아오기는 RoomFlowTests.EnteringAndLeavingTheRoom_ChangesNoSaveFile_EvenWhenTheAppGoesAway 가 본다.
        private static TitlePage[] Pages()
        {
            return Array.FindAll((TitlePage[])Enum.GetValues(typeof(TitlePage)), page => page != TitlePage.Online && page != TitlePage.Room);
        }

        private static IEnumerator OpenPage(TitlePage page)
        {
            Services.Get<GameFlow>().Page = page;
            yield return ReopenTitle();
            yield return null;
            yield return null;
            Assert.AreEqual(page, Object.FindAnyObjectByType<TitleScreen>().Page);
        }

        private IEnumerator OpenCupMatch()
        {
            Services.Get<PlayerProfile>().ChooseFur("Tuxedo");
            Services.Get<PlayerProfile>().FinishPractice();
            yield return BootToTitle();
            yield return Tap(StartButton);
            yield return Tap(BracketStart);
            yield return WaitForScene(SceneNames.Game);
        }

        // 손으로 한 프레임씩 그 순간까지 간다
        private static IEnumerator StepTo(string moment)
        {
            Match.enabled = false;
            for (int i = 0; !IsAt(moment); i++)
            {
                Assert.Less(i, MaxFrames, moment + " 에 닿지 못했다");
                bool isCard = Director.Stage == MatchStage.Lineup || Director.Stage == MatchStage.Sweep;
                if (isCard && Director.CanSkip) Match.Skip();
                else Match.Advance(Frame, ScriptedPlayer.Think(Director));

                // 다른 경기를 봐야 나오는 순간도 있다 (느려지는 순간, 다시 보기)
                if (Director.Stage == MatchStage.Result && !IsAt(moment)) Match.Restart();
                if (i % 240 == 0) yield return null;
            }
        }

        private static bool IsAt(string moment)
        {
            switch (moment)
            {
                case "Slow":
                    return Director.IsSlow;
                case "SecondRun":
                    return Director.Half == 1 && Director.Stage == MatchStage.Run;
                case "ResultRace":
                case "Result":
                    return Director.Stage == MatchStage.Result;
                default:
                    return Director.Stage.ToString() == moment;
            }
        }
    }
}
