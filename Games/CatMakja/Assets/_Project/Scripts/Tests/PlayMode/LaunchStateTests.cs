using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Save;
using CatGames.Core.Scenes;
using CatGames.Core.Settings;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 앱을 켜 둔 동안만 사는 것: 경기의 씨앗 흐름 (MatchSeeds) 과 개발 빌드의 견줄 값 (DevOptions). 둘 다 저장하지 않는다.
    /// 오늘의 골목의 정해진 씨앗은 AfterEndingTests 가 본다.
    /// </summary>
    public sealed class LaunchStateTests : GameSceneTestBase
    {
        [UnityTest]
        public IEnumerator Matches_WhileTheAppIsOn_GetANewSeedEachTime_AcrossScenesToo()
        {
            yield return BootToTitle();
            yield return TouchStart();
            uint first = Director.Seed;
            Assert.AreEqual(FirstSeed, first, "테스트는 정한 값에서 시작한다");

            Match.Restart();
            uint second = Director.Seed;
            Assert.AreNotEqual(first, second, "다시 하면 다른 판이다");

            yield return LeaveMatch();
            yield return TouchStart();
            Assert.AreNotEqual(first, Director.Seed, "타이틀에 다녀와도 처음 판으로 돌아가지 않는다");
            Assert.AreNotEqual(second, Director.Seed);
        }

        [UnityTest]
        public IEnumerator WhiffSwitch_ChangesOnlyTheNextMatchesOfThisLaunch_AndSavesNothing()
        {
            yield return BootToTitle();
            Assert.IsTrue(IsShown(WhiffButton), "에디터와 개발 빌드에는 전환 단추가 있다");
            Assert.IsTrue(IsShown(WhiffButton + "/Label"));
            Assert.IsFalse(IsShown(WhiffButton + "/ShortLabel"));
            string save = ReadIfThere(Services.Get<SaveSystem>().FilePath);
            string settings = ReadIfThere(Services.Get<DeviceSettings>().FilePath);

            yield return Tap(WhiffButton);
            Assert.IsTrue(IsShown(WhiffButton + "/ShortLabel"), "지금 값을 단추가 말한다");
            Assert.IsFalse(IsShown(WhiffButton + "/Label"));
            yield return TouchStart();
            SimTuning tuning = Director.World.Tuning;
            Assert.Greater(tuning.ShoveRecoverShort, 0f);
            Assert.AreEqual(tuning.ShoveRecoverShort, tuning.ShoveRecover, "짧은 쪽으로 견준다");
            yield return LeaveMatch();
            Assert.AreEqual(save, ReadIfThere(Services.Get<SaveSystem>().FilePath), "게임 저장에 적지 않는다");
            Assert.AreEqual(settings, ReadIfThere(Services.Get<DeviceSettings>().FilePath), "기기 설정에 적지 않는다");

            // 껐다 켜면 기본값이다: 긴 쪽이고, 에셋의 값은 그대로였다
            yield return Relaunch(SystemLanguage.English);
            yield return BootToTitle();
            Assert.IsTrue(IsShown(WhiffButton + "/Label"));
            yield return TouchStart();
            tuning = Director.World.Tuning;
            Assert.Greater(tuning.ShoveRecover, tuning.ShoveRecoverShort, "기본은 긴 쪽이다");
        }

        private static string ReadIfThere(string path)
        {
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }

        private IEnumerator LeaveMatch()
        {
            yield return SkipTo(MatchStage.Run);
            yield return Tap(PauseButton);
            yield return Tap(PauseToTitleButton);
            yield return Tap(ConfirmLeaveButton);
            yield return WaitForScene(SceneNames.Title);
        }
    }
}
