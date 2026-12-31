#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.Core;
using CatGames.Core.Scenes;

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
            yield return Press("LooksButton");
            foreach (string choice in new[] { "Fur2", "ChalkColour1", "Cloth3" }) yield return Press(choice);
            Look("10_Looks_Earned");
        }

        private IEnumerator OpenTitle(Vector2Int size)
        {
            yield return OpenScene(SceneNames.Title);
            yield return TakePhone(size.x, size.y);
        }
    }
}
#endif
