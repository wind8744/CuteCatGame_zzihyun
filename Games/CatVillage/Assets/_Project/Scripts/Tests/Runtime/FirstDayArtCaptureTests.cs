using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 첫날의 길에 보이는 그림(M10g)을 폰 화면 셋(SE, 노치 19.5:9, 4:3)으로 남긴다: 집 안, 농장 집의 앞·문·뒤와 밤, 닫힌 목장 길, 날씨 셋.
    /// 집 안의 그림 층 (S4) 은 시설 넷과 침대를 저마다 겨눈 꺾쇠, 벽 앞줄의 고양이, 가구와 친구가 있는 방, 문을 나서는 순간을 더 남긴다.
    /// 집의 틀 (S5) 은 화면 셋 × 두 손 × 두 집에서 긴 목표의 판 (한국어·영어), 침대의 핀, 먹이 말풍선, 가구 놓기, 뭉치 쪽 구석을 남긴다.
    /// 밭의 둥근 테두리 (S3) 는 단계 셋 × 계절 넷과 마을의 밭을 월드만 남긴다 (한 장으로 붙여 본다).
    /// 새 게임의 첫 화면은 NewGameStartTests 가 남긴다. 사람이 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class FirstDayArtCaptureTests : SceneTestBase
    {
        private const string FilePrefix = "m10g-";
        private const string PngExtension = ".png";
        private const string FarmId = PlayModeTestHelpers.FarmRegionId;
        private const int TabletWidth = 2048;
        private const int TabletHeight = 1536;
        private const int FirstDay = 1;
        private const int MorningMinute = 600;
        private const int NightMinute = 1260;
        private const int ExpandedLevel = 1;

        // 문턱의 줄 (문 칸의 아랫변) 바로 아래. 여기까지는 고양이가 집의 앞이다.
        private const float DoorLine = 3f;
        private const float BeforeDoor = 0.06f;

        // 문 칸에 든 뒤 이만큼 (실제 초) 뒤의 화면도 남긴다 (막이 내려오는 중).
        private const float InsideSeconds = 0.08f;

        // 집의 친구 셋을 찍는 날과 그 친밀도 (셋 다 어제 먹였다: 표시가 뜨지 않는다).
        private const int SecondDay = 2;
        private const int FriendBond = 6;

        // 집의 문턱의 줄 (문 칸의 윗변). 여기를 넘는 순간 나간다.
        private const float HomeDoorLine = 1f;

        // 집의 시설 넷과 침대를 겨누는 자리 (서는 칸, 보는 쪽) 와 파일 이름. 침대는 옆 칸과 아래 칸 둘이다.
        private static readonly (string Name, Vector2Int Stand, Vector2Int Facing)[] s_homeAims =
        {
            ("table", new Vector2Int(2, 5), Vector2Int.up),
            ("bookshelf", new Vector2Int(3, 5), Vector2Int.up),
            ("board", new Vector2Int(4, 5), Vector2Int.up),
            ("stove", new Vector2Int(6, 5), Vector2Int.up),
            ("bed-side", new Vector2Int(2, 5), Vector2Int.left),
            ("bed-below", new Vector2Int(1, 4), Vector2Int.up),
        };

        // 가구 몇 개를 놓은 방: 길을 막는 것 셋과 밟는 깔개 하나. 고양이는 빈 칸 앞에서 의자를 들고 있다 (놓을 자리의 꺾쇠).
        private readonly Vector2Int _tablePiece = new Vector2Int(3, 3);
        private readonly Vector2Int _potPiece = new Vector2Int(6, 2);
        private readonly Vector2Int _tankPiece = new Vector2Int(6, 4);
        private readonly Vector2Int _rugPiece = new Vector2Int(4, 3);
        private readonly Vector2Int _placeStand = new Vector2Int(5, 3);
        private readonly Vector2Int _besideFriends = new Vector2Int(5, 2);

        // 왼손 조작이면 친구들이 서쪽에 앉는다 (M10g 고침). 그 곁의 자리.
        private readonly Vector2Int _besideFriendsLeft = new Vector2Int(3, 2);

        // 북쪽 벽에 붙어 서는 줄과 그 열 둘 (책장의 앞, 창의 앞), 넓힌 집에서 동쪽 벽을 보는 자리.
        private const int WallFrontRow = 5;
        private const float CellCenter = 0.5f;

        // 목표 판이 접히기 시작하게 흘리는 한 박자 (초).
        private const float FoldStartSeconds = 0.05f;
        private const int BaseLevel = 0;
        private const int FirstSlot = 0;
        private const int OnePiece = 1;
        private static readonly int[] s_wallFrontColumns = { 3, 5 };
        private readonly Vector2Int _largeEastStand = new Vector2Int(9, 5);

        // 집의 틀 (S5): HUD 의 이름, 언어 둘, 핀이 내려앉기까지의 시간 (실제 시간, 초), 방의 가운데쯤과 작업대의 앞.
        private const string HudName = "UI_Hud";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";
        private const float PinSeconds = 0.6f;
        private readonly Vector2Int _homeMiddle = new Vector2Int(4, 3);
        private readonly Vector2Int _belowTable = new Vector2Int(2, 5);

        private readonly Vector2Int _homeEntry = new Vector2Int(4, 1);
        private readonly Vector2Int _belowBookshelf = new Vector2Int(3, 5);
        private readonly Vector2Int _expandedCorner = new Vector2Int(11, 1);
        private readonly Vector2Int _besideGate = new Vector2Int(28, 8);
        private readonly Vector2Int _nearGate = new Vector2Int(26, 8);
        private readonly Vector2Int _houseFront = new Vector2Int(22, 2);
        private readonly Vector2Int _binFront = new Vector2Int(24, 3);
        private readonly Vector2Int _door = new Vector2Int(22, 3);

        // 밭의 왼쪽 풀 (밭의 둘레가 다 보인다), 처음의 밭의 오른쪽 아래 모서리 칸, 마을의 밭의 열린 쪽 앞.
        private readonly Vector2Int _besideField = new Vector2Int(4, 11);
        private readonly Vector2Int _fieldCorner = new Vector2Int(10, 10);
        private readonly Vector2Int _belowVillageField = new Vector2Int(17, 3);

        // 계절의 첫날들과, 단계마다 열린 밭 (6 × 3 → 10 × 3 → 10 × 4).
        private static readonly int[] s_seasonFirstDays = { 1, 29, 57, 85 };
        private static readonly RectInt[] s_openField = { new RectInt(5, 10, 6, 3), new RectInt(5, 10, 10, 3), new RectInt(5, 9, 10, 4) };

        [UnityTest]
        public IEnumerator Capture_Home_InEveryScreen([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            yield return LoadHome(true, _homeEntry, null);
            yield return Shoot(screen, directory, "home-entry", null);
            yield return Shoot(screen, directory, "home-bookshelf", () => StandFacing(_belowBookshelf, Vector2Int.up));

            yield return LoadHome(true, _homeEntry, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            yield return Shoot(screen, directory, "home-large", null);
            yield return Shoot(screen, directory, "home-large-corner", () => StandAt(_expandedCorner));
        }

        [UnityTest]
        public IEnumerator Capture_HomeStations_EachAimedAndTheFrontRow()
        {
            // S4: 시설 넷과 침대를 저마다 겨눈 꺾쇠 (이웃 시설에 걸치는가), 벽 앞줄에 붙어 선 고양이, 침대의 옆과 아래.
            string directory = RequireDirectory();
            Vector3Int screen = SmallScreen();
            yield return LoadHome(true, _homeEntry, null);
            foreach ((string name, Vector2Int stand, Vector2Int facing) in s_homeAims)
            {
                yield return Shoot(screen, directory, "home-aim-" + name, () => StandFacing(stand, facing));
            }

            // 북쪽 벽에 붙어 선 자리 (몸의 반지름만큼만 떨어진다): 시설의 줄과 창 앞.
            float radius = PlayModeTestHelpers.FindLoadedAsset<CatGames.CatVillage.Data.ControlSettings>().BodyRadius;
            foreach (int x in s_wallFrontColumns)
            {
                int column = x;
                yield return Shoot(screen, directory, "home-wall-" + column, () =>
                {
                    StandAt(new Vector2Int(column, WallFrontRow));
                    Player.transform.position = World.CurrentRegion.GridToWorld(
                        new Vector2(column + CellCenter, WallFrontRow + 1 - radius), Player.transform.position.z);
                });
            }

            // 넓힌 집의 화덕과 그 동쪽의 벽 (화분 선반, 둘째 창).
            yield return LoadHome(true, _homeEntry, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel));
            yield return Shoot(screen, directory, "home-large-east", () => StandFacing(_largeEastStand, Vector2Int.up));
        }

        [UnityTest]
        public IEnumerator Capture_Home_FurnitureFriendsAndPlaceMark([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            // S4: 가구 몇 개와 집의 친구 셋이 있는 방에서, 의자를 들고 빈 칸을 겨눈다 (가구 놓기의 꺾쇠). 16 px 가구가 새 마루에서 어떻게 보이는지도 본다.
            string directory = RequireDirectory();
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, FriendBond, FirstDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, FriendBond, FirstDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, FriendBond, FirstDay));
            string bag = PlayModeTestHelpers.InventoryJson(FirstSlot, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, OnePiece));
            yield return LoadPets(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _placeStand,
                SecondDay,
                bag,
                pets,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    BaseLevel,
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.TableItemId, _tablePiece.x, _tablePiece.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.PlantPotItemId, _potPiece.x, _potPiece.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.FishTankItemId, _tankPiece.x, _tankPiece.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, _rugPiece.x, _rugPiece.y)));
            yield return Shoot(screen, directory, "home-place-mark", () => StandFacing(_placeStand, Vector2Int.up));
            yield return Shoot(screen, directory, "home-friends", () => StandFacing(_besideFriends, Vector2Int.right));
        }

        [UnityTest]
        public IEnumerator Capture_HomeFrame_OnEveryScreenAndHand(
            [ValueSource(nameof(Screens))] Vector3Int screen, [Values(false, true)] bool isMirrored)
        {
            // S5: 방을 위 띠에 맞추고 조작 뭉치의 반대쪽으로 붙인 화면. 처음 집과 넓힌 집에서 가장 넓은 목표의 판 (펴짐과 접힘), 핀 (침대, 문), 말풍선, 가구 놓기,
            // 뭉치 쪽 구석을 본다. 집의 친구는 조작 손을 따라 앉는다 (왼손이면 서쪽부터).
            string directory = RequireDirectory();
            string hand = isMirrored ? "-left" : "-right";
            string pets = PlayModeTestHelpers.PetsJson(
                null,
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SparrowPetId, FriendBond, FirstDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.SquirrelPetId, FriendBond, FirstDay),
                PlayModeTestHelpers.FriendJson(PlayModeTestHelpers.OtterPetId, FriendBond, FirstDay));
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.AcornItemId, OnePiece),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, OnePiece));
            string[] furniture =
            {
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.TableItemId, _tablePiece.x, _tablePiece.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.PlantPotItemId, _potPiece.x, _potPiece.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.FishTankItemId, _tankPiece.x, _tankPiece.y),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, _rugPiece.x, _rugPiece.y),
            };

            Services.Get<DeviceSettings>().SetLeftHanded(isMirrored);
            yield return LoadPets(
                false, PlayModeTestHelpers.HomeRegionId, _homeMiddle, SecondDay, bag, pets,
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(BaseLevel, furniture));
            EventBus bus = Services.Get<EventBus>();
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                Mirror(isMirrored);
                Region home = World.CurrentRegion;

                // 목표의 판 (M10g 고침): 실제로 뜨는 가장 넓은 글 (의뢰의 꼬리까지). 들어선 뒤의 몇 초는 펴져 있고 (방의 가운데에 서 있다),
                // 시설을 겨누면 그림과 수만 남게 접힌다 (책장과 작업대의 꺾쇠).
                GuideGoalPlate plate = UnityEngine.Object.FindAnyObjectByType<GuideGoalPlate>();
                GuideSettings guide = PlayModeTestHelpers.FindLoadedAsset<GuideSettings>();
                SelectLocale(KoreanCode);
                StandFacing(_homeMiddle, Vector2Int.down);
                yield return WaitFrames();
                KoreanLayoutTests.ShowWidestGuideGoal(out _);
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-first-goal-open-ko" + hand, screen));
                StandFacing(_belowBookshelf, Vector2Int.up);
                yield return WaitFrames();
                // 펴진 판이 꺾쇠를 덮을 때만 접힌다: 오른손의 집에서는 접히고, 방이 오른쪽에 붙는 왼손의 처음 집에서는 펴진 채다.
                plate.Advance(FoldStartSeconds);
                plate.Advance(guide.GoalFoldSeconds);
                Assert.IsTrue(isMirrored || plate.IsFolded, "책장을 겨눴는데 그것을 덮는 목표의 판이 접히지 않았다");
                view.Save(PathOf(directory, "frame-first-goal-ko" + hand, screen));
                SelectLocale(EnglishCode);
                StandFacing(_homeMiddle, Vector2Int.down);
                yield return WaitFrames();
                KoreanLayoutTests.ShowWidestGuideGoal(out _);
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-first-goal-open-en" + hand, screen));
                StandFacing(_belowTable, Vector2Int.up);
                yield return WaitFrames();
                plate.Advance(FoldStartSeconds);
                plate.Advance(guide.GoalFoldSeconds);
                Assert.IsTrue(isMirrored || plate.IsFolded, "작업대를 겨눴는데 그것을 덮는 목표의 판이 접히지 않았다");
                view.Save(PathOf(directory, "frame-first-goal-en" + hand, screen));

                // 다른 지역의 일을 가리키는 핀 (M10g 고침): 문의 깔개 바로 위에 떠서 아래를 가리킨다.
                SelectLocale(KoreanCode);
                StandFacing(_homeMiddle, Vector2Int.down);
                bus.Publish(new GuideGoalChanged(GuideGoalKind.Harvest, string.Empty, 0, 4, ActionKind.Harvest, false));
                RegionPortal door = home.GetComponentInChildren<RegionPortal>(true);
                Assert.IsNotNull(door, "집에 문이 없다");
                bus.Publish(new GuidePointerChanged(true, door.transform.position, home.CellArea(home.WorldToCell(door.transform.position)).yMax, true, false, 0));
                yield return PlayModeTestHelpers.WaitForRealSeconds(PinSeconds);
                view.Save(PathOf(directory, "frame-first-door-pin" + hand, screen));
                bus.Publish(new GuidePointerChanged(false, Vector3.zero, 0f, false, false, 0));

                // 첫날 밤의 화면: 침대에서 자기와 침대의 핀.
                SelectLocale(KoreanCode);
                bus.Publish(new GuideGoalChanged(GuideGoalKind.Sleep, string.Empty, 0, 0, ActionKind.Ship, false));
                Assert.IsTrue(home.TryFindInteractable(out Bed bed), "침대가 없다");
                StandFacing(_homeMiddle, Vector2Int.down);
                bus.Publish(new GuidePointerChanged(true, bed.transform.position, home.TargetArea(bed).yMax, false, false, 0));
                yield return PlayModeTestHelpers.WaitForRealSeconds(PinSeconds);
                view.Save(PathOf(directory, "frame-first-bed-pin" + hand, screen));
                bus.Publish(new GuidePointerChanged(false, Vector3.zero, 0f, false, false, 0));

                // 집의 친구 셋과 먹이 말풍선 (도토리는 다람쥐가 먹는다), 가구 놓기의 꺾쇠.
                PetFoodBubble bubble = UnityEngine.Object.FindAnyObjectByType<PetFoodBubble>();
                SelectItem(PlayModeTestHelpers.AcornItemId);
                StandFacing(isMirrored ? _besideFriendsLeft : _besideFriends, Vector2Int.down);
                yield return PlayModeTestHelpers.WaitUntil(() => bubble.IsVisible, "다람쥐의 말풍선이 뜸");
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-first-bubble" + hand, screen));
                SelectItem(PlayModeTestHelpers.ChairItemId);
                StandFacing(_placeStand, Vector2Int.up);
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-first-place" + hand, screen));

                // 뭉치 쪽 아래 구석 (벽에 붙은 자리).
                StandInClusterCorner(home, isMirrored);
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-first-corner" + hand, screen));
            }
            finally
            {
                view.End();
            }

            yield return LoadPets(
                false, PlayModeTestHelpers.HomeRegionId, _homeMiddle, SecondDay, bag, pets,
                PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(ExpandedLevel, furniture));
            bus = Services.Get<EventBus>();
            view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                Mirror(isMirrored);
                Region home = World.CurrentRegion;
                SelectLocale(EnglishCode);
                StandFacing(_homeMiddle, Vector2Int.down);
                yield return WaitFrames();
                KoreanLayoutTests.ShowWidestGuideGoal(out _);
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-large" + hand, screen));
                StandFacing(_largeEastStand, Vector2Int.up);
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-large-east" + hand, screen));
                StandInClusterCorner(home, isMirrored);
                yield return WaitFrames();
                view.Save(PathOf(directory, "frame-large-corner" + hand, screen));
            }
            finally
            {
                view.End();
            }
        }

        // 방의 뭉치 쪽 아래 구석, 벽에 붙은 자리 (몸의 반지름만큼만 떨어진다) 에 세운다.
        private void StandInClusterCorner(Region home, bool isMirrored)
        {
            float radius = PlayModeTestHelpers.FindLoadedAsset<CatGames.CatVillage.Data.ControlSettings>().BodyRadius;
            Bounds walk = home.WalkArea;
            StandAt(isMirrored ? new Vector2Int(1, 1) : new Vector2Int(home.WalkGrid.Width - 2, 1));
            Player.Steer(Vector2.zero);
            Player.transform.position = new Vector3(
                isMirrored ? walk.min.x + radius : walk.max.x - radius, HomeDoorLine + radius, Player.transform.position.z);
        }

        private static void Mirror(bool isMirrored)
        {
            GameObject hud = GameObject.Find(HudName);
            Assert.IsNotNull(hud, "HUD 캔버스가 없다");
            hud.GetComponent<HudMirror>().SetMirrored(isMirrored);
            Canvas.ForceUpdateCanvases();
            PhoneView.ReportHudCorner();
        }

        private static IEnumerator WaitFrames()
        {
            yield return null;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Capture_Home_WalkingOutTheDoor()
        {
            // S4: 문턱과 깔개 위로 나서는 순간. 발이 문턱의 줄을 넘으면 나간다 (고양이가 방 밖의 어둠에 잘려 보이지 않는가).
            string directory = RequireDirectory();
            yield return LoadHome(false, _homeEntry, null);
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                ReleaseStick();
                yield return null;
                HoldStick(Vector2.down);
                Region home = World.CurrentRegion;
                yield return PlayModeTestHelpers.WaitUntil(
                    () => home.WorldToGrid(Player.transform.position).y < HomeDoorLine + BeforeDoor, "문턱 앞까지 걸음");
                view.SaveAsIs(PathOf(directory, "home-door-1-before", SmallScreen()));
                yield return PlayModeTestHelpers.WaitUntil(
                    () => World.CurrentRegion != home || home.WorldToGrid(Player.transform.position).y < HomeDoorLine, "문 칸에 듦");
                view.SaveAsIs(PathOf(directory, "home-door-2-inside", SmallScreen()));
                yield return PlayModeTestHelpers.WaitForRealSeconds(InsideSeconds);
                view.SaveAsIs(PathOf(directory, "home-door-3-fading", SmallScreen()));
                ReleaseStick();
                yield return PlayModeTestHelpers.WaitUntil(
                    () => World.CurrentRegion != null && World.CurrentRegion.Id == FarmId && !World.IsTransitioning, "농장으로 나감");
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_FarmHouseAndGate_InEveryScreen([ValueSource(nameof(Screens))] Vector3Int screen)
        {
            string directory = RequireDirectory();
            yield return LoadWild(true, FarmId, _houseFront, FirstDay, MorningMinute, null);
            yield return Shoot(screen, directory, "house-front", null);
            yield return Shoot(screen, directory, "house-bin", () => StandFacing(_binFront, Vector2Int.up));
            yield return Shoot(screen, directory, "gate-beside", () => StandFacing(_besideGate, Vector2Int.right));
            yield return Shoot(screen, directory, "gate-near", () => StandAt(_nearGate));
            Cycle.SetTime(FirstDay, NightMinute);
            yield return Shoot(screen, directory, "house-night", () => StandAt(_houseFront));
        }

        [UnityTest]
        public IEnumerator Capture_SoilRim_AtEveryLevelAndSeason([Values(0, 1, 2)] int level)
        {
            string directory = RequireDirectory();
            string farm = RimFieldJson(level);
            for (int season = 0; season < s_seasonFirstDays.Length; season++)
            {
                yield return LoadGameOnDay(true, s_seasonFirstDays[season], MorningMinute, FarmId, _besideField, farm, null, null);
                yield return null;
                PlayModeTestHelpers.Capture(Path.Combine(directory, FilePrefix + "rim-L" + level + "-" + (Season)season + PngExtension), false);
            }
        }

        [UnityTest]
        public IEnumerator Capture_SoilRim_WithTheCatOnItAndTheVillageField()
        {
            string directory = RequireDirectory();
            yield return LoadGameOnDay(true, FirstDay, MorningMinute, FarmId, _fieldCorner, RimFieldJson(0), null, null);
            yield return Shoot(SmallScreen(), directory, "rim-cat-on-corner", null);

            yield return LoadWild(true, PlayModeTestHelpers.VillageRegionId, _belowVillageField, FirstDay, MorningMinute, null);
            yield return null;
            PlayModeTestHelpers.Capture(Path.Combine(directory, FilePrefix + "rim-village" + PngExtension), false);
        }

        [UnityTest]
        public IEnumerator Capture_FarmHouse_CatBehindIt()
        {
            string directory = RequireDirectory();
            Vector3Int screen = SmallScreen();
            yield return LoadWild(true, FarmId, _houseFront, FirstDay, MorningMinute, null);
            for (int x = 21; x <= 23; x++)
            {
                var cell = new Vector2Int(x, 5);
                yield return Shoot(screen, directory, "house-behind-" + x, () => StandAt(cell));
            }

            // 뒷벽에 붙어 선 자리 (몸의 반지름만큼만 떨어진다).
            float radius = PlayModeTestHelpers.FindLoadedAsset<CatGames.CatVillage.Data.ControlSettings>().BodyRadius;
            yield return Shoot(screen, directory, "house-behind-wall", () =>
            {
                StandAt(new Vector2Int(22, 5));
                Player.transform.position = World.CurrentRegion.GridToWorld(new Vector2(22.5f, 5f + radius), Player.transform.position.z);
            });
        }

        [UnityTest]
        public IEnumerator Capture_FarmHouse_WalkingThroughTheDoor()
        {
            string directory = RequireDirectory();
            yield return LoadWild(false, FarmId, _houseFront, FirstDay, MorningMinute, null);
            PhoneView view = PhoneView.Begin(PhoneView.SmallWidth, PhoneView.SmallHeight);
            try
            {
                yield return view.Settle(false);
                ReleaseStick();
                yield return null;
                HoldStick(Vector2.up);
                Region farm = World.CurrentRegion;
                yield return PlayModeTestHelpers.WaitUntil(
                    () => farm.WorldToGrid(Player.transform.position).y > DoorLine - BeforeDoor, "문턱 앞까지 걸음");
                view.SaveAsIs(PathOf(directory, "door-1-before", SmallScreen()));
                yield return PlayModeTestHelpers.WaitUntil(
                    () => World.CurrentRegion != farm || farm.WorldToCell(Player.transform.position) == _door, "문 칸에 듦");
                view.SaveAsIs(PathOf(directory, "door-2-inside", SmallScreen()));
                yield return PlayModeTestHelpers.WaitForRealSeconds(InsideSeconds);
                view.SaveAsIs(PathOf(directory, "door-3-fading", SmallScreen()));
                ReleaseStick();
                yield return PlayModeTestHelpers.WaitUntil(
                    () => World.CurrentRegion != null && World.CurrentRegion.Id == PlayModeTestHelpers.HomeRegionId && !World.IsTransitioning, "집에 듦");
            }
            finally
            {
                view.End();
            }
        }

        [UnityTest]
        public IEnumerator Capture_Weather_InTheSmallScreen()
        {
            string directory = RequireDirectory();
            foreach (KeyValuePair<string, int> day in new[]
            {
                new KeyValuePair<string, int>("weather-clear", FirstDay),
                new KeyValuePair<string, int>("weather-rain", PlayModeTestHelpers.FirstRainyDay),
                new KeyValuePair<string, int>("weather-snow", PlayModeTestHelpers.FirstSnowyDay),
            })
            {
                yield return LoadWild(true, FarmId, _houseFront, day.Value, MorningMinute, null);
                yield return Shoot(SmallScreen(), directory, day.Key, null);
            }
        }

        /// <summary>찍는 화면 셋: SE 가로, 노치 19.5:9, 4:3.</summary>
        public static IEnumerable<Vector3Int> Screens()
        {
            yield return SmallScreen();
            yield return new Vector3Int(PhoneView.WideWidth, PhoneView.WideHeight, 1);
            yield return new Vector3Int(TabletWidth, TabletHeight, 0);
        }

        private static Vector3Int SmallScreen()
        {
            return new Vector3Int(PhoneView.SmallWidth, PhoneView.SmallHeight, 0);
        }

        private static string RequireDirectory()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            return directory;
        }

        // 테두리를 볼 밭: 열린 밭의 네 모서리와 네 변, 안쪽에 맨흙·갈린 흙·젖은 흙·작물이 섞여 있다 (모서리의 작물 포함).
        private static string RimFieldJson(int level)
        {
            RectInt open = s_openField[level];
            int left = open.xMin;
            int right = open.xMax - 1;
            int bottom = open.yMin;
            int top = open.yMax - 1;
            int middleX = left + open.width / 2;
            int middleY = bottom + 1;
            return PlayModeTestHelpers.FarmLevelJson(
                level,
                0,
                PlayModeTestHelpers.PlotJson(FarmId, left, top, string.Empty, 0, 0),
                PlayModeTestHelpers.PlotJson(FarmId, left + 1, top, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, middleX, top, "Catnip", 2, 1),
                PlayModeTestHelpers.PlotJson(FarmId, right, top, "Catnip", 5, 1),
                PlayModeTestHelpers.PlotJson(FarmId, left, middleY, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, middleX, middleY, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, right, middleY, "Carrot", 3, 0),
                PlayModeTestHelpers.PlotJson(FarmId, left, bottom, "Carrot", 5, 0),
                PlayModeTestHelpers.PlotJson(FarmId, left + 2, bottom, string.Empty, 0, 0),
                PlayModeTestHelpers.PlotJson(FarmId, middleX, bottom, string.Empty, 0, 1),
                PlayModeTestHelpers.PlotJson(FarmId, right, bottom, string.Empty, 0, 1));
        }

        private static string PathOf(string directory, string name, Vector3Int screen)
        {
            string size = screen.x == PhoneView.SmallWidth ? "-se" : screen.x == TabletWidth ? "-tablet" : "-wide";
            return Path.Combine(directory, FilePrefix + name + size + PngExtension);
        }

        // 폰 화면으로 바꾸고 pose (있으면) 를 한 뒤, 꺾쇠가 자리를 잡으면 카메라를 맞춰 남긴다 (Save 가 카메라를 맞춘다).
        private static IEnumerator Shoot(Vector3Int screen, string directory, string name, Action pose)
        {
            PhoneView view = PhoneView.Begin(screen.x, screen.y);
            try
            {
                yield return view.Settle(screen.z != 0);
                pose?.Invoke();
                yield return null;
                yield return null;
                yield return null;
                view.Save(PathOf(directory, name, screen));
            }
            finally
            {
                view.End();
            }
        }
    }
}
