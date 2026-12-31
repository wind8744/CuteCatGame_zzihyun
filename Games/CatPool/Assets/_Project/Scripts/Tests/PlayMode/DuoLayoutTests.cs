#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>둘이서의 화면마다 글이 잘리지 않고, 단추가 안전 영역 안에서 손가락만 하고, 글과 단추가 서로 덮지 않는다: 여섯 화면비 × 두 언어.</summary>
    public sealed class DuoLayoutTests : LayoutTestBase
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryScreen_FitsAndNothingCoversAnother(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            Begin("S9_", size, language);
            FreshStart(language);
            PassTheFirstRun();
            yield return OpenGame(size.x, size.y);
            yield return Press("DuoButton");
            Look("01_Clock");
            foreach (int hour in new[] { 3, 6 })
            {
                yield return Press("Hour" + hour);
                Look("01_Clock_" + hour);
            }

            Assert.IsTrue(Night.OpenDuo(2, 11));
            foreach (int side in new[] { MatchPlay.Me, MatchPlay.Rival })
            {
                yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Pass && Play.Turn == side);
                yield return Wait(0.6f);
                Look("02_Pass_" + side);
                yield return TakeThePhone();
                yield return PullAtTheBots(0.6);
                Save("03_Aim_" + side);
                yield return LetGo(0.6);
                yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Seat && Play.Turn == side);
                yield return Wait(0.3f);
                Look("04_Seat_" + side);
                int free = 0;
                while (!Play.Match.CanSit(free) || free == Play.Match.SeatOf(side)) free++;
                yield return Touch(UnityEngine.InputSystem.TouchPhase.Began, SeatPixel(free));
                yield return Wait(0.3f);
                Look("05_Held_" + side);
                yield return Touch(UnityEngine.InputSystem.TouchPhase.Ended, SeatPixel(free));
            }

            // 하던 판: 이어 하기와 접을까
            yield return PlayOn(new List<ulong>(), () => Play.Stage == PlayStage.Aim);
            yield return Press("MenuButton");
            Look("06_Clock_Resume");
            yield return Press("Hour9");
            yield return Press("PlayButton");
            Look("07_Clock_Fold");
            yield return Press("FoldYesButton");

            var seen = new HashSet<int>();
            for (ulong seed = 1; seen.Count < 2; seed++)
            {
                Assert.Less(seed, 40, "한 편만 이긴다");
                Assert.IsTrue(Night.OpenDuo(NightHours.At((int)seed % 5), seed));
                yield return PlayOn(new List<ulong>(), () => false);
                if (!seen.Add(Play.Match.Winner)) continue;
                int winner = Play.Match.Winner;
                yield return WaitUntil(() => GameObject.Find("ResultBar") != null, "결과");
                yield return Wait(0.6f);
                Look("08_Result_" + winner);
            }

            // 꺼진 판이 있는 타이틀
            Assert.IsTrue(Night.OpenDuo(12, 5));
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount > 1);
            string going = string.Format(TextOf(GameText.DuoGoing), 12, Play.Match.ScoreOf(0), Play.Match.ScoreOf(1));
            ColdStart(language);
            yield return OpenScene(SceneNames.Title);
            yield return TakePhone(size.x, size.y);
            Assert.IsNotNull(GameObject.Find("ResumeText"), "이어 하기");
            Assert.IsTrue(Object.FindObjectsByType<TMP_Text>().Any(text => text.text == going), going);
            Look("09_Title");
        }

        private IEnumerator PullAtTheBots(double power)
        {
            Shot shot = MindOf(Play).ChooseShot(Play.Match).Shot;
            Play.Aim(shot.DirectionX, shot.DirectionY);
            yield return Pull(power);
            yield return Wait(0.3f);
        }
    }
}
#endif
