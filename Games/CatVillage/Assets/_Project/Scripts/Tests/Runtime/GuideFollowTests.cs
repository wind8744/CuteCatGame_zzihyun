using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 안내만 보는 자동 주행 (M10f S5, §2.1 의 1): 이 게임을 처음 켠 사람이 화면에 나오는 것만 보고 첫 재화까지 간다.
    /// 보는 것: 목표 판이 떠 있는지, 가리킴의 자리와 꼬리의 방향 (화면 안이면 그것이 가리키는 것), 동작 버튼의 그림과 딱지, 펼친 가방에서 또렷한 칸, 뜬 창의 으뜸 버튼, 재화의 글자.
    /// 하는 것: 화면 조이스틱을 끌고 버튼과 칸을 누른다. 화면에 보이는 걸을 수 있는 칸으로만 걷는다. 목표의 종류에 따라 갈리는 코드는 없다: 갈리면 시험이 게임을 아는 것이다.
    /// 규칙은 셋이다. 가리킴이 있으면 그리로 걷고, 가리킴이 없고 버튼이 켜져 있으면 누르고, 고를 칸이 또렷하면 그 칸을 누른다.
    /// 배속은 걸음을 거칠게 해 결과를 바꾸므로 쓰지 않는다. 대신 한 프레임이 늘 30분의 1초인 게임을 컴퓨터가 그릴 수 있는 만큼 빨리 그린다.
    /// 축사까지의 주행 (S6) 은 며칠을 가므로 사람의 상식을 넷 더한다: 버튼이 안내가 시킨 일일 때만 누른다, 가게에서는 목표 판에 적힌 씨앗을 적힌 수만큼 산다,
    /// 낚싯대를 들라는 말과 손에 든 것을 선물한다는 말을 한 번 읽었으면 기억한다 (말을 걸었는데 목표가 그대로면 읽을 말을 기다린다), 눈에 보이는 곳으로 걷던 중이면 가리킴이 옅어져도 마저 간다. 지도는 쓰지 않고 날은 침대에서 넘긴다.
    /// 안내의 시계 (가리킴이 보이는 시간, 늦은 힌트, 도장) 도 게임의 시간으로 흘린다. 그래서 가리킴이 너무 일찍 사라지면 여기서도 막힌다.
    /// CATVILLAGE_MEASURE_DIR 이 있으면 배속 없이 한 번 달려 first-session.csv 에 시간과 누름을 덧붙인다 (FirstSessionTests 와 같은 파일).
    /// </summary>
    public sealed class GuideFollowTests : SceneTestBase
    {
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const string TitleCanvasName = "UI_TitleScreen";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const string CatnipItemId = "Catnip";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string NoCoinsText = "0";
        private const string DiscPath = "GuidePointer/Disc";
        private const string TailName = "Tail";
        private const string MeasureDirectoryVariable = "CATVILLAGE_MEASURE_DIR";
        private const string MeasureFileName = "first-session.csv";
        private const string RanchFileName = "guide-ranch.txt";
        private const int MeasureTimeoutMilliseconds = 300000;

        // 축사까지의 주행: 실제 시간의 한도, 넘으면 멈추는 날, 안내를 따른 사람이 축사를 고쳐야 하는 날, 가게를 한 번 열어 누르는 한도.
        private const float LongRunSeconds = 150f;
        private const int MaxRanchDays = 12;
        private const int RanchDay = 8;
        private const float EndSeconds = 60f;

        // 첫날에 당근부터 심은 주행이 멈추는 날. 고침 3 앞에서는 닷새째에 씨앗 값까지 게시판에 냈다.
        private const int CarrotRunDays = 6;
        private const int MaxShopPresses = 14;

        // 판의 그림과 버튼의 그림이 이만큼은 같아야 "그림을 보고 찾는다" 가 참이다.
        private const float MinPictureMatch = 0.8f;

        // 캣닙이 다 자라는 날수.
        private const int CatnipDays = 2;

        // 24:00 까지 몇 초 남지 않은 때 (게임의 분).
        private const int AlmostMidnight = 1436;

        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const int StickFinger = 1;
        private const int PressFinger = 2;

        // 한 번의 주행에 주는 실제 시간 (초). 넘으면 안내가 사람을 어딘가에 세워 둔 것이다.
        private const float RunSeconds = 25f;
        private const float MeasureRunSeconds = 150f;

        // 빨리 그릴 때 한 프레임이 나아가는 시간. 느린 폰의 30 프레임이다.
        private const float FrameSeconds = 1f / 30f;

        // 누른 뒤 화면이 달라지기를 기다리는 게임의 시간과, "한 번 더" 를 읽고 다시 누르기까지의 실제 시간 (초).
        private const float ReactionSeconds = 0.8f;
        private const float ReadSeconds = 0.5f;

        // 달라진 화면을 알아보는 시간 (가리킴은 서서히 나타난다).
        private const float NoticeSeconds = 0.3f;

        // 화면 밖을 가리킬 때 다시 보기까지 걷는 칸과, 이미 가 본 칸을 꺼리는 정도 (칸).
        private const int StepsPerLook = 3;
        private const float VisitedPenalty = 1.5f;
        private const float LookAhead = 1.5f;
        private const float CellMiddle = 0.5f;
        private const float ArriveCells = 0.3f;

        // 칸의 가운데가 화면 끝에서 이만큼 안이면 보이는 칸이다 (화면의 몫).
        private const float ScreenMargin = 0.02f;

        // 집의 문 칸만 예외다: 방의 틀 (M10g S5) 에서 가운데가 아랫변의 0.15 칸 위 (2.0 %) 에 걸친다. 깔개의 2/3 가 보이고 그리로 걸어 나간다
        // (HomeFrameTests 가 그 높이를 지킨다).
        private const float HomeDoorMargin = 0.015f;
        private const int PushFrames = 6;

        // 이만큼 밀어도 제자리면 손을 뗐다 다시 댄다.
        private const int StallFrames = 15;
        private const float StallCells = 0.01f;

        // 첫 재화까지 많아도 이만큼 누른다 (거두기 4, 고르기 2, 심기 4, 물 4, 상자, 침대, 확인, 정산에 여유 넷).
        private const int MaxPresses = 22;

        private static readonly GuideGoalKind[] s_firstDay =
        {
            GuideGoalKind.Harvest, GuideGoalKind.Plant, GuideGoalKind.Water, GuideGoalKind.Ship, GuideGoalKind.Sleep,
        };

        private static readonly Vector2Int[] s_sides = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        private static readonly Vector2Int s_start = new Vector2Int(4, 11);
        private static readonly Vector2Int s_row = new Vector2Int(5, 11);

        private readonly List<GuideGoalKind> _goals = new List<GuideGoalKind>();
        private readonly List<string> _hints = new List<string>();
        private readonly List<string> _diary = new List<string>();
        private readonly Dictionary<Vector2Int, int> _visits = new Dictionary<Vector2Int, int>();

        private readonly List<string> _lines = new List<string>();

        private EventBus _bus;
        private PhoneView _view;
        private Transform _hud;
        private GuideController _guide;
        private GuideLines _guideLines;
        private ItemCatalog _catalog;
        private GuideGoalPlate _plate;
        private GuidePointer _pointer;
        private ActionPadButton _button;
        private CoinsHud _coins;
        private RectTransform _disc;
        private RectTransform _tail;
        private Vector2 _stickRest;
        private float _stickRadius;
        private bool _isStickHeld;
        private bool _isLeftHanded;
        private int _presses;
        private float _runSeconds;

        // 며칠의 주행 (S6): 지금 창에서 누른 수, 창에서 산 수, 조작할 수 있던 시간 (초), 축사를 고친 날과 그때까지의 누름과 시간.
        private bool _isLongRun;
        private string _firstSeedId;

        // 이 목표를 보고 말을 걸었다. 목표가 그대로면 같은 말을 또 걸지 않고 어떻게 하는지 읽는다.
        private bool _hasTalked;
        private int _gifts;
        private int _mostCoins;
        private int _windowPresses;
        private int _bought;

        // 동작 버튼을 누른 수와, 그때 목표 판의 그림이 버튼의 그림과 같았던 수.
        private int _actions;
        private int _matched;
        private float _freeSeconds;
        private int _barnDay;
        private int _barnPresses;
        private float _barnTime;
        private string _shots;

        private static IEnumerable<string> FirstDays()
        {
            // 화면 × 손의 여섯. 언어는 화면마다, 손마다 둘 다 나오게 엇갈려 둔다.
            yield return "se-right-ko";
            yield return "se-left-en";
            yield return "wide-right-en";
            yield return "wide-left-ko";
            yield return "tablet-right-ko";
            yield return "tablet-left-en";
        }

        [TearDown]
        public void StopLooking()
        {
            if (_bus != null)
            {
                _bus.Unsubscribe<GuideHint>(OnHinted);
                _bus.Unsubscribe<GuideLineShown>(OnLineShown);
                _bus.Unsubscribe<DayShown>(OnDayShown);
                _bus.Unsubscribe<QuestDelivered>(OnQuestDelivered);
                _bus = null;
            }

            Time.captureDeltaTime = 0f;
            _view?.End();
            _view = null;
            _shots = null;
        }

        // ------------------------------------------------------------------ 주행

        [UnityTest]
        public IEnumerator NewGame_FollowingOnlyTheGuide_ReachesTheFirstCoins([ValueSource(nameof(FirstDays))] string setup)
        {
            yield return StartNewGame();
            yield return Open(setup);
            yield return Follow(true, setup);

            // 화면을 따라간 결과가 정말 첫날의 한 바퀴인지는 여기서만 게임에 묻는다.
            CollectionAssert.AreEqual(s_firstDay, _goals.GetRange(0, Mathf.Min(s_firstDay.Length, _goals.Count)), Diary());
            CollectionAssert.IsEmpty(_hints, "막혀서 힌트가 떴다. " + Diary());
            Assert.LessOrEqual(_presses, MaxPresses, Diary());
            Assert.AreEqual(2, Cycle.Day, Diary());
            AssertFieldIsGrowing();
        }

        // 배속 없이 한 번. 반응 시간은 0 이다 (S0 과 같다).
        [UnityTest]
        [Timeout(MeasureTimeoutMilliseconds)]
        public IEnumerator Measure_FollowingOnlyTheGuide_WritesTheTotals()
        {
            string directory = Environment.GetEnvironmentVariable(MeasureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore("환경 변수 " + MeasureDirectoryVariable + " 이 없다");
            }

            Directory.CreateDirectory(directory);
            yield return StartNewGame();
            yield return Open("wide-right-ko");
            yield return Follow(false, "guide");
            File.AppendAllText(
                Path.Combine(directory, MeasureFileName),
                "guide,TOTAL-first-coins," + _presses + "," + _runSeconds.ToString("F2", CultureInfo.InvariantCulture) + "," + Cycle.Day + ","
                + Cycle.MinuteOfDay + "\nguide,coins," + Economy.Coins + "\n" + Diary() + "\n");
        }

        // ------------------------------------------------------------------ 축사까지 (S6)

        [UnityTest]
        [Timeout(MeasureTimeoutMilliseconds)]
        public IEnumerator NewGame_FollowingOnlyTheGuide_OpensTheRanch()
        {
            yield return StartNewGame();
            yield return Open("se-right-ko");
            StartLongRun();
            yield return Follow(true, "ranch", () => _plate.Goal == GuideGoalKind.Farewell || Cycle.Day > MaxRanchDays, LongRunSeconds);

            // 첫 동물의 한 줄은 끝의 인사가 내려간 뒤에 뜬다. 다 읽힐 때까지 그 자리에서 본다.
            GuideGoalKind end = _plate.Goal;
            if (end == GuideGoalKind.Farewell)
            {
                SaveShot("ranch-farewell");
                for (float started = _freeSeconds; !_lines.Contains("ranch") && _freeSeconds - started < EndSeconds;)
                {
                    bool wasUp = _plate.IsVisible;
                    yield return Look();
                    if (wasUp && !_plate.IsVisible)
                    {
                        Note("끝의 인사가 내려갔다");
                    }
                }

                SaveShot("ranch-line");
            }

            string total = "축사 " + _barnDay + "일째·누름 " + _barnPresses + "·" + (_barnTime / 60f).ToString("F0", CultureInfo.InvariantCulture)
                + "분, 동물까지 " + Cycle.Day + "일째·누름 " + _presses + ", 힌트 " + _hints.Count + ", 한 줄 " + _lines.Count + " (" + string.Join(" ", _lines) + "), 그림 " + _matched + "/" + _actions;
            TestContext.Out.WriteLine(total);
            string directory = Environment.GetEnvironmentVariable(MeasureDirectoryVariable);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, RanchFileName), total + "\n" + Diary() + "\n");
            }

            Assert.AreEqual(GuideGoalKind.Farewell, end, total + "\n" + Diary());
            Assert.Greater(_barnDay, 0, total);
            Assert.LessOrEqual(_barnDay, RanchDay, total);
            Assert.GreaterOrEqual(_matched, _actions * MinPictureMatch, "판의 그림과 누를 일의 그림이 다르다. " + total);
            CollectionAssert.AllItemsAreUnique(_lines, total);

            // 선물하기는 처음 며칠에 한 번이고, 하는 법까지 화면에 있는 말만 보고 해낸다 (결정 200).
            Assert.AreEqual(1, _goals.FindAll(goal => goal == GuideGoalKind.Gift).Count, total + "\n" + Diary());
            Assert.AreEqual(1, _gifts, total + "\n" + Diary());

            // 가구 놓기도 한 번이고, 첫 아침의 선물이 그대로 방에 있다 (M10h).
            Assert.AreEqual(1, _goals.FindAll(goal => goal == GuideGoalKind.Furnish).Count, total + "\n" + Diary());
            Assert.AreEqual(1, Decor.PieceCount, total + "\n" + Diary());

            // 낚시의 한 줄은 스스로 낚으면 말하지 않고 본 것으로 적는다.
            Assert.IsTrue(_guide.HasSeenLine("fishing"), total);
            CollectionAssert.IsSubsetOf(new[] { "sleep", "map", "repeat", "offline", "neighbor", "board", "forage", "ranch" }, _lines, "길에서 만난 것의 한 줄이 빠졌다. " + total);

            // 다시 집는 법의 한 줄은 이 길에서 만나지 않는다 (M10h S8d): 깬 자리에서 깔개를 놓으면 버튼이 "집기" 가 아니라 그 줄을 말하지 않고,
            // 안내만 따르는 사람은 그 깔개를 향해 돌아서지 않고 문으로 간다. 버튼과 어긋난 채 뜨는 것보다 낫다고 봤다. 돌아서면 뜨는 것은 WelcomeGiftTests 가 본다.
        }

        [UnityTest]
        [Timeout(MeasureTimeoutMilliseconds)]
        public IEnumerator NewGame_CarrotFirst_FollowingTheGuide_KeepsTheMoneyForTheSeeds()
        {
            // 당근이 여문 다음 날에 의뢰의 몫만큼 재화가 모인다. 그 재화를 들고 게시판에 들러도 재료가 다 차기 전에는 받지 않는다 (결정 202).
            yield return StartNewGame();
            yield return Open("se-left-en");
            StartLongRun();
            _firstSeedId = CarrotSeedsItemId;
            yield return Follow(true, "carrot", () => Cycle.Day > CarrotRunDays, LongRunSeconds);
            Assert.GreaterOrEqual(_mostCoins, PlayModeTestHelpers.FindLoadedAsset<QuestDefinition>().Coins, "전제: 의뢰의 몫만큼 모인 날이 있다\n" + Diary());
            Assert.AreEqual(0, Quests.DeliveredCoins, "씨앗 값이 없는데 재화를 냈다\n" + Diary());
            Assert.IsTrue(_guide.HasSeenLine("board"), "전제: 그사이 게시판에 들렀다\n" + Diary());
        }

        // ------------------------------------------------------------------ 막다른 상태 (§3.5)

        [UnityTest]
        public IEnumerator BagFullOfSeeds_FollowingTheGuide_MakesRoomAndReachesCoins()
        {
            yield return LoadFirstDay(PlayModeTestHelpers.AllSeedsBagJson(), true, 480);
            yield return Follow(true, "bag-full");
            Assert.AreEqual(GuideGoalKind.MakeRoom, _goals[0], "전제: 거둘 자리가 없다. " + Diary());
            CollectionAssert.Contains(_goals, GuideGoalKind.Harvest, Diary());
            CollectionAssert.IsEmpty(_hints, "막혀서 힌트가 떴다. " + Diary());
        }

        [UnityTest]
        public IEnumerator SeedsAllSold_FollowingTheGuide_SkipsPlantingAndReachesCoins()
        {
            yield return LoadFirstDay(PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, Rod()), true, 480);
            yield return Follow(true, "no-seeds");
            CollectionAssert.DoesNotContain(_goals, GuideGoalKind.Plant, Diary());
            CollectionAssert.IsEmpty(_hints, "막혀서 힌트가 떴다. " + Diary());
        }

        [UnityTest]
        public IEnumerator NothingLeft_FollowingTheGuide_FindsSomethingToSell()
        {
            // 재화도 씨앗도 작물도 없이 둘째 날을 맞았다.
            yield return LoadDay(
                2, 480, PlayModeTestHelpers.InventoryJson(Inventory.NoSelection, Rod()), false, "\"harvest\",\"sleep\"");

            // 상자를 채우면 내일 재화가 되므로 안내는 마을의 이웃에게 보낸다. 상자에서 농장을 가로질러 마을에 닿을 때까지 가리킴이 이어져야 한다.
            yield return Follow(true, "broke", IsInVillage);
            Assert.AreEqual(GuideGoalKind.FindGoods, _goals[0], Diary());
            CollectionAssert.IsEmpty(_hints, "막혀서 힌트가 떴다. " + Diary());
            Assert.Greater(Economy.ShippedCount, 0, "상자가 비어 내일도 빈털터리다. " + Diary());
        }

        [UnityTest]
        public IEnumerator LateNight_SleepComesByItself_AndTheGuideGoesOn()
        {
            // 캣닙을 거두다 말고 24:00 이 된다. 다음 날에 이어서 거두고, 심고, 판다.
            yield return LoadFirstDay(null, true, AlmostMidnight);
            yield return Follow(true, "late-night", IsInVillage);
            CollectionAssert.AreEqual(
                new[] { GuideGoalKind.Harvest, GuideGoalKind.Plant, GuideGoalKind.Water, GuideGoalKind.Ship, GuideGoalKind.Greet }, _goals, Diary());
            CollectionAssert.IsEmpty(_hints, "막혀서 힌트가 떴다. " + Diary());
            Assert.AreEqual(2, Cycle.Day, Diary());
            Assert.AreEqual(4, Economy.CountShipped(CatnipItemId), Diary());
        }

        private void StartLongRun()
        {
            _isLongRun = true;
            _bus.Subscribe<GuideLineShown>(OnLineShown);
            _bus.Subscribe<DayShown>(OnDayShown);
            _bus.Subscribe<QuestDelivered>(OnQuestDelivered);
        }

        private bool IsInVillage()
        {
            return World.CurrentRegion.Id == PlayModeTestHelpers.VillageRegionId;
        }

        // ------------------------------------------------------------------ 보고 움직이기

        // 재화의 글자가 0 이 아니게 될 때까지, 화면에 보이는 대로 한다.
        private IEnumerator Follow(bool isFast, string name, Func<bool> isDone = null, float limit = 0f)
        {
            limit = limit > 0f ? limit : isFast ? RunSeconds : MeasureRunSeconds;
            if (isFast)
            {
                Time.captureDeltaTime = FrameSeconds;
                Application.targetFrameRate = -1;
            }

            float started = Time.realtimeSinceStartup;
            while ((_isLongRun || _coins.Text == NoCoinsText) && (isDone == null || !isDone()))
            {
                if (Time.realtimeSinceStartup - started > limit)
                {
                    SaveShot(name + "-stuck");
                    Assert.Fail("안내만 보고는 끝까지 가지 못했다. " + Diary());
                }

                if (_plate.IsVisible && !_plate.IsStamping && (_goals.Count == 0 || _goals[_goals.Count - 1] != _plate.Goal))
                {
                    _goals.Add(_plate.Goal);
                    _hasTalked = false;
                    ForgetPlaces();
                    Note(_plate.Goal + " '" + _plate.Text + "'");

                    // 새 목표를 읽는 동안 가리킴이 나타난다.
                    yield return LookFor(NoticeSeconds);
                    SaveShot(name + "-" + _goals.Count + "-" + _plate.Goal);
                }

                if (TryFindWindowButton(out RectTransform primary))
                {
                    yield return Press(primary, "창");
                }
                else if (TryFindSlotToChoose(out int slot))
                {
                    yield return Press((RectTransform)HotbarSlot(slot), "칸 " + slot);
                }
                else if (NeedsRod(out int rod))
                {
                    yield return Hold(rod, "낚싯대");
                }
                else if (NeedsGift(out int gift))
                {
                    yield return Hold(gift, "선물");
                    _hasTalked = false;
                }
                else if (_pointer.IsShown)
                {
                    yield return WalkWhereItPoints();
                }
                else if (_plate.IsVisible && !_plate.IsStamping && _button.ShownKind != ActionKind.None && IsWorthPressing())
                {
                    yield return PressAction();
                }
                else
                {
                    yield return Look();
                }
            }

            _runSeconds = Time.realtimeSinceStartup - started;
            Note("재화 " + _coins.Text);
            SaveShot(name + "-coins");
            TestContext.Out.WriteLine(name + " " + _runSeconds.ToString("F1", CultureInfo.InvariantCulture) + "초, " + Diary());
        }

        // 한 프레임을 보낸다. 실제 시간으로 도는 안내의 시계에 게임이 앞서 간 만큼을 더 흘린다.
        private IEnumerator Look()
        {
            yield return null;
            float extra = Time.deltaTime - Time.unscaledDeltaTime;
            bool isFree = _guide.IsPlayerFree;
            _freeSeconds += isFree ? Time.deltaTime : 0f;
            if (extra > 0f)
            {
                _plate.Advance(extra);

                // 창과 페이드는 실제 시간으로 돈다. 그동안의 가리킴까지 게임의 시간으로 흘리면 보이기도 전에 닳는다.
                _pointer.Advance(isFree ? extra : 0f);
                Notice.Advance(extra);
                _guideLines.Advance(extra);
                if (Player.enabled && !World.IsTransitioning)
                {
                    _guide.Help(extra);
                }
            }
        }

        private bool TryFindWindowButton(out RectTransform button)
        {
            button = SleepConfirm.IsOpen ? ButtonNamed(SleepConfirm, PrimaryButtonName)
                : SummaryPanel.IsOpen ? ButtonNamed(SummaryPanel, PrimaryButtonName)
                : DialoguePanel.IsOpen ? DialogueButton()
                : Board.IsOpen ? BoardButton()
                : Shop.IsOpen ? ShopButton() : null;
            if (button == null)
            {
                _windowPresses = 0;
                _bought = 0;
            }

            return button != null;
        }

        // 대사: 목표가 선물이거나 선물하는 법을 읽었는데 "주기" 가 보이면 준다.
        private RectTransform DialogueButton()
        {
            _hasTalked = true;
            RectTransform give = ButtonNamed(DialoguePanel, DialogueGiveName);
            bool isGiving = (KnowsGifts() || _plate.Goal == GuideGoalKind.Gift) && give.gameObject.activeInHierarchy;
            _gifts += isGiving ? 1 : 0;
            return isGiving ? give : ButtonNamed(DialoguePanel, PrimaryButtonName);
        }

        private bool KnowsGifts()
        {
            return _hints.Contains(TextKeys.NoticeGuideGift) || _lines.Contains("gift");
        }

        // 말을 걸었는데 목표가 그대로이고 선물하는 법을 읽었으면, 가방의 가장 나중에 얻은 수확물을 든다.
        private bool NeedsGift(out int gift)
        {
            gift = Inventory.NoSelection;
            for (int i = 0; _hasTalked && KnowsGifts() && _button.ShownKind == ActionKind.Talk && i < Hotbar.SlotCount; i++)
            {
                gift = _catalog.TryGetItem(Hotbar.GetItemId(i), out ItemDefinition item) && item.Kind == ItemKind.Produce ? i : gift;
            }

            return gift != Inventory.NoSelection && !Hotbar.IsSelected(gift);
        }

        // 게시판: 내기를 한 번 누르고 닫는다.
        private RectTransform BoardButton()
        {
            return ButtonNamed(Board, _windowPresses++ == 0 && !Board.IsCompletedShown ? DeliverButtonName : CloseButtonName);
        }

        // 가게: 목표 판에 적힌 씨앗을 적힌 수만큼 사고 닫는다. 열 개가 필요하고 살 수 있으면 여러 개 버튼이다. 창이 떠 있는 동안 판의 수는 그대로다.
        private RectTransform ShopButton()
        {
            int row = -1;
            for (int i = 0; i < Shop.RowCount; i++)
            {
                row = _catalog.TryGetItem(Shop.GetRowItemId(i), out ItemDefinition seed) && IsNamed(seed) ? i : row;
            }

            int wanted = CountMissing() - _bought;
            bool isMany = row >= 0 && wanted >= Shop.BulkCount && Shop.IsRowBuyManyable(row);
            if (row < 0 || wanted < 1 || !(isMany || Shop.IsRowBuyable(row)) || _windowPresses > MaxShopPresses)
            {
                return ButtonNamed(Shop, CloseButtonName);
            }

            _windowPresses++;
            _bought += isMany ? Shop.BulkCount : 1;
            return ButtonNamed(ShopRow(row), isMany ? BuyManyButtonName : BuyButtonName);
        }

        // 목표 판의 글에 그 아이템의 이름이 있다.
        private bool IsNamed(ItemDefinition item)
        {
            return item != null && _plate.Text.Contains(GameText.Get(GameText.CurrentTable(), TextKeys.ItemName(item.Id)));
        }

        // 목표 판의 "3/10" 에서 모자란 수.
        private int CountMissing()
        {
            string[] parts = _plate.Text.Substring(_plate.Text.LastIndexOf(' ') + 1).Split('/');
            return parts.Length == 2 && int.TryParse(parts[0], out int have) && int.TryParse(parts[1], out int need) ? need - have : 0;
        }

        // 버튼의 일이 안내가 시킨 일인지 (지나가는 이웃에게 말을 걸지 않는다), 줄을 드리웠으면 느낌표를 기다린다.
        // 아무 데도 가리키지 않는 목표는 (가구 놓기) 판의 그림이 버튼에 뜨면 누른다.
        private bool IsWorthPressing()
        {
            bool isAsked = Pointed().IsMuted || (!Pointed().HasTarget && _button.ShownIcon == _plate.Picture);
            return !_isLongRun || (_button.ShownKind != ActionKind.Reel && !(_hasTalked && _button.ShownKind == ActionKind.Talk) && (isAsked || _button.ShownKind == ActionKind.ReelBite));
        }

        // "낚싯대를 들고 물 앞에 서요" 를 읽은 뒤로는 물 앞에서 낚싯대를 고른다.
        private bool NeedsRod(out int rod)
        {
            rod = Inventory.NoSelection;
            if (!_hints.Contains(TextKeys.NoticeGuideFish) || !_pointer.IsShown || !_pointer.IsInside)
            {
                return false;
            }

            Region region = World.CurrentRegion;
            Vector2Int water = region.WorldToCell(PointedThing());
            if (!FindLoadedWorld().IsWater(region.Id, water) || (water - PlayerCell).sqrMagnitude > 2)
            {
                return false;
            }

            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                rod = Hotbar.GetItemId(i) == PlayModeTestHelpers.RodItemId ? i : rod;
            }

            return rod != Inventory.NoSelection && !Hotbar.IsSelected(rod);
        }

        private IEnumerator Hold(int slot, string what)
        {
            if (!Hotbar.IsExpanded)
            {
                yield return Press((RectTransform)HotbarToggle(), "가방");
            }

            yield return Press((RectTransform)HotbarSlot(slot), what);
        }

        // 다른 목표나 다른 지역이면 가 본 칸을 꺼릴 까닭이 없다.
        private void ForgetPlaces()
        {
            if (_isLongRun)
            {
                _visits.Clear();
            }
        }

        private static WorldDefinition FindLoadedWorld()
        {
            return PlayModeTestHelpers.FindLoadedAsset<WorldDefinition>();
        }

        // 펼친 판에 옅은 칸이 섞여 있으면 고르라는 것이다. 또렷한 첫 칸을 (또는 마음먹은 씨앗이 또렷하면 그 칸을) 고르고, 이미 골랐으면 누르지 않는다.
        private bool TryFindSlotToChoose(out int slot)
        {
            slot = Inventory.NoSelection;
            if (!Hotbar.IsExpanded)
            {
                return false;
            }

            bool hasDimmed = false;
            for (int i = 0; i < Hotbar.SlotCount; i++)
            {
                if (Hotbar.IsDimmed(i))
                {
                    hasDimmed = true;
                }
                else if (Hotbar.IsSelected(i))
                {
                    return false;
                }
                else if (Hotbar.HasIcon(i) && (slot == Inventory.NoSelection || (_firstSeedId != null && Hotbar.GetItemId(i) == _firstSeedId)))
                {
                    slot = i;
                }
            }

            return hasDimmed && slot != Inventory.NoSelection;
        }

        private IEnumerator PressAction()
        {
            // 상자가 한 번 더 누르라고 한다. 글을 읽는 동안이 지나야 누른다.
            if (_button.ShownDetail == ActionDetail.Sell)
            {
                yield return PlayModeTestHelpers.WaitForRealSeconds(ReadSeconds);
            }

            // 낚싯대 들기는 낚시의 첫 누름이고 씨앗 고르기는 심기의 첫 누름이다. 줄을 감는 누름은 가리킴이 없는 동안이라 세지 않는다.
            if (_button.ShownKind != ActionKind.ReelBite)
            {
                bool isSame = _button.ShownIcon == _plate.Picture;
                _actions++;
                _matched += isSame ? 1 : 0;
                Note((isSame ? "그림 같음 " : "그림 다름 ") + _plate.Goal + ", " + Cycle.MinuteOfDay + "분, 꼬리 '" + _plate.QuestText + "'");
            }

            yield return Press((RectTransform)_button.transform, _button.ShownKind.ToString());
        }

        // 손가락으로 눌렀다 떼고, 화면이 달라질 때까지 (또는 잠깐) 본다.
        private IEnumerator Press(RectTransform target, string what)
        {
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            Canvas.ForceUpdateCanvases();
            string before = Seen();
            Vector2 point = _view.RectOf(target).center;
            _presses++;
            Note("누름 " + what);
            PlayModeTestHelpers.QueueTouch(ControlTouch, PressFinger, TouchPhase.Began, point);
            yield return Look();
            yield return Look();
            PlayModeTestHelpers.QueueTouch(ControlTouch, PressFinger, TouchPhase.Ended, point);
            yield return Look();
            yield return Look();
            float until = Time.time + ReactionSeconds;
            while (Seen() == before && Time.time < until)
            {
                yield return Look();
            }

            yield return LookFor(NoticeSeconds);
        }

        private IEnumerator LookFor(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return Look();
            }
        }

        // 눌러서 달라졌는지를 보는 화면의 것들.
        private string Seen()
        {
            return _plate.Text + _plate.IsStamping + _button.ShownKind + _button.ShownDetail + _pointer.IsShown + Hotbar.IsExpanded
                + Hotbar.SelectedIndex + Notice.IsVisible + Notice.Text + SleepConfirm.IsOpen + SummaryPanel.IsOpen
                + DialoguePanel.IsOpen + Board.IsOpen + Shop.IsOpen + _coins.Text;
        }

        // 가리킴이 대상 곁에 떠 있으면 그 대상으로, 화면 가장자리에 서 있으면 그쪽으로 몇 칸 걷는다. 가리킴이 숨으면 (버튼에 할 일이 떴다) 바로 멈춘다.
        private IEnumerator WalkWhereItPoints()
        {
            Region region = World.CurrentRegion;
            bool isInside = _pointer.IsInside;
            Vector2Int target = isInside ? region.WorldToCell(PointedThing()) : PickCellToward(region);
            List<Vector2Int> path = FindPathBeside(region, target);
            if (path == null)
            {
                Note("길 없음 " + target);
                yield return Look();
                yield break;
            }

            int steps = isInside ? path.Count - 1 : Mathf.Min(path.Count - 1, StepsPerLook);
            int stalled = 0;
            Vector2 last = Vector2.positiveInfinity;
            for (int next = 1; next <= steps && stalled < StallFrames;)
            {
                Vector2 body = region.WorldToGrid(Player.transform.position);
                stalled = Vector2.Distance(body, last) < StallCells ? stalled + 1 : 0;
                last = body;
                Vector2 toNext = path[next] + new Vector2(CellMiddle, CellMiddle) - body;
                Vector2 along = path[next] - path[next - 1];
                bool isPassed = next < path.Count - 1 ? Vector2.Dot(toNext, along) <= 0f : toNext.magnitude <= ArriveCells;
                if (isPassed)
                {
                    next++;
                    continue;
                }

                yield return Push(toNext.normalized);
                if (HasToLookAgain(region, isInside))
                {
                    yield return LetGo();
                    yield break;
                }
            }

            // 다 왔는데 아직 가리킨다. 그쪽을 보며 밀어 본다 (막힌 물건은 몸을 돌리는 것으로 닿는다).
            for (int i = 0; isInside && i < PushFrames && !HasToLookAgain(region, true); i++)
            {
                Vector2 toTarget = target + new Vector2(CellMiddle, CellMiddle) - region.WorldToGrid(Player.transform.position);
                yield return Push(toTarget.normalized);
            }

            yield return LetGo();
        }

        private bool HasToLookAgain(Region region, bool wasInside)
        {
            // 화면에 보이는 곳으로 걷던 사람은 가리킴이 옅어져도 마저 간다.
            bool isFaded = _isLongRun && wasInside && Pointed().HasTarget && !Pointed().IsMuted;
            return (!_pointer.IsShown && !isFaded) || _pointer.IsInside != wasInside || World.CurrentRegion != region
                || SleepConfirm.IsOpen || SummaryPanel.IsOpen || DialoguePanel.IsOpen;
        }

        // 가장자리의 원판과 꼬리만 보고 고른 칸: 화면에 보이고 걸어 닿는 칸 가운데 원판이 가리키는 쪽에 가장 가까운 것. 가 본 칸은 꺼린다 (막힌 구석에서 돌아 나온다).
        private Vector2Int PickCellToward(Region region)
        {
            Camera camera = Camera.main;
            Vector2Int here = PlayerCell;
            _visits[here] = _visits.TryGetValue(here, out int been) ? been + 1 : 1;
            Vector2 pixel = _view.RectOf(_disc).center;
            float depth = -camera.transform.position.z;
            Vector3 disc = camera.ViewportToWorldPoint(new Vector3(pixel.x / _view.Width, pixel.y / _view.Height, depth));
            Vector3 goal = disc + _tail.localRotation * Vector3.right * LookAhead;
            Vector2Int best = here;
            float bestCost = float.MaxValue;
            for (int x = here.x - region.WalkGrid.Width; x <= here.x + region.WalkGrid.Width; x++)
            {
                for (int y = here.y - region.WalkGrid.Height; y <= here.y + region.WalkGrid.Height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    bool isHomeDoor = region.Id == PlayModeTestHelpers.HomeRegionId && region.TryGetPortalAt(cell, out _);
                    float margin = isHomeDoor ? HomeDoorMargin : ScreenMargin;
                    if (!region.WalkGrid.IsWalkable(cell) || !IsOnScreen(camera, region.CellToWorld(cell), margin))
                    {
                        continue;
                    }

                    _visits.TryGetValue(cell, out int visits);
                    float cost = Vector2.Distance(region.CellToWorld(cell), goal) + visits * VisitedPenalty;
                    if (cost < bestCost && FindCellPath(region, here, cell) != null)
                    {
                        best = cell;
                        bestCost = cost;
                    }
                }
            }

            return best;
        }

        private static bool IsOnScreen(Camera camera, Vector3 world, float margin)
        {
            Vector3 view = camera.WorldToViewportPoint(world);
            return view.x > margin && view.x < 1f - margin && view.y > margin && view.y < 1f - margin;
        }

        // 그 칸까지의 길. 밟을 수 없는 칸(가구, 물건)이면 가장 가까운 옆 칸까지다.
        private List<Vector2Int> FindPathBeside(Region region, Vector2Int cell)
        {
            Vector2Int here = PlayerCell;
            if (region.WalkGrid.IsWalkable(cell))
            {
                return FindCellPath(region, here, cell);
            }

            List<Vector2Int> best = null;
            foreach (Vector2Int side in s_sides)
            {
                Vector2Int stand = cell + side;
                List<Vector2Int> path = region.WalkGrid.IsWalkable(stand) ? FindCellPath(region, here, stand) : null;
                if (path != null && (best == null || path.Count < best.Count))
                {
                    best = path;
                }
            }

            return best;
        }

        // 화면 조이스틱을 그쪽으로 끈다. 처음이면 먼저 손가락을 댄다.
        private IEnumerator Push(Vector2 direction)
        {
            if (!_isStickHeld)
            {
                _isStickHeld = true;
                PlayModeTestHelpers.QueueTouch(ControlTouch, StickFinger, TouchPhase.Began, _stickRest);
                yield return Look();
            }

            PlayModeTestHelpers.QueueTouch(ControlTouch, StickFinger, TouchPhase.Moved, _stickRest + direction * _stickRadius);
            yield return Look();
        }

        private IEnumerator LetGo()
        {
            if (_isStickHeld)
            {
                _isStickHeld = false;
                PlayModeTestHelpers.QueueTouch(ControlTouch, StickFinger, TouchPhase.Ended, _stickRest);
                yield return Look();
                yield return Look();
            }
        }

        // ------------------------------------------------------------------ 준비

        private IEnumerator StartNewGame()
        {
            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            PlayModeTestHelpers.Click(GameObject.Find(TitleCanvasName).transform, "NewGameButton");
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();
            yield return PlayModeTestHelpers.WaitUntil(() => Player.enabled && !World.IsTransitioning, "첫 화면에서 걸을 수 있음");
        }

        // 첫날 아침의 저장: 시작 자리, 남은 캣닙 넷, 안내가 켜져 있다. inventoryJson 이 null 이면 시작 가방이다.
        private IEnumerator LoadFirstDay(string inventoryJson, bool hasLeftovers, int minute)
        {
            return LoadDay(1, minute, inventoryJson, hasLeftovers, string.Empty);
        }

        private IEnumerator LoadDay(int day, int minute, string inventoryJson, bool hasLeftovers, string goalIds)
        {
            var plots = new string[hasLeftovers ? 4 : 0];
            for (int i = 0; i < plots.Length; i++)
            {
                plots[i] = PlayModeTestHelpers.PlotJson(FarmId, s_row.x + i, s_row.y, CatnipItemId, CatnipDays, 0);
            }

            yield return LoadWild(
                false, FarmId, s_start, day, minute, inventoryJson,
                "farm", PlayModeTestHelpers.FarmJson(0, plots),
                "economy", PlayModeTestHelpers.EconomyJson(0),
                "guide", "{\"_isOn\":true,\"_goalIds\":[" + goalIds + "],\"_lineIds\":[]}");
            yield return Open("wide-right-en");
        }

        private static string Rod()
        {
            return PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1);
        }

        // setup: 화면-손-언어. 그 폰으로 바꾸고, 볼 것들을 찾아 둔다.
        private IEnumerator Open(string setup)
        {
            string[] parts = setup.Split('-');
            _isLeftHanded = parts[1] == "left";
            bool hasNotch = parts[0] == "wide";
            _view = parts[0] == "se" ? PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight)
                : hasNotch ? PhoneView.Begin(PhoneView.WideWidth, PhoneView.WideHeight) : PhoneView.Begin(TabletWidth, TabletHeight);
            _hud = GameObject.Find(HudCanvasName).transform;
            _hud.GetComponent<HudMirror>().SetMirrored(_isLeftHanded);
            SelectLocale(parts[2] == KoreanCode ? KoreanCode : EnglishCode);
            yield return _view.Settle(hasNotch);
            _guide = Object.FindAnyObjectByType<GuideController>();
            _catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            _guideLines = Object.FindAnyObjectByType<GuideLines>();
            _plate = Object.FindAnyObjectByType<GuideGoalPlate>();
            _pointer = Object.FindAnyObjectByType<GuidePointer>();
            _shots = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            _button = Object.FindAnyObjectByType<ActionPadButton>();
            _coins = Object.FindAnyObjectByType<CoinsHud>();
            _disc = (RectTransform)_hud.Find(DiscPath);
            _tail = (RectTransform)_disc.Find(TailName);
            _stickRest = new Vector2(_view.Width * (_isLeftHanded ? 0.8f : 0.2f), _view.Height * 0.35f);
            _stickRadius = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>().StickRadius * _view.PixelsPerCanvasUnit();
            _bus = Services.Get<EventBus>();
            _bus.Subscribe<GuideHint>(OnHinted);
            _presses = 0;
            _windowPresses = 0;
            _isLongRun = false;
            _firstSeedId = null;
            _hasTalked = false;
            _gifts = 0;
            _mostCoins = 0;
            _barnDay = 0;
            _actions = 0;
            _matched = 0;
            _freeSeconds = 0f;
            _lines.Clear();
            _isStickHeld = false;
            _goals.Clear();
            _hints.Clear();
            _diary.Clear();
            _visits.Clear();
        }

        private void AssertFieldIsGrowing()
        {
            int growing = 0;
            for (int i = 0; i < 4; i++)
            {
                growing += Farm.TryGetPlot(FarmId, s_row + Vector2Int.right * i, out FarmPlot plot) && plot.HasCrop && plot.GrowthDays > 0 ? 1 : 0;
            }

            Assert.AreEqual(4, growing, "심고 물 준 넷이 하룻밤 자라지 않았다. " + Diary());
        }

        // 가리킴이 대상 곁에 있을 때 사람은 그 밑의 것을 본다. 가장자리에 있을 때는 이 자리를 쓰지 않는다.
        private Vector3 PointedThing()
        {
            return Pointed().Position;
        }

        private GuidePointerChanged Pointed()
        {
            FieldInfo target = typeof(GuidePointer).GetField("_target", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(target, "GuidePointer._target 이 없다");
            return (GuidePointerChanged)target.GetValue(_pointer);
        }

        private void OnLineShown(GuideLineShown message)
        {
            if (message.IsRead)
            {
                _lines.Add(message.Id);
                Note("한 줄 " + message.Id);
            }
        }

        private void OnDayShown(DayShown message)
        {
            ForgetPlaces();
            _mostCoins = Mathf.Max(_mostCoins, Economy.Coins);
            Note("== " + message.Day + "일, 누름 " + _presses + ", 재화 " + Economy.Coins);
        }

        private void OnQuestDelivered(QuestDelivered message)
        {
            if (!message.IsCompleted)
            {
                return;
            }

            _barnDay = Cycle.Day;
            _barnPresses = _presses;
            _barnTime = _freeSeconds;
            Note("축사");
        }

        private void OnHinted(GuideHint message)
        {
            if (message.IsGiven)
            {
                _hints.Add(message.Key ?? "-");
                Note(
                    "힌트 " + message.Key + ", 가리킴 " + _pointer.IsShown + "/" + _pointer.IsInside + " " + PointedThing() + ", 버튼 "
                    + _button.ShownKind);
                SaveShot("hint-" + _hints.Count);
            }
        }

        private static RectTransform ButtonNamed(Component root, string buttonName)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == buttonName)
                {
                    return (RectTransform)button.transform;
                }
            }

            Assert.Fail(root.name + " 아래에 버튼이 없다: " + buttonName);
            return null;
        }

        private void Note(string what)
        {
            _diary.Add(Time.time.ToString("F1", CultureInfo.InvariantCulture) + " " + World.CurrentRegion.Id + PlayerCell + " " + what);
        }

        private string Diary()
        {
            return "누름 " + _presses + ", 지금 버튼 " + _button.ShownKind + "/" + _button.ShownDetail + ", 가리킴 " + _pointer.IsShown + "/"
                + _pointer.IsInside + " " + PointedThing() + ", 잠김 " + _button.IsLocked + ", 판 " + _plate.IsVisible + "/" + _plate.IsStamping + " '"
                + _plate.Text + "', 안내 '" + Notice.Text + "'\n"
                + string.Join("\n", _diary);
        }

        private void SaveShot(string name)
        {
            if (!string.IsNullOrEmpty(_shots))
            {
                Directory.CreateDirectory(_shots);
                _view.SaveAsIs(Path.Combine(_shots, (_isLongRun ? "m10f-fix6-" : "m10f-s5-") + name + ".png"));
            }
        }
    }
}
