using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Audio;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Events;
using CatGames.Core.Settings;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 사건 → 소리 (M10e §2.5, §2.7). 실제 Game 씬의 소리 뿌리만 남기고 사건을 직접 낸다: 다른 주인이 듣고 하는 일이 소리에 섞이지 않는다.
    /// 실제 조작이 그 사건을 한 번 낸다는 것은 M10e S3 의 시험들이, 실제 흐름의 소리는 SoundFlowTests 가, 목소리는 VoiceSoundTests 가 본다.
    /// </summary>
    public sealed class EventSoundTests : SoundTestBase
    {
        private const string EggId = "Egg";
        private const string MilkId = "Milk";
        private const string AnyId = "Carrot";
        private const int Dawn = 360;
        private const int Noon = 720;
        private const float RefuseSeconds = 0.65f;
        private const float ChainBreakSeconds = 1.1f;

        private EventBus _bus;

        [TearDown]
        public void TearDown()
        {
            StopListening();
        }

        [UnityTest]
        public IEnumerator Moment_Published_PlaysItsSoundOnce()
        {
            yield return OpenAudioOnly();
            int springDay = DayIn(Season.Spring);
            var cases = new List<(string clip, Action publish)>
            {
                ("SFX_Farm_Till", () => _bus.Publish(new FieldWorked(ActionKind.Till, Vector3.zero))),
                ("SFX_Farm_Plant", () => _bus.Publish(new FieldWorked(ActionKind.Plant, Vector3.zero))),
                ("SFX_Farm_Water", () => _bus.Publish(new FieldWorked(ActionKind.Water, Vector3.zero))),
                ("SFX_Farm_Harvest", () => _bus.Publish(new FieldWorked(ActionKind.Harvest, Vector3.zero))),
                ("SFX_Forage_Pick", () => _bus.Publish(new ForagePicked(AnyId, Vector3.zero))),
                ("SFX_Atelier_Load", () => _bus.Publish(new StationUsed(ActionKind.Load, Vector3.zero))),
                ("SFX_Atelier_Collect", () => _bus.Publish(new StationUsed(ActionKind.Collect, Vector3.zero))),
                ("SFX_Fish_Cast", () => _bus.Publish(new FishingCast(Vector3.zero))),
                ("SFX_Fish_Bite", () => _bus.Publish(new FishBiting(Vector3.zero))),
                ("SFX_Fish_Catch", () => _bus.Publish(new FishCaught())),
                ("SFX_Fish_Escape", () => _bus.Publish(new FishEscaped())),
                ("SFX_Fish_Reel", () => _bus.Publish(new FishingReeled(Vector3.zero))),
                ("SFX_Heart_Pop", () => _bus.Publish(new AnimalTouched("Cow", Vector3.zero, true, true))),
                ("SFX_Heart_Pop", () => _bus.Publish(new AnimalTouched("Cow", Vector3.zero, false, true))),
                ("SFX_Ranch_Egg", () => _bus.Publish(new AnimalProductCollected("Chicken", EggId, Vector3.zero))),
                ("SFX_Ranch_Milk", () => _bus.Publish(new AnimalProductCollected("Cow", MilkId, Vector3.zero))),
                ("SFX_Pet_Pat", () => _bus.Publish(new PetPatted("Otter", Vector3.zero))),
                ("SFX_Heart_Pop", () => _bus.Publish(new PetNotice(PetNoticeKind.Liked, 1, 3))),
                ("SFX_Heart_Pop", () => _bus.Publish(new PetNotice(PetNoticeKind.Fed, 1, 3))),
                ("SFX_Jingle_Friend", () => _bus.Publish(new PetNotice(PetNoticeKind.Befriended, 0, 0))),
                ("SFX_Jingle_Friend", () => _bus.Publish(new PetNotice(PetNoticeKind.BefriendedHome, 0, 0))),
                ("SFX_Gift_Loved", () => _bus.Publish(new GiftReacted("Mochi", AnyId, GiftTaste.Loved))),
                ("SFX_Jingle_Friend", () => _bus.Publish(new FriendshipLevelRaised("Mochi", 1, 5))),
                ("SFX_Eat_Munch", () => _bus.Publish(new DishEaten())),
                ("SFX_Cook_Done", () => _bus.Publish(new DishCooked())),
                ("SFX_Craft_Done", () => _bus.Publish(new FurnitureCrafted())),
                ("SFX_Shop_Coin", () => _bus.Publish(new FurnitureBought())),
                ("SFX_Decor_Place", () => _bus.Publish(new DecorMoved(AnyId, Vector3.zero, true))),
                ("SFX_Decor_Take", () => _bus.Publish(new DecorMoved(AnyId, Vector3.zero, false))),
                ("SFX_Jingle_Big", () => _bus.Publish(new HomeExpanded())),
                ("SFX_Ship_Drop", () => _bus.Publish(new ProduceShipped(3))),
                ("SFX_Shop_Coin", () => _bus.Publish(new ShopBought(AnyId, 1))),
                ("SFX_Quest_Deliver", () => _bus.Publish(new QuestDelivered(2, 0, false))),
                ("SFX_Quest_Deliver", () => _bus.Publish(new QuestDelivered(0, 50, false))),
                ("SFX_Jingle_Big", () => _bus.Publish(new QuestDelivered(2, 50, true))),
                ("SFX_Work_Hire", () => _bus.Publish(new WorkerHired())),
                ("SFX_Work_Crate", () => _bus.Publish(new WorkCrateTaken(4))),
                ("SFX_Jingle_Big", () => _bus.Publish(new ExpansionLevelRaised(default, 1))),
                ("SFX_Almanac_New", () => _bus.Publish(new AlmanacItemDiscovered(AnyId))),
                ("SFX_Jingle_Big", () => _bus.Publish(new AlmanacRewardClaimed())),
                ("SFX_Festival_Chime", () => _bus.Publish(new FestivalNotice(FestivalNoticeKind.Eve, Season.Spring, 1))),
                ("SFX_Shop_Coin", () => _bus.Publish(new FestivalNotice(FestivalNoticeKind.Bought, Season.Spring, 1))),
                ("SFX_Jingle_Festival", () => _bus.Publish(new FestivalJudged(1, 4, 10))),
                ("SFX_Jingle_FestivalThanks", () => _bus.Publish(new FestivalJudged(2, 4, 5))),
                ("SFX_Jingle_Sleep", () => _bus.Publish(new SleepStarted(false))),
                ("SFX_Jingle_Sleep", () => _bus.Publish(new SleepStarted(true))),
                ("SFX_Jingle_Summary", () => _bus.Publish(new DaySummaryShown(Earned(30)))),
                ("SFX_Jingle_Summary", () => _bus.Publish(new DaySummaryShown(Away(30, 0)))),
                ("SFX_Jingle_Summary", () => _bus.Publish(new DaySummaryShown(Away(0, 2)))),
                ("SFX_Jingle_Morning_Spring", () => _bus.Publish(new DayShown(DayShownKind.Slept, springDay, Dawn))),
                ("SFX_Jingle_Morning_Summer", () => _bus.Publish(new DayShown(DayShownKind.Slept, DayIn(Season.Summer), Dawn))),
                ("SFX_Jingle_Morning_Autumn", () => _bus.Publish(new DayShown(DayShownKind.Slept, DayIn(Season.Autumn), Dawn))),
                ("SFX_Jingle_Morning_Winter", () => _bus.Publish(new DayShown(DayShownKind.Slept, DayIn(Season.Winter), Dawn))),
                ("SFX_Jingle_Morning_Spring", () => _bus.Publish(new DayShown(DayShownKind.Away, springDay, Noon))),
                ("SFX_Jingle_Morning_Spring", () => _bus.Publish(new DayShown(DayShownKind.Entered, springDay, Dawn + 30))),
                ("SFX_UI_Open", () => _bus.Publish(new WindowToggled(true))),
                ("SFX_UI_Close", () => _bus.Publish(new WindowToggled(false))),
                ("SFX_UI_Tap", () => _bus.Publish(new ButtonPressed(ButtonKind.Tap))),
                ("SFX_UI_Page", () => _bus.Publish(new ButtonPressed(ButtonKind.Page))),
                ("SFX_UI_Tap", () => _bus.Publish(new EatConfirmNeeded())),
                ("SFX_UI_Tap", () => _bus.Publish(new ShipConfirmChanged(6))),
                ("SFX_Heart_Pop", () => _bus.Publish(new VolumeChanged(VolumeKind.Sfx, 0.8f))),
                ("SFX_UI_Tap", () => _bus.Publish(new VolumeChanged(VolumeKind.Music, 0.8f))),
                ("SFX_Map_Travel", () => _bus.Publish(new MapRegionPicked())),
            };

            foreach ((string clip, Action publish) in cases)
            {
                yield return Settle();
                ClearPlayed();
                publish();
                yield return Settle();
                AssertPlayed(clip);
            }
        }

        [UnityTest]
        public IEnumerator Refusal_OfEveryKind_PlaysSoftNoAndKeepsItsInterval()
        {
            yield return OpenAudioOnly();
            Action[] refusals =
            {
                () => _bus.Publish(new InventoryFull()),
                () => _bus.Publish(new SeedOutOfSeason()),
                () => _bus.Publish(new StationIngredientMissing("CheeseVat")),
                () => _bus.Publish(new StationBusy("CheeseVat", 1)),
                () => _bus.Publish(new PlacementBlocked()),
                () => _bus.Publish(new FestivalNotice(FestivalNoticeKind.NoTickets, Season.Spring, 0)),

                // 눌렀는데 할 것이 없어 안내만 뜨는 일 (S10b)
                () => _bus.Publish(new ProduceShipped(0)),
                () => _bus.Publish(new QuestDelivered(0, 0, false)),
                () => _bus.Publish(new FestivalNotice(FestivalNoticeKind.Next, Season.Spring, 1)),
                () => _bus.Publish(new FestivalNotice(FestivalNoticeKind.OpensAt, Season.Spring, 600)),
                () => _bus.Publish(new FestivalNotice(FestivalNoticeKind.Over, Season.Spring, 0)),
            };

            foreach (Action refuse in refusals)
            {
                yield return PlayModeTestHelpers.WaitForRealSeconds(RefuseSeconds);
                ClearPlayed();
                refuse();
                yield return Settle();

                // 0.6초 안의 다음 거절은 조용하다
                refuse();
                yield return Settle();
                AssertPlayed("SFX_UI_SoftNo");
            }
        }

        [UnityTest]
        public IEnumerator QuietMoment_Published_PlaysNothing()
        {
            yield return OpenAudioOnly();
            int day = DayIn(Season.Spring);
            Action[] quiet =
            {
                // 대상 꺾쇠와 시계
                () => _bus.Publish(new ActionOfferChanged(ActionKind.Harvest)),
                () => _bus.Publish(new ActionOfferChanged(ActionKind.None)),
                () => _bus.Publish(new ClockChanged(day, 610)),
                () => _bus.Publish(new DayStarted(day, Earned(10), false)),

                // 그 일을 한 주인의 사건이 소리를 낸다
                () => _bus.Publish(new ItemAdded(AnyId, 1)),
                () => _bus.Publish(new ItemSpent(AnyId, 1)),
                () => _bus.Publish(new CoinsChanged(10)),
                () => _bus.Publish(new FedChanged(true)),
                () => _bus.Publish(new AlreadyFed()),

                // 목소리의 몫 (VoiceSoundTests)
                () => _bus.Publish(new AnimalTouched("Cow", Vector3.zero, false, false)),
                () => _bus.Publish(new PetNotice(PetNoticeKind.Hungry, 0, 0)),
                () => _bus.Publish(new PetNotice(PetNoticeKind.Sulking, 0, 0)),
                () => _bus.Publish(new PetNotice(PetNoticeKind.NotFood, 0, 0)),
                () => _bus.Publish(new PetNotice(PetNoticeKind.AlreadyFed, 0, 0)),
                () => _bus.Publish(new PetNotice(PetNoticeKind.Follows, 0, 0)),
                () => _bus.Publish(new PetNotice(PetNoticeKind.Stays, 0, 0)),
                () => _bus.Publish(new GiftReacted("Mochi", AnyId, GiftTaste.Neutral)),
                () => _bus.Publish(new GiftReacted("Mochi", AnyId, GiftTaste.Liked)),

                // 번 것이 없는 정산 (밤마다 오는 일꾼의 것은 세지 않는다), 받을 것 없이 비운 날들, 한낮의 이어하기
                () => _bus.Publish(new DaySummaryShown(Earned(0))),
                () => _bus.Publish(new DaySummaryShown(BroughtOvernight(3))),
                () => _bus.Publish(new DaySummaryShown(Away(0, 0))),
                () => _bus.Publish(new DayShown(DayShownKind.Entered, day, Dawn + 31)),
                () => _bus.Publish(new DayShown(DayShownKind.Entered, day, Noon)),
            };

            for (int i = 0; i < quiet.Length; i++)
            {
                ClearPlayed();
                quiet[i]();
                yield return Settle();
                Assert.IsEmpty(PlayedClips, i + " 번째의 조용한 순간에 소리가 났다");
            }
        }

        [UnityTest]
        public IEnumerator BigJingle_WhenAnotherStarts_FadesOut()
        {
            yield return OpenAudioOnly();
            Board.Request(SoundId.JingleBig);
            yield return Settle();
            Assert.IsTrue(IsSounding("SFX_Jingle_Big"), "전제: 큰 징글이 난다");

            // 중간 소리는 큰 징글을 거두지 않는다
            Board.Request(SoundId.CraftDone);
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.JingleCutSeconds + SettleSeconds);
            Assert.IsTrue(IsSounding("SFX_Jingle_Big"), "중간 소리가 큰 징글을 끊었다");

            Board.Request(SoundId.JingleFriend);
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.JingleCutSeconds + SettleSeconds);
            Assert.IsFalse(IsSounding("SFX_Jingle_Big"), "큰 징글 둘이 겹쳐 난다");
            Assert.IsTrue(IsSounding("SFX_Jingle_Friend"), "새 징글까지 끊겼다");
        }

        [UnityTest]
        public IEnumerator Door_OnlyWhenWalkedThrough_Plays()
        {
            yield return OpenAudioOnly();

            // 씬은 농장(바깥)에서 시작했다
            yield return Enter("Village", false, null);
            yield return Enter("Home", true, "SFX_Door_Open");
            yield return Enter("Farm", false, "SFX_Door_Close");
            yield return Enter("Home", true, "SFX_Door_Open");

            // 지도로 건너가면 휙만 난다
            _bus.Publish(new MapRegionPicked());
            yield return Settle();
            yield return Enter("Farm", false, null);

            // 잠이 옮겨 놓은 집은 문이 아니다. 아침이 보이고 나면 다시 문이다
            _bus.Publish(new DayEnded(Earned(0)));
            yield return Enter("Home", true, null);
            _bus.Publish(new DayShown(DayShownKind.Slept, DayIn(Season.Spring), Dawn));
            yield return Settle();
            yield return Enter("Farm", false, "SFX_Door_Close");
        }

        [UnityTest]
        public IEnumerator Hotbar_WhenSelectionMoves_PlaysSelectOnce()
        {
            yield return OpenAudioOnly();
            _bus.Publish(new HotbarSelectionChanged(5));
            yield return Settle();
            ClearPlayed();

            _bus.Publish(new HotbarSelectionChanged(5));
            yield return Settle();
            Assert.IsEmpty(PlayedClips, "고른 칸이 그대로인데 소리가 났다");

            _bus.Publish(new HotbarSelectionChanged(6));
            yield return Settle();
            AssertPlayed("SFX_UI_Select");
        }

        [UnityTest]
        public IEnumerator Hotbar_SelectionMovedWhileTheDayTurns_IsSilent_AndTheMorningSelectionSoundsAgain()
        {
            // M10h S8: 첫 밤에 선물을 골라 두는 것은 손이 고른 것이 아니다. 검은 막 뒤에서 고르는 소리가 났다.
            yield return OpenAudioOnly();
            _bus.Publish(new HotbarSelectionChanged(5));
            yield return Settle();
            _bus.Publish(new DayEnded(Earned(0)));
            yield return Settle();
            ClearPlayed();

            _bus.Publish(new HotbarSelectionChanged(0));
            yield return Settle();
            CollectionAssert.DoesNotContain(PlayedClips, "SFX_UI_Select", "날이 넘어가는 동안 고르는 소리가 났다");

            // 아침이 보인 뒤 손이 옮기면 다시 난다. 밤사이 옮겨진 칸을 기억하고 있어, 같은 칸을 다시 알리는 것에는 나지 않는다.
            _bus.Publish(new DayShown(DayShownKind.Slept, DayIn(Season.Spring), Dawn));
            yield return Settle();
            ClearPlayed();
            _bus.Publish(new HotbarSelectionChanged(0));
            yield return Settle();
            CollectionAssert.DoesNotContain(PlayedClips, "SFX_UI_Select", "밤사이 옮겨진 칸을 다시 알렸을 뿐인데 소리가 났다");
            _bus.Publish(new HotbarSelectionChanged(3));
            yield return Settle();
            AssertPlayed("SFX_UI_Select");
        }

        [UnityTest]
        public IEnumerator DayTurn_EndedWithoutAMorning_SoundsAgainOnceControlsUnlock()
        {
            // M10h S8d: 정산까지 가지 못한 밤 (흐름이 예외로 끝났다) 에는 아침의 알림이 오지 않는다. 다음 아침까지 문도 고르는 소리도 없었다.
            yield return OpenAudioOnly();
            _bus.Publish(new HotbarSelectionChanged(5));
            yield return Enter("Home", true, "SFX_Door_Open");

            // 평소의 밤과 같은 순서다: 조작이 잠기고, 하루가 끝난다. 잠긴 동안의 지역 바뀜과 고른 칸의 바뀜은 여전히 조용하다.
            _bus.Publish(new ControlsLockChanged(true));
            _bus.Publish(new DayEnded(Earned(0)));
            yield return Settle();
            ClearPlayed();
            yield return Enter("Farm", false, null);
            yield return Enter("Home", true, null);
            _bus.Publish(new HotbarSelectionChanged(0));
            yield return Settle();
            Assert.IsEmpty(PlayedClips, "날이 넘어가는 동안 문이나 고르는 소리가 났다");

            // 아침의 알림 없이 조작만 풀렸다. 그 뒤의 문과 고르기는 손이 한 일이다.
            _bus.Publish(new ControlsLockChanged(false));
            yield return Settle();
            Assert.IsEmpty(PlayedClips, "조작이 풀린 것만으로 소리가 났다");
            yield return Enter("Farm", false, "SFX_Door_Close");
            ClearPlayed();
            _bus.Publish(new HotbarSelectionChanged(3));
            yield return Settle();
            AssertPlayed("SFX_UI_Select");

            // 축제 전날의 종도 돌아온다 (씬에 들어올 때의 아침 징글이 아직 나고 있으면 그 끝에 이어 난다).
            ClearPlayed();
            _bus.Publish(new FestivalNotice(FestivalNoticeKind.Eve, Season.Spring, 1));
            yield return PlayModeTestHelpers.WaitUntil(() => PlayedClips.Count > 0, "축제 전날의 종");
            AssertPlayed("SFX_Festival_Chime");
        }

        [UnityTest]
        public IEnumerator Chain_WithinASecond_ClimbsThenSwaysNearTheTop()
        {
            yield return OpenAudioOnly();

            // 거두다가 주워도 이어진다. 꼭대기에 닿은 뒤로는 위의 세 음을 오르내린다
            for (int i = 0; i < 11; i++)
            {
                if (i == 3)
                {
                    _bus.Publish(new ForagePicked(AnyId, Vector3.zero));
                }
                else
                {
                    _bus.Publish(new FieldWorked(ActionKind.Harvest, Vector3.zero));
                }

                yield return Settle();
            }

            CollectionAssert.AreEqual(
                new[]
                {
                    "SFX_Farm_Harvest_01", "SFX_Farm_Harvest_02", "SFX_Farm_Harvest_03", "SFX_Forage_Pick_04",
                    "SFX_Farm_Harvest_05", "SFX_Farm_Harvest_06", "SFX_Farm_Harvest_05", "SFX_Farm_Harvest_04",
                    "SFX_Farm_Harvest_05", "SFX_Farm_Harvest_06", "SFX_Farm_Harvest_05",
                },
                PlayedClips);

            // 쉬면 처음으로 돌아온다
            yield return PlayModeTestHelpers.WaitForRealSeconds(ChainBreakSeconds);
            ClearPlayed();
            _bus.Publish(new FieldWorked(ActionKind.Harvest, Vector3.zero));
            yield return Settle();
            CollectionAssert.AreEqual(new[] { "SFX_Farm_Harvest_01" }, PlayedClips);
        }

        [UnityTest]
        public IEnumerator SameFrame_WithSeveralSounds_PlaysTheHighestTierOnly()
        {
            yield return OpenAudioOnly();

            // 아주 좋아하는 선물이 하트 단계를 올린다
            _bus.Publish(new FriendshipLevelRaised("Mochi", 1, 5));
            _bus.Publish(new GiftReacted("Mochi", AnyId, GiftTaste.Loved));
            yield return Settle();
            AssertPlayed("SFX_Jingle_Friend");

            // 도감의 반짝은 덧붙는다. 둘을 새로 만나도 반짝은 하나다
            ClearPlayed();
            _bus.Publish(new AlmanacItemDiscovered(AnyId));
            _bus.Publish(new AlmanacItemDiscovered(EggId));
            _bus.Publish(new FishCaught());
            yield return Settle();
            Assert.AreEqual(2, PlayedClips.Count, string.Join(", ", PlayedClips));
            StringAssert.StartsWith("SFX_Fish_Catch", PlayedClips[0]);
            StringAssert.StartsWith("SFX_Almanac_New", PlayedClips[1]);

            // 거두다 가방이 찼다: 거둔 소리가 이긴다
            ClearPlayed();
            _bus.Publish(new FieldWorked(ActionKind.Harvest, Vector3.zero));
            _bus.Publish(new InventoryFull());
            yield return Settle();
            AssertPlayed("SFX_Farm_Harvest");
        }

        [UnityTest]
        public IEnumerator Press_WithItsResult_PlaysOnlyTheResult()
        {
            yield return OpenAudioOnly();

            // 그 자리에서 창이 뜬다
            _bus.Publish(new ButtonPressed(ButtonKind.Tap));
            _bus.Publish(new WindowToggled(true));
            yield return Settle();
            AssertPlayed("SFX_UI_Open");

            // 확인 창은 답을 누른 다음 프레임에 닫힌다
            ClearPlayed();
            _bus.Publish(new ButtonPressed(ButtonKind.Tap));
            yield return null;
            _bus.Publish(new WindowToggled(false));
            yield return Settle();
            AssertPlayed("SFX_UI_Close");

            // 사기 단추
            ClearPlayed();
            _bus.Publish(new ShopBought(AnyId, 1));
            _bus.Publish(new ButtonPressed(ButtonKind.Tap));
            yield return Settle();
            AssertPlayed("SFX_Shop_Coin");

            // 지도의 휙 뒤에 닫히는 창
            ClearPlayed();
            _bus.Publish(new ButtonPressed(ButtonKind.Tap));
            _bus.Publish(new MapRegionPicked());
            yield return null;
            _bus.Publish(new WindowToggled(false));
            yield return Settle();
            AssertPlayed("SFX_Map_Travel");
        }

        [UnityTest]
        public IEnumerator RapidWork_KeepsVoicesWithinTheCue()
        {
            yield return OpenAudioOnly();
            Sounds.StopAllSounds();
            int limit = Board.Audio.Get(SoundId.FarmWater).GetCue(0).MaxVoices;
            int most = 0;
            for (int i = 0; i < 12; i++)
            {
                _bus.Publish(new FieldWorked(ActionKind.Water, Vector3.zero));
                yield return PlayModeTestHelpers.WaitForRealSeconds(0.06f);
                yield return null;
                most = Mathf.Max(most, Sounds.ActiveVoices);
            }

            Assert.Greater(PlayedClips.Count, limit, "전제: 자리의 수보다 많이 틀었다");
            Assert.LessOrEqual(most, limit, "같은 소리가 제 수보다 많이 겹쳤다");
        }

        [UnityTest]
        public IEnumerator Morning_AfterSleepAndSummary_FadesThemOut()
        {
            yield return OpenAudioOnly();
            Sounds.StopAllSounds();
            _bus.Publish(new SleepStarted(false));
            yield return Settle();
            _bus.Publish(new DaySummaryShown(Earned(40)));
            yield return Settle();
            Assert.AreEqual(2, Sounds.ActiveVoices, "정산이 자장가 위에 얹히지 않았다");

            // 자장가는 끊기지 않고 크게 물러난다
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.JingleCutSeconds);
            float full = Board.Audio.Get(SoundId.JingleSleep).GetCue(0).Volume;
            Assert.AreEqual(full * Board.Audio.DayJingleUnderScale, VolumeOf("SFX_Jingle_Sleep"), 0.01f, "정산 밑의 자장가");
            Assert.AreEqual(Board.Audio.Get(SoundId.JingleSummary).GetCue(0).Volume, VolumeOf("SFX_Jingle_Summary"), 0.01f, "정산");

            _bus.Publish(new DayShown(DayShownKind.Slept, DayIn(Season.Spring), Dawn));
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.JingleCutSeconds + 0.3f);
            Assert.AreEqual(1, Sounds.ActiveVoices, "아침이 왔는데 앞의 징글이 남아 있다");
            CollectionAssert.AreEqual(
                new[] { "SFX_Jingle_Sleep", "SFX_Jingle_Summary", "SFX_Jingle_Morning_Spring" }, PlayedClips);
        }

        [UnityTest]
        public IEnumerator EveChime_OnTheMorning_WaitsForTheJingleToEnd()
        {
            yield return OpenAudioOnly();
            int day = DayIn(Season.Spring);
            float jingle = Board.Audio.Get(SoundId.JingleMorningSpring).GetCue(0).GetClip(0).length;
            var eve = new FestivalNotice(FestivalNoticeKind.Eve, Season.Spring, 1);
            _bus.Publish(new DayShown(DayShownKind.Slept, day, Dawn));
            _bus.Publish(eve);
            yield return PlayModeTestHelpers.WaitForRealSeconds(jingle - 0.3f);
            AssertPlayed("SFX_Jingle_Morning_Spring");
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.6f);
            CollectionAssert.AreEqual(new[] { "SFX_Jingle_Morning_Spring", "SFX_Festival_Chime" }, PlayedClips);

            // 기다리는 사이 하루가 끝났으면 어제의 종은 나지 않는다
            ClearPlayed();
            _bus.Publish(new DayShown(DayShownKind.Slept, day, Dawn));
            _bus.Publish(eve);
            yield return Settle();
            _bus.Publish(new DayEnded(Earned(0)));
            yield return PlayModeTestHelpers.WaitForRealSeconds(jingle + 0.3f);
            AssertPlayed("SFX_Jingle_Morning_Spring");
        }

        [UnityTest]
        public IEnumerator Music_UnderRewards_MakesRoomByTier()
        {
            yield return OpenAudioOnly();
            Assert.AreEqual(1f, Sounds.MusicDip, 0.001f, "전제: 비켜 준 것이 없다");

            _bus.Publish(new FieldWorked(ActionKind.Till, Vector3.zero));
            yield return Settle();
            Assert.AreEqual(1f, Sounds.MusicDip, 0.001f, "손일에 음악이 비켰다");

            _bus.Publish(new DishCooked());
            yield return Settle();
            Assert.AreEqual(Board.Audio.MidDipScale, Sounds.MusicDip, 0.01f, "중간 층");

            _bus.Publish(new HomeExpanded());
            yield return Settle();
            Assert.AreEqual(Board.Audio.BigDipScale, Sounds.MusicDip, 0.01f, "큰 층");
        }

        [UnityTest]
        public IEnumerator EffectVolume_AtZero_IsSilentAndMusicVolumeDoesNotTouchIt()
        {
            yield return OpenAudioOnly();
            DeviceSettings settings = Services.Get<DeviceSettings>();
            settings.SetMusicVolume(0f);
            _bus.Publish(new FieldWorked(ActionKind.Till, Vector3.zero));
            yield return Settle();
            Assert.Greater(PlayedVolumes[0], 0f, "음악을 껐는데 효과음이 꺼졌다");

            settings.SetSfxVolume(0f);
            ClearPlayed();
            _bus.Publish(new FieldWorked(ActionKind.Till, Vector3.zero));
            _bus.Publish(new AlmanacItemDiscovered(AnyId));
            yield return Settle();
            Assert.IsNotEmpty(PlayedVolumes);
            Assert.IsTrue(PlayedVolumes.All(volume => volume <= 0f), "효과음 음량이 0 인데 소리가 났다");

            // 들리지 않는 보상에 곡만 작아졌다 돌아오지 않는다
            ClearPlayed();
            _bus.Publish(new DishCooked());
            yield return Settle();
            Assert.AreEqual(1f, Sounds.MusicDip, "들리지 않는 중간 소리에 곡이 물러났다");
            _bus.Publish(new HomeExpanded());
            yield return Settle();
            Assert.AreEqual(1f, Sounds.MusicDip, "들리지 않는 큰 소리에 곡이 물러났다");
            Assert.AreEqual(2, PlayedClips.Count, "전제: 둘 다 틀었다");
        }

        [UnityTest]
        public IEnumerator SoundPath_WhenWarm_DoesNotAllocate()
        {
            yield return OpenAudioOnly();
            StopListening();
            var pickAndPlay = (Action)Delegate.CreateDelegate(typeof(Action), Board, "LateUpdate");
            int day = DayIn(Season.Spring);
            DaySummary summary = Earned(30);
            TestDelegate moments = () =>
            {
                _bus.Publish(new FieldWorked(ActionKind.Till, Vector3.zero));
                pickAndPlay();
                _bus.Publish(new FieldWorked(ActionKind.Harvest, Vector3.zero));
                _bus.Publish(new AlmanacItemDiscovered(AnyId));
                pickAndPlay();
                _bus.Publish(new AnimalProductCollected("Chicken", EggId, Vector3.zero));
                pickAndPlay();
                _bus.Publish(new DishCooked());
                pickAndPlay();
                _bus.Publish(new HomeExpanded());
                pickAndPlay();
                _bus.Publish(new InventoryFull());
                pickAndPlay();
                _bus.Publish(new ButtonPressed(ButtonKind.Tap));
                pickAndPlay();
                _bus.Publish(new HotbarSelectionChanged(1));
                _bus.Publish(new HotbarSelectionChanged(2));
                pickAndPlay();
                _bus.Publish(new SleepStarted(false));
                pickAndPlay();
                _bus.Publish(new DaySummaryShown(summary));
                pickAndPlay();
                _bus.Publish(new DayShown(DayShownKind.Slept, day, Dawn));
                pickAndPlay();
            };

            moments();
            yield return Settle();
            Assert.That(moments, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator Clips_AllLoaded_StayInsideTheMemoryBudget()
        {
            yield return OpenAudioOnly();
            const long budget = 20L * 1024 * 1024;
            var clips = new HashSet<AudioClip>();
            AudioSetAsset audio = Board.Audio;
            for (int i = 0; i < audio.SoundCount; i++)
            {
                SoundEntry entry = audio.Get((SoundId)i);
                for (int step = 0; step < entry.CueCount; step++)
                {
                    SoundCue cue = entry.GetCue(step);
                    for (int clip = 0; clip < cue.ClipCount; clip++)
                    {
                        clips.Add(cue.GetClip(clip));
                    }
                }
            }

            for (int i = 0; i < audio.CatVoiceCount; i++)
            {
                foreach (CatVoiceId id in Enum.GetValues(typeof(CatVoiceId)))
                {
                    SoundCue cue = audio.GetCatVoice(i).Voice.Get(id);
                    for (int clip = 0; clip < cue.ClipCount; clip++)
                    {
                        clips.Add(cue.GetClip(clip));
                    }
                }
            }

            long effects = clips.Sum(MemoryOf);

            // 환경음은 쓰는 동안만 실린다. 가장 많을 때는 바탕 둘이 넘어가는 중에 웅성거림과 물이 함께 날 때다. 곡은 디스크에서 흘려 읽는다
            MusicSettings music = audio.Music;
            var beds = new List<long>();
            long places = 0L;
            for (int i = 1; i <= music.AmbienceCount; i++)
            {
                var id = (AmbienceId)i;
                AudioClip clip = music.GetAmbience(id);
                bool wasLoaded = clip.loadState == AudioDataLoadState.Loaded;
                clip.LoadAudioData();
                yield return PlayModeTestHelpers.WaitUntil(() => clip.loadState == AudioDataLoadState.Loaded, clip.name + " 을 읽음");
                if (id == AmbienceId.Festival || id == AmbienceId.Water)
                {
                    places += MemoryOf(clip);
                }
                else
                {
                    beds.Add(MemoryOf(clip));
                }

                if (!wasLoaded)
                {
                    clip.UnloadAudioData();
                }
            }

            long backdrop = places + beds.OrderByDescending(bytes => bytes).Take(2).Sum();
            for (int i = 1; i <= music.SongCount; i++)
            {
                backdrop += MemoryOf(music.GetSong((SongId)i));
            }

            Debug.Log("[EventSoundTests] clips " + clips.Count + ", effects " + effects / 1024 + " KB, backdrop " + backdrop / 1024
                + " KB (beds " + string.Join(" ", beds.Select(bytes => bytes / 1024)) + ")");
            Assert.Less(effects + backdrop, budget, "소리의 메모리가 예산을 넘는다");
        }

        private IEnumerator Enter(string regionId, bool isIndoor, string expected)
        {
            ClearPlayed();
            _bus.Publish(new RegionEntered(regionId, isIndoor));
            yield return Settle();
            if (expected == null)
            {
                Assert.IsEmpty(PlayedClips, regionId + " 에 들 때 소리가 났다");
            }
            else
            {
                AssertPlayed(expected);
            }
        }

        private bool IsSounding(string clip)
        {
            return Sounds.GetComponents<AudioSource>().Any(source => source.isPlaying && source.clip != null && source.clip.name == clip);
        }

        private float VolumeOf(string clip)
        {
            return Sounds.GetComponents<AudioSource>().First(source => source.isPlaying && source.clip != null && source.clip.name == clip).volume;
        }

        private static long MemoryOf(AudioClip clip)
        {
            return UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(clip);
        }

        // 효과음의 표만 본다: 목소리는 떼어 낸다 (VoiceSoundTests 가 함께 본다)
        private IEnumerator OpenAudioOnly()
        {
            yield return OpenAudioRoot();
            Object.Destroy(Board.GetComponent<EventVoices>());
            yield return null;
            _bus = Services.Get<EventBus>();
        }

        private int DayIn(Season season)
        {
            for (int day = 1; ; day++)
            {
                if (Seasons.GetSeason(day) == season)
                {
                    return day;
                }
            }
        }

        private void AssertPlayed(string clip)
        {
            Assert.AreEqual(1, PlayedClips.Count, clip + " 하나여야 한다: " + string.Join(", ", PlayedClips));

            // 이름이 같거나 변형의 번호만 더 붙는다. 앞머리만 보면 1등의 징글 자리에 참가의 징글이 나도 모른다
            StringAssert.IsMatch("^" + clip + "(_[0-9]+)?$", PlayedClips[0]);
        }

        private static DaySummary Away(int coins, int brought)
        {
            DaySummary summary = DaySummary.CreateAway(1, 600, 2);
            summary.SetItemsBrought(brought);
            if (coins > 0)
            {
                summary.AddCoinsEarned(coins);
            }

            return summary;
        }

        private static DaySummary BroughtOvernight(int brought)
        {
            DaySummary summary = Earned(0);
            summary.SetItemsBrought(brought);
            return summary;
        }

        private static DaySummary Earned(int coins)
        {
            var summary = new DaySummary(1, 1200, false);
            if (coins > 0)
            {
                summary.AddCoinsEarned(coins);
            }

            return summary;
        }
    }
}
