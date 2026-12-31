#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.Core;
using CatGames.Core.Scenes;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>S7 의 화면마다 글이 잘리지 않고, 단추가 안전 영역 안에서 손가락만 하고, 글과 단추가 서로 덮지 않는다: 여섯 화면비 × 두 언어.</summary>
    public sealed class TitleLayoutTests : LayoutTestBase
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryScreen_FitsAndNothingCoversAnother(
            [ValueSource(typeof(PhoneScreen), nameof(PhoneScreen.Sizes))] Vector2Int size, [Values(SystemLanguage.Korean, SystemLanguage.English)] SystemLanguage language)
        {
            Begin("S7_", size, language);
            FreshStart(language);
            yield return OpenTitle(size);
            Look("01_Title_First");
            AgreeThatTheLogoFits();

            // 창밖의 나머지 하늘: 밤과 비 (새벽은 엔딩 뒤의 것으로 본다)
            foreach ((int hour, string sky) in new[] { (12, "Night"), (2, "Rain") })
            {
                PassTheFirstRun();
                WinUntil(hour);
                yield return OpenTitle(size);
                Look("01_Title_" + sky);
            }

            FreshStart(language);
            yield return OpenTitle(size);
            yield return Press("LooksButton");
            Look("02_Looks_First");
            foreach (string locked in new[] { "ChalkColour1", "Cloth1" }) yield return Press(locked);
            Look("03_Looks_ByHour");
            foreach (string locked in new[] { "ChalkColour4", "Cloth3" }) yield return Press(locked);
            Look("04_Looks_ByShots");
            yield return Press("LooksBackButton");
            yield return Press("SettingsButton");
            Look("05_Settings");
            foreach (string row in new[] { "VibrationRow", "CalmRow", "LeftHandRow", "FineAimRow", "AlwaysFastRow", "EffectsLessButton" }) yield return Press(row);
            GameObject.Find("SettingsBox").transform.Find("Unsaved").gameObject.SetActive(true);
            yield return null;
            Look("06_Settings_Changed");
            yield return Press("CreditsButton");
            Look("07_Credits");
            yield return Press("NextPageButton");

            // 전문은 창 안에서 밀어 읽는 글이라 넘치는 것이 맞다
            Save("08_License");

            // 하던 판, 알림, 엔딩 뒤
            FreshStart(language);
            PassTheFirstRun();
            for (int i = 1; i <= OneShotBook.ProblemCount; i++) Services.Get<OneShotBook>().Solve(i);
            WinUntil(NightHours.None);
            Services.Get<NightBook>().SeeEnding();
            yield return OpenMatch(12, 5, size.x, size.y);
            yield return PlayOn(new List<ulong>(), () => Play.Match.ShotCount >= 2 && Play.Stage == PlayStage.Aim);
            Services.Get<SessionNotes>().IsMatchLost = true;
            yield return OpenTitle(size);
            Look("09_Title_Going");
            AgreeThatTheLogoFits();
            yield return Press("LooksButton");
            foreach (string choice in new[] { "Fur2", "ChalkColour1", "Cloth3" }) yield return Press(choice);
            Look("10_Looks_Earned");
        }

        // 로고의 그림은 글이 아니라 Look 이 못 본다: 안전 영역 안에 있고 단추에 닿지 않는다
        private void AgreeThatTheLogoFits()
        {
            Rect logo = RectOf(GameObject.Find("Logo").transform);
            Assert.IsTrue(Contains(Phone.SafeArea, logo), "로고가 잘린다");
            Assert.Greater(logo.width / Phone.PixelsPerPoint, 260f, "로고가 작다");
            foreach (Button button in Object.FindObjectsByType<Button>()) Assert.IsFalse(logo.Overlaps(RectOf(button.transform)), button.name + " 이 로고를 덮는다");
        }

        private IEnumerator OpenTitle(Vector2Int size)
        {
            yield return OpenScene(SceneNames.Title);
            yield return TakePhone(size.x, size.y);
        }
    }
}
#endif
