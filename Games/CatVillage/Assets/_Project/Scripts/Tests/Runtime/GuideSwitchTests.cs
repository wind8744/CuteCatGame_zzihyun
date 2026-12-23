using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 설정 창의 안내 스위치, 옛 저장에서 켜기, 돌아온 사람 (M10f S7). 전부 [정지] 다.
    /// 스위치는 실제 설정 창의 줄을 눌러 본다: 창이 열린 채 끄고 켜기, 글이 떠 있을 때 끄기, 꺼 둔 동안의 일이 켠 순간 몰려오지 않는 것.
    /// 저장은 여러 모양의 저장을 심어 왕복한다: 켜지 않으면 섹션이 없고, 켜도 다른 섹션은 그대로다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 있으면 화면 셋, 두 언어, 진동이 없는 기기의 설정 창을 PNG 로 남긴다.
    /// </summary>
    public sealed class GuideSwitchTests : SceneTestBase
    {
        private const string SectionId = "guide";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string VillageId = PlayModeTestHelpers.VillageRegionId;
        private const string PanelName = "UI_Settings";
        private const string WindowPath = PanelName + "/Content/Window/";
        private const string SwitchName = "Guide";
        private const string TitleButtonName = "TitleButton";
        private const string VibrationName = "Vibration";
        private const string CatnipId = "Catnip";
        private const string FirstThree = "\"harvest\",\"plant\",\"water\"";
        private const string OpeningIds = FirstThree + ",\"ship\",\"sleep\",\"waterAgain\",\"buySeeds\"";
        private const string MetIds = OpeningIds + ",\"greet\",\"seeBoard\"";
        private const string AllIds = MetIds + ",\"visitRanch\",\"tendAnimal\",\"farewell\"";
        private const string Habits = "\"walk\",\"press\"";
        private const int Morning = 600;
        private const int LaterDay = 8;
        private const int RichDay = 40;
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const long ThreeDaysAway = 3L * 24L * 60L * 60L;
        private const float Step = 0.25f;
        private const float Tick = 0.1f;
        private const float PixelTolerance = 1f;

        private static readonly Vector2Int s_farmSpot = new Vector2Int(8, 9);
        private static readonly Vector2Int s_villageSpot = new Vector2Int(6, 16);

        private readonly List<GuideHint> _hints = new List<GuideHint>();
        private readonly List<GuideNudge> _nudges = new List<GuideNudge>();
        private readonly List<string> _given = new List<string>();
        private EventBus _bus;
        private PhoneView _view;

        private static GuideController Guide => Object.FindAnyObjectByType<GuideController>();

        private static GuideLines Lines => Object.FindAnyObjectByType<GuideLines>();

        private static GuideGoalPlate Plate => Object.FindAnyObjectByType<GuideGoalPlate>();

        private static GuidePointer Pointer => Object.FindAnyObjectByType<GuidePointer>();

        private static GuideSettings Settings => PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();

        private static Transform Hud => GameObject.Find(HudCanvasName).transform;

        private static SettingToggle Switch => Hud.Find(WindowPath + SwitchName).GetComponent<SettingToggle>();

        [TearDown]
        public void StopListening()
        {
            if (_bus != null)
            {
                _bus.Unsubscribe<GuideHint>(_hints.Add);
                _bus.Unsubscribe<GuideNudge>(_nudges.Add);
                _bus.Unsubscribe<GuideLineGiven>(OnGiven);
                _bus = null;
            }

            _hints.Clear();
            _nudges.Clear();
            _given.Clear();
            _view?.End();
            _view = null;
        }

        // ------------------------------------------------------------------ 스위치

        [UnityTest]
        public IEnumerator Switch_InTheFirstDay_TurnsEverythingOffAtOnce_AndBackOn()
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, Habits, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            Pointer.Advance(Step);
            Assert.IsTrue(Pointer.IsShown, "전제: 상자를 가리킨다");

            // 창이 열린 채 끈다. 닫을 때까지 기다리지 않는다.
            yield return OpenSettings();
            Assert.IsTrue(Switch.IsOn, "켜진 저장인데 스위치가 꺼져 보인다");
            Press();
            Assert.IsFalse(Switch.IsOn);
            Assert.IsFalse(Guide.IsOn);
            Assert.IsFalse(Plate.IsVisible, "껐는데 목표 판이 남았다");
            yield return CloseSettings();
            Listen();
            yield return Wait(3);
            Pointer.Advance(Step);
            Guide.Help(Settings.HintIdleSeconds);
            Assert.IsFalse(Plate.IsVisible);
            Assert.IsFalse(Pointer.IsShown);
            Assert.IsTrue(Saver.SaveNow());
            Assert.AreEqual(GuideJson(false, FirstThree, Habits), Section(), "끈 것 말고 바뀐 것이 있다");

            // 이어해도 꺼져 있고 스위치도 그렇게 보인다.
            StopListening();
            yield return Relaunch(SceneNames.Game);
            yield return Wait(3);
            Assert.IsFalse(Plate.IsVisible);
            yield return OpenSettings();
            Assert.IsFalse(Switch.IsOn);

            // 켜면 창이 닫힌 뒤에 하던 목표부터다. 끝난 셋을 다시 시키지 않고 도장도 없다.
            Press();
            yield return Wait(3);
            Assert.IsFalse(Plate.IsVisible, "창 뒤에서 목표가 떴다");
            yield return CloseSettings();
            yield return WaitForGoal(GuideGoalKind.Ship);
            Assert.IsFalse(Plate.IsStamping);
            Pointer.Advance(Step);
            Assert.IsTrue(Pointer.IsShown);
        }

        [UnityTest]
        public IEnumerator Switch_WhileStamping_TakesTheStampDown()
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, Habits, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            RequestShip();
            yield return PlayModeTestHelpers.WaitUntil(() => Plate.IsStamping, "도장");
            Guide.SetOn(false);
            Assert.IsFalse(Plate.IsVisible);
            Assert.IsFalse(Plate.IsStamping);

            // 끄고 켜기를 한 프레임 안에 되풀이해도 끝은 하나다.
            Guide.SetOn(true);
            Guide.SetOn(false);
            Guide.SetOn(true);
            yield return WaitForGoal(GuideGoalKind.Sleep);
            Assert.IsFalse(Plate.IsStamping, "이미 이룬 목표에 도장이 다시 찍혔다");
        }

        [UnityTest]
        public IEnumerator Switch_WhileAHintIsUp_TakesItDown([Values(false, true)] bool isSolved)
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, Habits, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            Guide.Help(0f);
            for (float passed = 0f; passed < Settings.HintIdleSeconds; passed += Step)
            {
                Guide.Help(Step);
            }

            yield return PlayModeTestHelpers.WaitUntil(() => Notice.IsVisible, "늦은 힌트가 뜸");
            Assert.AreEqual(Text(TextKeys.NoticeGuideBox), Notice.Text);
            if (isSolved)
            {
                // 풀린 힌트는 거둬지지만 떠 있던 글은 제 시간까지 남는다.
                Services.Get<EventBus>().Publish(GuideHint.Withdrawn);
                Assert.IsTrue(Notice.IsVisible, "전제: 떠 있던 글은 남는다");
            }

            yield return OpenSettings();
            Press();
            Assert.IsFalse(Notice.IsVisible, "껐는데 힌트가 남았다");
            yield return CloseSettings();
            Notice.Advance(Step);
            Assert.IsFalse(Notice.IsVisible, "거둔 힌트가 돌아왔다");
        }

        [UnityTest]
        public IEnumerator Switch_WhileALineIsUp_TakesItDown_ButNotOtherNotices([Values(false, true)] bool isRead)
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, MetIds, Habits + ",\"map\",\"neighbor\",\"rain\"", 0);
            yield return OpenBoard();
            yield return CloseBoard();
            yield return PlayModeTestHelpers.WaitUntil(
                () =>
                {
                    Notice.Advance(Tick);
                    return Notice.IsVisible && Notice.Text == Text(TextKeys.GuideLine("board"));
                },
                "게시판의 한 줄");
            if (isRead)
            {
                Notice.Advance(PlayModeTestHelpers.FindLoadedAsset<GameSettings>().HintMinSeconds);
                Assert.IsTrue(Guide.HasSeenLine("board"), "전제: 읽었다");
                Assert.IsTrue(Notice.IsVisible, "전제: 읽은 뒤에도 조금 더 떠 있다");
            }

            Guide.SetOn(false);
            Assert.IsFalse(Notice.IsVisible, "껐는데 한 줄이 남았다");

            // 안내가 아닌 글은 그대로 둔다.
            Guide.SetOn(true);
            Services.Get<EventBus>().Publish(new InventoryFull());
            Guide.SetOn(false);
            Assert.IsTrue(Notice.IsVisible, "안내가 아닌 글까지 내렸다");
        }

        [UnityTest]
        public IEnumerator SwitchedBackOn_ForgetsLinesOnly_AndDoesNotCountWhatWasDoneMeanwhile()
        {
            yield return LoadGuide(VillageId, s_villageSpot, LaterDay, OpeningIds, Habits + ",\"kitchen\",\"moon\"", 0);
            yield return WaitForGoal(GuideGoalKind.Greet);
            Guide.SetOn(false);

            // 꺼 둔 동안 빈 누름 여럿과 밭일 여럿.
            SetPlayer("_refusedCount", Player.RefusedCount + Settings.HintRefusals * 2);
            for (int i = 0; i < Settings.RepeatPresses * 2; i++)
            {
                Services.Get<EventBus>().Publish(new FieldWorked(ActionKind.Water, Vector3.right * i));
            }

            yield return Wait(2);
            Listen();
            Guide.SetOn(true);
            Assert.IsFalse(Guide.HasSeenLine("kitchen"), "다시 보기인데 본 것이 남았다");
            Assert.IsTrue(Guide.HasSeenLine(GuideGoal.PressedLineId), "눌러 본 사람에게 버튼이 다시 튄다");
            Assert.IsTrue(Guide.HasSeenLine(GuideGoal.WalkedLineId), "걸어 본 사람에게 스틱이 다시 튄다");
            yield return WaitForGoal(GuideGoalKind.Greet);
            yield return Wait(3);
            Lines.Advance(Step);
            Guide.Help(Settings.NudgeSeconds);
            Assert.IsFalse(_hints.Exists(hint => hint.IsGiven), "꺼 둔 동안의 빈 누름으로 힌트가 나왔다");
            CollectionAssert.DoesNotContain(_given, "repeat", "꺼 둔 동안의 밭일로 한 줄이 나왔다");
            Assert.AreEqual(0, _nudges.Count);
        }

        // ------------------------------------------------------------------ 옛 저장

        [UnityTest]
        public IEnumerator OldSave_StaysAsItWas_AndStartsWhereItIsWhenTurnedOn([Values("first", "middle", "rich")] string save)
        {
            int day = save == "first" ? 1 : save == "middle" ? LaterDay : RichDay;
            GuideGoalKind expected = save == "first" ? GuideGoalKind.Plant : save == "middle" ? GuideGoalKind.SeeBoard : GuideGoalKind.Farewell;
            string[] sections = SectionsOf(save);
            yield return LoadWild(true, FarmId, s_farmSpot, day, Morning, null, sections);
            yield return Wait(3);
            Assert.IsFalse(Plate.IsVisible);
            Assert.IsTrue(Saver.SaveNow());
            Assert.IsNull(Section(), "켜지 않았는데 섹션이 생겼다");
            Dictionary<string, string> before = OtherSections(sections);

            yield return OpenSettings();
            Assert.IsFalse(Switch.IsOn);
            Press();
            yield return CloseSettings();
            yield return WaitForGoal(expected);
            Assert.IsTrue(Saver.SaveNow());
            string section = Section();
            StringAssert.StartsWith("{\"_isOn\":true", section);
            Assert.AreEqual(day > 1, section.Contains(OpeningIds), "처음 며칠의 목표");
            Assert.AreEqual(day > 1, Guide.HasSeenLine(GuideGoal.PressedLineId), "지내던 사람에게 누르는 법을 알린다");
            Assert.AreEqual(save != "first", Guide.HasSeenLine("neighbor"), "이미 인사한 사람");
            Assert.AreEqual(save == "rich", Guide.HasSeenLine("ranch"), "이미 돌본 사람");
            CollectionAssert.AreEqual(before, OtherSections(sections), "안내를 켰더니 다른 섹션이 바뀌었다");

            // 왕복: 다시 켠 게임이 같은 장부로 이어진다.
            yield return Relaunch(SceneNames.Game);
            yield return Wait(3);
            Assert.IsTrue(Guide.IsOn);
            Assert.AreEqual(expected == GuideGoalKind.Farewell ? GuideGoalKind.None : expected, Guide.Shown.Goal);
            Assert.IsTrue(Saver.SaveNow());
            Assert.AreEqual(section, Section(), "이어하기가 장부를 바꿨다");
        }

        [UnityTest]
        public IEnumerator BrokenSection_TurnedOnLater_IsTreatedAsAnOldSave([Values(false, true)] bool isRelaunched)
        {
            // 섹션이 깨져 꺼진 새 장부로 바뀌었다. 그 뒤에 켜도 첫날의 일과 이미 한 일을 다시 시키지 않는다.
            var sections = new List<string>(SectionsOf("rich")) { SectionId, GuideJson(true, "\"plant\",\"plant\"", string.Empty) };
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return LoadWild(true, FarmId, s_farmSpot, RichDay, Morning, null, sections.ToArray());
            yield return Wait(3);
            Assert.IsFalse(Guide.IsOn);
            Assert.IsTrue(Saver.SaveNow());
            StringAssert.StartsWith("{\"_isOn\":false", Section());
            if (isRelaunched)
            {
                yield return Relaunch(SceneNames.Game);
                yield return Wait(3);
            }

            yield return OpenSettings();
            Press();
            yield return CloseSettings();
            yield return WaitForGoal(GuideGoalKind.Farewell);
            Assert.IsTrue(Guide.HasSeenLine("ranch"));
            Assert.IsTrue(Guide.HasSeenLine("neighbor"));
            Assert.IsTrue(Saver.SaveNow());
            foreach (string id in OpeningIds.Split(','))
            {
                StringAssert.Contains(id, Section(), "처음 며칠의 목표를 다시 시킨다");
            }
        }

        [UnityTest]
        public IEnumerator ToTitleAndBack_KeepsTheSwitch_AndTheTitleWindowHasNone()
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, Habits, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            Guide.SetOn(false);
            Assert.IsTrue(Saver.SaveNow());
            yield return Relaunch(SceneNames.Title);
            Transform title = GameObject.Find("UI_TitleScreen").transform;
            Assert.IsNull(title.Find(WindowPath + SwitchName), "저장마다의 값이 타이틀의 창에 있다");
            yield return Relaunch(SceneNames.Game);
            yield return Wait(3);
            Assert.IsFalse(Guide.IsOn);
        }

        // ------------------------------------------------------------------ 돌아온 사람

        [UnityTest]
        public IEnumerator Away_ShowsTheGoalAndPointsAgain_ForPointerSeconds()
        {
            yield return LoadAway(MetIds);
            Assert.IsFalse(Pointer.IsShown, "정산이 떠 있는데 가리킨다");
            yield return DismissSummary();
            yield return PlayModeTestHelpers.WaitUntil(() => Plate.IsVisible, "지금의 목표");
            _view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            yield return _view.Settle(false);
            Pointer.Advance(Step);
            Pointer.Advance(Step);
            Capture("away-back");
            _view.End();
            _view = null;
            AssertPointsForPointerSeconds();

            // 앱을 켜 둔 채 비웠다 돌아온 때도 같다: 그때는 목표가 바뀌지 않았어도 다시 보인다.
            Assert.IsTrue(Cycle.SkipAhead(1, true));
            yield return WaitForAwaySummary();
            PlayModeTestHelpers.Click(SummaryPanel, PrimaryButtonName);
            float biggest = 1f;
            Transform icon = Hud.Find("GuideGoal/Plate/Icon");
            for (float waited = 0f; Cycle.IsBusy || waited < 1f; waited += Time.unscaledDeltaTime)
            {
                yield return null;
                biggest = Mathf.Max(biggest, icon.localScale.x);
            }

            Assert.Greater(biggest, 1.05f, "돌아왔는데 목표 판이 튀지 않는다");
            Assert.AreEqual(1f, icon.localScale.x, 0.001f);
            AssertPointsForPointerSeconds();
        }

        [UnityTest]
        public IEnumerator Away_GoalsAllDoneOrGuideOff_ShowsNothing([Values(false, true)] bool isOn)
        {
            yield return LoadAway(AllIds, isOn, SectionsOf("rich"));
            yield return DismissSummary();
            yield return Wait(3);
            Pointer.Advance(Step);
            Assert.AreEqual(isOn, Guide.IsOn);
            Assert.IsFalse(Plate.IsVisible);
            Assert.IsFalse(Pointer.IsShown);
        }

        // ------------------------------------------------------------------ 모양

        [UnityTest]
        public IEnumerator Window_SwitchHasItsOwnRoom([ValueSource(nameof(Screens))] Vector3Int screen, [Values("ko", "en")] string language)
        {
            yield return LoadGuide(FarmId, s_farmSpot, 1, FirstThree, Habits, 4);
            yield return WaitForGoal(GuideGoalKind.Ship);
            float minTap = PlayModeTestHelpers.MinTapCanvasSize(Hud.GetComponent<CanvasScaler>());
            _view = PhoneView.Begin(screen.x, screen.y);
            SelectLocale(language);
            yield return _view.Settle(screen.z == 1);
            foreach (bool vibrates in new[] { true, false })
            {
                UseHaptics(new RecordingHaptics(vibrates));
                yield return OpenSettings();
                yield return PlayModeTestHelpers.WaitForWindowTapGuards();
                Canvas.ForceUpdateCanvases();
                string where = language + (vibrates ? string.Empty : ", 진동 없음") + ", ";
                Rect hit = _view.HitRectOf(Hud.Find(WindowPath + SwitchName).GetComponent<Image>());
                float minPixels = minTap * _view.PixelsPerCanvasUnit() - PixelTolerance;
                Assert.GreaterOrEqual(hit.width, minPixels, where + "누르는 폭");
                Assert.GreaterOrEqual(hit.height, minPixels, where + "누르는 높이");
                foreach (string other in new[] { "HandButton0", "HandButton1", TitleButtonName, VibrationName, "SfxVolume/LessButton" })
                {
                    var image = Hud.Find(WindowPath + other).GetComponent<Image>();
                    if (image.gameObject.activeInHierarchy)
                    {
                        Assert.IsFalse(hit.Overlaps(_view.HitRectOf(image)), where + other + " 와 누르는 자리가 겹친다");
                    }
                }

                Rect divider = _view.RectOf((RectTransform)Hud.Find(WindowPath + "Divider"));
                Assert.IsFalse(divider.Overlaps(hit), where + "선이 스위치에 걸린다");
                Assert.IsFalse(divider.Overlaps(_view.RectOf((RectTransform)Hud.Find(WindowPath + TitleButtonName))), where + "선이 타이틀로에 걸린다");
                Capture("settings-" + (vibrates ? "a-" : "b-novibration-") + language + "-" + screen.x);
                if (!vibrates)
                {
                    Press();
                    yield return PlayModeTestHelpers.WaitForRealSeconds(0.5f);
                    Capture("settings-c-off-" + language + "-" + screen.x);
                }

                yield return CloseSettings();
            }
        }

        public static IEnumerable<Vector3Int> Screens()
        {
            return GuideHudTests.Screens();
        }

        // ------------------------------------------------------------------ 도우미

        private static string[] SectionsOf(string save)
        {
            switch (save)
            {
                case "first":
                    return new[] { "economy", PlayModeTestHelpers.EconomyJson(0) };
                case "middle":
                    return new[]
                    {
                        "economy", PlayModeTestHelpers.EconomyJson(120),
                        "residents", PlayModeTestHelpers.ResidentsJson(PlayModeTestHelpers.ResidentJson("Mochi", 20, LaterDay - 1, 0)),
                        "farm", PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmId, 5, 11, CatnipId, 1, 0)),
                    };
                default:
                    return new[]
                    {
                        "economy", PlayModeTestHelpers.EconomyJson(5000),
                        "quest", PlayModeTestHelpers.CompletedQuestJson(9),
                        "ranch", PlayModeTestHelpers.RanchJson(PlayModeTestHelpers.RanchAnimalJson(RichDay - 1, 0, 0)),
                        "residents", PlayModeTestHelpers.ResidentsJson(PlayModeTestHelpers.ResidentJson("Mochi", 250, RichDay - 1, RichDay - 2)),
                        "cooking", PlayModeTestHelpers.CookingJson(RichDay - 3),
                    };
            }
        }

        // 심은 섹션들과, 게임이 늘 쓰는 가방과 자리.
        private Dictionary<string, string> OtherSections(string[] sections)
        {
            var read = new Dictionary<string, string>();
            foreach (string id in new[] { "inventory", "world" })
            {
                read[id] = PlayModeTestHelpers.ReadSection(SaveDirectory, id);
            }

            for (int i = 0; i < sections.Length; i += 2)
            {
                read[sections[i]] = PlayModeTestHelpers.ReadSection(SaveDirectory, sections[i]);
                Assert.IsNotNull(read[sections[i]], sections[i]);
            }

            return read;
        }

        private IEnumerator LoadGuide(string regionId, Vector2Int cell, int day, string goalIds, string lineIds, int catnip)
        {
            string bag = catnip > 0 ? PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipId, catnip)) : null;
            yield return LoadWild(
                true, regionId, cell, day, Morning, bag, "economy", PlayModeTestHelpers.EconomyJson(0), SectionId, GuideJson(true, goalIds, lineIds));
        }

        // 그 저장으로 앱을 꺼 두었다가 사흘 뒤에 켜, 그동안 화면이 뜬 때까지.
        private IEnumerator LoadAway(string goalIds, bool isOn = true, params string[] extra)
        {
            FreezeTime();
            var sections = new List<string>(extra)
            {
                "clock", PlayModeTestHelpers.ClockJson(RichDay, Morning),
                "world", PlayModeTestHelpers.WorldJson(FarmId, s_farmSpot.x, s_farmSpot.y),
                SectionId, GuideJson(isOn, goalIds, Habits),
            };
            PlayModeTestHelpers.WriteSave(SaveDirectory, Now, sections.ToArray());
            Now += ThreeDaysAway;
            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();
        }

        private static void AssertPointsForPointerSeconds()
        {
            GuidePointer pointer = Pointer;
            pointer.Advance(Step);
            Assert.IsTrue(Plate.IsVisible);
            Assert.IsFalse(Settings.IsSteady(Plate.Goal), "전제: 늘 가리키는 목표가 아니다");
            Assert.IsTrue(pointer.IsShown, "돌아왔는데 가리키지 않는다");
            for (float passed = 0f; passed < Settings.PointerSeconds * 0.8f; passed += Step)
            {
                pointer.Advance(Step);
            }

            Assert.IsTrue(pointer.IsShown, "너무 일찍 사라졌다");
            for (float passed = 0f; passed < Settings.PointerSeconds * 0.5f; passed += Step)
            {
                pointer.Advance(Step);
            }

            Assert.IsFalse(pointer.IsShown, "계속 가리킨다");
        }

        private IEnumerator OpenSettings()
        {
            Services.Get<EventBus>().Publish(new SettingsRequested());
            Assert.IsTrue(Hud.Find(PanelName).GetComponent<SettingsPanel>().IsOpen, "설정 창이 열리지 않았다");
            yield return null;
        }

        private static void Press()
        {
            Hud.Find(WindowPath + SwitchName).GetComponent<Button>().onClick.Invoke();
        }

        private IEnumerator CloseSettings()
        {
            PlayModeTestHelpers.Click(Hud.Find(PanelName), CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 설정 흐름이 끝남");
        }

        private void Listen()
        {
            _bus = Services.Get<EventBus>();
            _bus.Subscribe<GuideHint>(_hints.Add);
            _bus.Subscribe<GuideNudge>(_nudges.Add);
            _bus.Subscribe<GuideLineGiven>(OnGiven);
        }

        private void OnGiven(GuideLineGiven message)
        {
            _given.Add(message.Id);
        }

        private void SetPlayer(string field, int value)
        {
            FieldInfo info = typeof(PlayerController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, "PlayerController 에 없다: " + field);
            info.SetValue(Player, value);
        }

        private static IEnumerator WaitForGoal(GuideGoalKind goal)
        {
            yield return PlayModeTestHelpers.WaitUntil(() => Guide.Shown.Goal == goal && Plate.Goal == goal, "목표: " + goal);
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
        }

        private static string Text(string key)
        {
            return GameText.Get(GameText.CurrentTable(), key);
        }

        private string Section()
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, SectionId);
        }

        private static string GuideJson(bool isOn, string goalIds, string lineIds)
        {
            return "{\"_isOn\":" + (isOn ? "true" : "false") + ",\"_goalIds\":[" + goalIds + "],\"_lineIds\":[" + lineIds + "]}";
        }

        private void Capture(string name)
        {
            string folder = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                _view.Save(Path.Combine(folder, "m10f-s7-" + name + ".png"));
            }
        }
    }
}
