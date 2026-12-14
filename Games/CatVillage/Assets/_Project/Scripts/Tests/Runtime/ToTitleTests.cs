using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Save;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 설정 창의 타이틀로 (M10d R4): 확인 예면 저장한 뒤 Title 로 가고, 이어하기로 같은 날·시각·자리·재화에서 다시 시작한다. 아니오면 설정 창에 남는다.
    /// Title 을 지나 Game 을 다시 열어도 버스의 구독과 저장의 주인이 두 번 남지 않고, 조작 잠금이 풀려 있다 (도메인 리로드 없음).
    /// 저장은 이 테스트의 임시 폴더다 (SceneTestBase).
    /// </summary>
    public sealed class ToTitleTests : SceneTestBase
    {
        private const string PanelName = "UI_Settings";
        private const string TitleButtonName = "TitleButton";
        private const string TitleConfirmName = "UI_TitleConfirm";
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string ContinueButtonName = "ContinueButton";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string EconomySectionId = "economy";
        private const int SeededCoins = 345;
        private const int MinutesLater = 30;
        private const int PressFrames = 2;

        // 같은 주인이 두 번 남으면 SaveSystem 과 EventBus 가 내는 경고.
        private static readonly string[] s_duplicateWarnings = { "DuplicateSubscribe", "ReplacedSaveable", "AlreadyRegistered" };

        private readonly Vector2Int _villageStand = new Vector2Int(7, 2);
        private readonly List<string> _duplicateLogs = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _duplicateLogs.Clear();
            Application.logMessageReceived += OnLogMessageReceived;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogMessageReceived;
        }

        [UnityTest]
        public IEnumerator TitleButton_Yes_SavesThenLoadsTitleAndContinueResumes()
        {
            yield return LoadSeeded();
            int expectedMinute = SeededMinute + MinutesLater;
            Cycle.SetTime(SeededDay, expectedMinute);
            string before = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            var subscriptions = new HandlerCounts(Services.Get<EventBus>());

            yield return OpenSettings();
            ModalPanel confirm = TitleConfirm();
            PlayModeTestHelpers.Click(Panel(), TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            Assert.AreEqual("Save and go to the title?", confirm.BodyText);
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);

            // 저장 파일이 새로 쓰였고 바뀐 시각이 실렸다. 자리와 재화도 그대로 실렸다.
            Assert.AreNotEqual(before, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "타이틀로 가는데 저장 파일이 그대로다");
            Assert.AreEqual(PlayModeTestHelpers.ClockJson(SeededDay, expectedMinute), PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.VillageRegionId, _villageStand.x, _villageStand.y),
                PlayModeTestHelpers.ReadSection(SaveDirectory, WorldSectionId));
            StringAssert.Contains("\"_coins\":" + SeededCoins, PlayModeTestHelpers.ReadSection(SaveDirectory, EconomySectionId));

            // Title 에는 Game 의 것이 남지 않는다: 저장의 주인이 없고, Game 의 흐름을 여는 요청을 듣는 이가 없다.
            Assert.AreEqual(0, SaveableCount(Services.Get<SaveSystem>()), "Title 에 Game 의 저장 주인이 남았다");
            Assert.AreEqual(0, HandlerCounts.Count<SettingsRequested>(Services.Get<EventBus>()), "Title 에 Game 의 구독이 남았다");

            Transform title = GameObject.Find(TitleCanvasName).transform;
            Assert.IsTrue(title.Find(ContinueButtonName).gameObject.activeSelf, "저장이 있는데 이어하기가 없다");
            PlayModeTestHelpers.Click(title, ContinueButtonName);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Game);
            yield return BindGame();

            AssertClock(SeededDay, expectedMinute);
            Assert.AreEqual(PlayModeTestHelpers.VillageRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(_villageStand, PlayerCell);
            Assert.AreEqual(SeededCoins, Economy.Coins);

            // 다시 연 Game 은 처음 연 Game 과 같은 수만큼 구독하고, 흐름과 조작 잠금이 풀려 있다.
            subscriptions.AssertSame(Services.Get<EventBus>());
            Assert.IsFalse(Cycle.IsBusy, "다시 연 Game 이 흐름 중이다");
            Assert.IsTrue(Player.enabled, "다시 연 Game 의 플레이어가 꺼져 있다");
            Assert.IsFalse(Object.FindAnyObjectByType<FloatingStick>().IsLocked, "다시 연 Game 의 조이스틱이 잠겨 있다");
            Assert.IsFalse(Object.FindAnyObjectByType<ActionPadButton>().IsLocked, "다시 연 Game 의 동작 버튼이 잠겨 있다");
            CollectionAssert.IsEmpty(_duplicateLogs, "같은 주인이 두 번 등록됐다");
        }

        [UnityTest]
        public IEnumerator TitleButton_No_StaysInSettingsAndDoesNotSave()
        {
            yield return LoadSeeded();
            Cycle.SetTime(SeededDay, SeededMinute + MinutesLater);
            string before = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));

            yield return OpenSettings();
            ModalPanel confirm = TitleConfirm();
            PlayModeTestHelpers.Click(Panel(), TitleButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "타이틀로 확인 창이 뜸");
            PlayModeTestHelpers.Click(confirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "아니오로 확인 창이 닫힘");
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.3f);

            Assert.AreEqual(SceneNames.Game, SceneManager.GetActiveScene().name, "아니오인데 씬이 바뀌었다");
            Assert.IsTrue(Panel().IsOpen, "아니오인데 설정 창이 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "설정 창이 떠 있는데 흐름이 풀렸다");
            Assert.AreEqual(before, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "아니오인데 저장했다");

            PlayModeTestHelpers.Click(Panel(), CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 로 설정 흐름이 끝남");
            Assert.IsTrue(Player.enabled, "설정을 닫았는데 플레이어가 꺼져 있다");
            AssertClock(SeededDay, SeededMinute + MinutesLater);
        }

        [UnityTest]
        public IEnumerator Keys_EscEnterEscEnterEnter_ReachesTitle()
        {
            // Esc 로 설정을 열고, 엔터로 타이틀로를 묻고, Esc 로 아니오(설정으로 돌아옴), 다시 엔터·엔터로 Title.
            yield return LoadSeeded();
            ModalPanel confirm = TitleConfirm();

            yield return PressKey(Key.Escape);
            Assert.IsTrue(Panel().IsOpen, "Esc 로 설정이 열리지 않았다");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Enter);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "엔터로 타이틀로 확인 창이 뜸");

            yield return WaitForKeyGuard();
            yield return PressKey(Key.Escape);
            yield return PlayModeTestHelpers.WaitUntil(() => !confirm.IsOpen, "Esc 로 확인 창이 닫힘");
            Assert.IsTrue(Panel().IsOpen, "확인 창의 Esc 로 설정 창까지 닫혔다");

            yield return WaitForKeyGuard();
            yield return PressKey(Key.Enter);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "다시 엔터로 확인 창이 뜸");
            yield return WaitForKeyGuard();
            yield return PressKey(Key.Enter);
            yield return PlayModeTestHelpers.WaitForActiveScene(SceneNames.Title);
        }

        private IEnumerator LoadSeeded()
        {
            FreezeTime();
            WriteSeededSave(PlayModeTestHelpers.VillageRegionId, _villageStand, null, null, PlayModeTestHelpers.EconomyJson(SeededCoins));
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(_villageStand, PlayerCell, "전제: 심은 자리에서 시작한다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "전제: 심은 재화로 시작한다");
        }

        private IEnumerator OpenSettings()
        {
            Services.Get<EventBus>().Publish(new SettingsRequested());
            Assert.IsTrue(Panel().IsOpen, "설정 창이 열리지 않았다");
            yield return null;
        }

        private static SettingsPanel Panel()
        {
            GameObject panel = GameObject.Find(HudCanvasName + "/" + PanelName);
            Assert.IsNotNull(panel, "HUD 에 설정 창이 없다");
            return panel.GetComponent<SettingsPanel>();
        }

        private static ModalPanel TitleConfirm()
        {
            return PlayModeTestHelpers.FindPanel(HudCanvasName, TitleConfirmName);
        }

        private static IEnumerator WaitForKeyGuard()
        {
            HudKeys keys = Object.FindAnyObjectByType<HudKeys>();
            Assert.IsNotNull(keys, "HUD 에 HudKeys 가 없다");
            yield return PlayModeTestHelpers.WaitUntil(() => keys.IsWindowArmed, "떠 있는 창이 키를 받음");
        }

        // 가상 키보드에서 그 키를 눌렀다 뗀다.
        private IEnumerator PressKey(Key key)
        {
            HoldKeys(key);
            for (int i = 0; i < PressFrames; i++)
            {
                yield return null;
            }

            HoldKeys();
            yield return null;
        }

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            for (int i = 0; i < s_duplicateWarnings.Length; i++)
            {
                if (condition.Contains(s_duplicateWarnings[i]))
                {
                    _duplicateLogs.Add(condition);
                }
            }
        }

        // 등록된 저장 주인의 수. 공개 API 가 없어 private 필드를 읽는다 (시험 전용).
        private static int SaveableCount(SaveSystem saves)
        {
            FieldInfo field = typeof(SaveSystem).GetField("_saveables", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "SaveSystem 에 _saveables 가 없다 (시험이 낡았다)");
            return ((System.Collections.ICollection)field.GetValue(saves)).Count;
        }

        // 버스의 이벤트 종류마다 살아 있는 구독의 수. 공개 API 가 없어 private 필드를 읽는다 (시험 전용).
        private sealed class HandlerCounts
        {
            private readonly Dictionary<Type, int> _counts = new Dictionary<Type, int>();

            public HandlerCounts(EventBus bus)
            {
                foreach (KeyValuePair<Type, object> channel in Channels(bus))
                {
                    _counts[channel.Key] = Live(channel.Value);
                }
            }

            public static int Count<TEvent>(EventBus bus) where TEvent : struct
            {
                return Channels(bus).TryGetValue(typeof(TEvent), out object channel) ? Live(channel) : 0;
            }

            public void AssertSame(EventBus bus)
            {
                Dictionary<Type, object> channels = Channels(bus);
                foreach (KeyValuePair<Type, int> expected in _counts)
                {
                    int actual = channels.TryGetValue(expected.Key, out object channel) ? Live(channel) : 0;
                    Assert.AreEqual(expected.Value, actual, "다시 연 Game 의 구독 수가 다르다: " + expected.Key.Name);
                }
            }

            private static Dictionary<Type, object> Channels(EventBus bus)
            {
                FieldInfo field = typeof(EventBus).GetField("_channels", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field, "EventBus 에 _channels 가 없다 (시험이 낡았다)");
                return (Dictionary<Type, object>)field.GetValue(bus);
            }

            private static int Live(object channel)
            {
                FieldInfo field = channel.GetType().GetField("_handlers", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field, "버스의 채널에 _handlers 가 없다 (시험이 낡았다)");
                int live = 0;
                foreach (object handler in (IList)field.GetValue(channel))
                {
                    if (handler != null)
                    {
                        live++;
                    }
                }

                return live;
            }
        }
    }
}
