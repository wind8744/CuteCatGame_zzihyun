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
        private const string NoCoinsText = "0";
        private const string DiscPath = "GuidePointer/Disc";
        private const string TailName = "Tail";
        private const string MeasureDirectoryVariable = "CATVILLAGE_MEASURE_DIR";
        private const string MeasureFileName = "first-session.csv";
        private const int MeasureTimeoutMilliseconds = 300000;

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
        private const float ScreenMargin = 0.02f;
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

        private EventBus _bus;
        private PhoneView _view;
        private Transform _hud;
        private GuideController _guide;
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

        private bool IsInVillage()
        {
            return World.CurrentRegion.Id == PlayModeTestHelpers.VillageRegionId;
        }

        // ------------------------------------------------------------------ 보고 움직이기

        // 재화의 글자가 0 이 아니게 될 때까지, 화면에 보이는 대로 한다.
        private IEnumerator Follow(bool isFast, string name, Func<bool> isDone = null)
        {
            if (isFast)
            {
                Time.captureDeltaTime = FrameSeconds;
                Application.targetFrameRate = -1;
            }

            float started = Time.realtimeSinceStartup;
            while (_coins.Text == NoCoinsText && (isDone == null || !isDone()))
            {
                if (Time.realtimeSinceStartup - started > (isFast ? RunSeconds : MeasureRunSeconds))
                {
                    SaveShot(name + "-stuck");
                    Assert.Fail("안내만 보고는 첫 재화까지 가지 못했다. " + Diary());
                }

                if (_plate.IsVisible && !_plate.IsStamping && (_goals.Count == 0 || _goals[_goals.Count - 1] != _plate.Goal))
                {
                    _goals.Add(_plate.Goal);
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
                else if (_pointer.IsShown)
                {
                    yield return WalkWhereItPoints();
                }
                else if (_plate.IsVisible && !_plate.IsStamping && _button.ShownKind != ActionKind.None)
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
            if (extra > 0f)
            {
                _plate.Advance(extra);
                _pointer.Advance(extra);
                Notice.Advance(extra);
                if (Player.enabled && !World.IsTransitioning)
                {
                    _guide.Help(extra);
                }
            }
        }

        private bool TryFindWindowButton(out RectTransform button)
        {
            button = SleepConfirm.IsOpen ? ButtonNamed(SleepConfirm, PrimaryButtonName)
                : SummaryPanel.IsOpen ? ButtonNamed(SummaryPanel, PrimaryButtonName) : null;
            return button != null;
        }

        // 펼친 판에 옅은 칸이 섞여 있으면 고르라는 것이다. 또렷한 첫 칸을 고르고, 이미 골랐으면 누르지 않는다.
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
                else if (slot == Inventory.NoSelection && Hotbar.HasIcon(i))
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
                + Hotbar.SelectedIndex + Notice.IsVisible + Notice.Text + SleepConfirm.IsOpen + SummaryPanel.IsOpen;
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
            return !_pointer.IsShown || _pointer.IsInside != wasInside || World.CurrentRegion != region
                || SleepConfirm.IsOpen || SummaryPanel.IsOpen;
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
                    if (!region.WalkGrid.IsWalkable(cell) || !IsOnScreen(camera, region.CellToWorld(cell)))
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

        private static bool IsOnScreen(Camera camera, Vector3 world)
        {
            Vector3 view = camera.WorldToViewportPoint(world);
            return view.x > ScreenMargin && view.x < 1f - ScreenMargin && view.y > ScreenMargin && view.y < 1f - ScreenMargin;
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
            FieldInfo target = typeof(GuidePointer).GetField("_target", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(target, "GuidePointer._target 이 없다");
            return ((GuidePointerChanged)target.GetValue(_pointer)).Position;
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
                _view.SaveAsIs(Path.Combine(_shots, "m10f-s5-" + name + ".png"));
            }
        }
    }
}
