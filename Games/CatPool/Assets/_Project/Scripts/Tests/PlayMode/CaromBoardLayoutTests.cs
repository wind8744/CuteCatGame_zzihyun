#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.Core;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>옆 당구대의 들어가는 길, 구슬판, 둘이서의 화면마다 글이 잘리지 않고, 단추가 안전 영역 안에서 손가락만 하고, 서로 덮지 않는다: 여섯 화면비 × 두 언어 (M2 §8 S4).</summary>
    public sealed class CaromBoardLayoutTests : CaromTestBase
    {
        private static CaromBook Book => Services.Get<CaromBook>();

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Board_InEveryState_FitsAndNothingCoversAnother(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            Begin("S4_", size, language);
            FreshStart(language);
            yield return OpenBoard(size.x, size.y);
            Look("01_Beads_First");
            yield return Press("Bead11");
            Look("02_Beads_Closed");
            yield return Press("GameThree");
            for (int i = 0; i < CaromRival.Steps; i++)
            {
                yield return Press("Bead" + i + "0");
                Look("03_Beads_Three" + i);
            }

            // 구슬을 여럿 얻고 하던 판이 있고, 저장을 못 했다
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three })
            {
                Book.Teach(game);
                GiveBeads(game, 0, 1, 2, 3, 4, 6);
            }

            Opener.Open(1, CaromGame.Three, 2, 5, CaromPlay.Me);
            yield return PlayRound(null, () => Round.Match.ShotCount > 1 && Round.Stage == CaromStage.Aim, 0);
            Services.Get<SessionNotes>().IsMatchLost = true;
            yield return Press("MenuButton");
            Look("04_Beads_Going");
            yield return Press("Bead00");
            Look("05_Beads_Step0");
            yield return Press("Bead02");
            yield return Press("PlayButton");
            Look("06_Beads_Fold");

            yield return OpenOnPhone(SceneNames.Title, size.x, size.y);
            Look("07_Title_Going");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Duo_AtEveryMoment_FitsAndReads(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            Begin("S4_", size, language);
            FreshStart(language);
            yield return OpenBoard(size.x, size.y);
            yield return Press("DuoButton");
            Look("10_Duo_Four");
            yield return Press("GameThree");
            yield return Press("Cushions1");
            for (int i = 0; i < 3; i++) yield return Press("Side1MoreButton");
            Look("11_Duo_Three");

            Opener.OpenDuo(new CaromDeal(CaromGame.Four, 2, 2, 2), 11, CaromPlay.Me);
            foreach (int side in new[] { CaromPlay.Me, CaromPlay.Rival })
            {
                yield return PlayRound(null, () => Round.Stage == CaromStage.Pass && Round.Match.Shooter == side, 0);
                yield return Wait(0.6f);
                Look("12_Duo_Pass" + side);
                yield return TakeThePhoneHere();
                CaromShot shot = MyMind().ChooseShot(Round.Match).Shot;
                Snap(shot);
                yield return Wait(0.2f);
                Look("13_Duo_Aim" + side);
                yield return PlayRound(null, () => Round.Stage == CaromStage.Seat && Round.Match.Shooter == side, 0);
                yield return Wait(0.3f);
                Look("14_Duo_Seat" + side);
                int free = SeatThatHolds();
                yield return Touch(TouchPhase.Began, Carom.Hand.SeatPixel(free));
                yield return Wait(0.3f);
                Look("15_Duo_Held" + side);
                yield return Touch(TouchPhase.Ended, Carom.Hand.SeatPixel(free));
            }

            yield return PlayRound(null, () => false);
            yield return WaitForResult();
            Look("16_Duo_Result");

            // 삼구를 둘이서: 둘째 편이 겨누고, 구르고, 모자란 쿠션
            Opener.OpenDuo(new CaromDeal(CaromGame.Three, 6, 6, 3), 11, CaromPlay.Rival);
            yield return PlayRound(null, () => Round.Stage == CaromStage.Aim, 0);
            yield return PlayExactly(FindShot((one, outcome) => outcome.Miss == CaromMiss.FewCushions && !IsSoft(one, outcome), "모자란 쿠션"));
            Look("17_Duo_ThreeAim");
            Carom.Shoot(FindShot((one, outcome) => outcome.Miss == CaromMiss.FewCushions && !IsSoft(one, outcome), "모자란 쿠션").Power);
            yield return WaitUntil(() => Round.Stage == CaromStage.Hush, "멎기");
            yield return null;
            Look("18_Duo_ThreeShort");
            yield return PlayRound(null, () => Round.Match.ShotCount > 1 && Round.Stage == CaromStage.Aim, 0);
            yield return Press("MenuButton");
            yield return Press("DuoButton");
            yield return Press("Side0LessButton");
            yield return Press("DuoPlayButton");
            Look("19_Duo_Fold");

            // 둘이서 치다 꺼진 뒤의 타이틀. 삼구의 이름이 더 길다.
            Opener.OpenDuo(new CaromDeal(CaromGame.Three, 6, 6, 3), 11, CaromPlay.Rival);
            yield return PlayRound(null, () => Round.Stage == CaromStage.Aim, 0);
            yield return OpenOnPhone(SceneNames.Title, size.x, size.y);
            Assert.AreEqual(string.Format(TextOf(GameText.CaromDuoGoing), TextOf(GameText.NameOf(CaromGame.Three)), 0, 0), LabelOf("CaromLine"));
            Look("24_Title_Duo");
        }

        /// <summary>결과: 첫 구슬이 나는 가운데와 꿰인 뒤, 마지막 구슬, 진 판.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Result_WithTheBeads_FitsAndReads(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            Begin("S4_", size, language);
            FreshStart(language);
            yield return OpenBoard(size.x, size.y);
            yield return PlayToResult(new CaromCell(CaromGame.Four, 0, 0), true);
            yield return Wait(0.55f);
            Assert.IsTrue(Object.FindAnyObjectByType<WonBeads>().IsFlying, "전제");
            Save("20_Result_Flying");
            yield return WaitUntil(() => !Object.FindAnyObjectByType<WonBeads>().IsFlying, "구슬이 꿰인다");
            yield return null;
            Look("21_Result_Won");
            yield return PlayToResult(new CaromCell(CaromGame.Four, 0, 1), false);
            Look("22_Result_Lost");
            GiveBeads(CaromGame.Four, 0, 1, 2, 3, 4, 5, 6, 7);
            yield return PlayToResult(new CaromCell(CaromGame.Four, 2, 2), true);
            yield return Wait(1.2f);
            Assert.IsNull(GameObject.Find("NextBeadButton"), "더 얻을 구슬이 없다");
            Look("23_Result_Last");
            yield return Press("BeadsButton");
            Look("24_Beads_All");
        }
    }
}
#endif
