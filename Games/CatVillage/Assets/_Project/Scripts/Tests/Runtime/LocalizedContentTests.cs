using System.Collections;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 컨트롤러가 대사·이름·정산 줄의 글자를 표에서 꺼내 패널에 넘기는지 Game 씬에서 본다. 영어 글자는 리터럴로 단언한다 (표가 틀려도 통과하지 않게).
    /// 표에서 온 것임은 같은 키의 표 값과 견주어 본다.
    /// </summary>
    public sealed class LocalizedContentTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";

        // 대사 (SO_Resident_Mochi 의 값과 같다). 첫날 첫 단계의 대사는 목록의 0번이다.
        private const string MochiFirstLine = "Mmm... is it snack time yet?";
        private const string MochiFirstBody = MochiFirstLine + "\nFriendship 0 / 5";
        private const int MochiFirstLineIndex = 0;

        // 출하한 Pudding 둘의 정산 줄. 값은 Pudding 의 값 둘이다.
        private const int PuddingCount = 2;
        private const string ShippedLine = "Shipped: 2";
        private const string EarnedLine = "Earned: 330";

        // Farm 의 출하 상자 아래 칸.
        private readonly Vector2Int _besideBin = new Vector2Int(18, 2);

        [UnityTest]
        public IEnumerator Dialogue_OnTalk_ShowsTableLineAndName()
        {
            yield return LoadGameFrozen();

            RequestTalk(MochiId);

            StringTable table = GameText.CurrentTable();
            Assert.AreEqual(MochiId, DialoguePanel.TitleText);
            Assert.AreEqual(GameText.Get(table, TextKeys.CatName(MochiId)), DialoguePanel.TitleText, "제목이 표의 이름이 아니다");
            Assert.AreEqual(MochiFirstBody, DialoguePanel.BodyText);
            StringAssert.StartsWith(
                GameText.Get(table, TextKeys.Dialogue(MochiId, MochiFirstLineIndex)), DialoguePanel.BodyText, "본문이 표의 대사로 시작하지 않는다");

            yield return CloseDialogue();
        }

        [UnityTest]
        public IEnumerator Summary_AfterSleep_UsesTableLabels()
        {
            yield return LoadWild(
                true,
                FarmRegionId,
                _besideBin,
                SeededDay,
                SeededMinute,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, PuddingCount)));
            RequestShip();

            yield return SleepToSummary();

            string body = SummaryPanel.BodyText;
            StringTable table = GameText.CurrentTable();
            StringAssert.Contains(ShippedLine, body, "출하 줄이 없다: " + body);
            StringAssert.Contains(EarnedLine, body, "수입 줄이 없다: " + body);
            StringAssert.Contains(GameText.Get(table, TextKeys.SummaryLineShipped) + ": ", body, "출하 줄의 라벨이 표의 글자가 아니다");
            StringAssert.Contains(GameText.Get(table, TextKeys.SummaryLineEarned) + ": ", body, "수입 줄의 라벨이 표의 글자가 아니다");

            yield return DismissSummary();
        }
    }
}
