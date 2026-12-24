using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 사건 → 목소리 (M10e §2.6) 와 한 입의 규칙: 한 번에 한 소리, 쉬는 시간, 효과음과의 겹침.
    /// 실제 Game 씬의 소리 뿌리만 남기고 사건을 직접 낸다 (EventSoundTests 와 같다). 월드를 보고 내는 소리는 WorldSoundTests 가 본다.
    /// </summary>
    public sealed class VoiceSoundTests : SoundTestBase
    {
        private const string AnyId = "Carrot";
        private const string OtterId = "Otter";
        private const string SparrowId = "Sparrow";
        private const string SquirrelId = "Squirrel";
        private const string CowId = "Cow";
        private const string ChickenId = "Chicken";
        private const int Night = 1260;
        private const float VolumeTolerance = 0.001f;

        private EventBus _bus;

        [TearDown]
        public void TearDown()
        {
            StopListening();
        }

        [UnityTest]
        public IEnumerator Moment_Published_IsAnsweredByItsMouth()
        {
            yield return OpenVoices();

            // 함께 나는 효과음까지 적는다: 하트와 음메처럼 얹히는 것과, 목소리 혼자인 것이 다르다
            var cases = new List<(string[] clips, Action publish)>
            {
                (new[] { "SFX_Mochi_Meow" }, () => _bus.Publish(new GiftReacted(MochiId, AnyId, GiftTaste.Neutral))),
                (new[] { "SFX_Nabi_Happy" }, () => _bus.Publish(new GiftReacted(NabiId, AnyId, GiftTaste.Liked))),
                (new[] { "SFX_Kkami_Happy" }, () => _bus.Publish(new GiftReacted(KkamiId, AnyId, GiftTaste.Liked))),
                (new[] { "SFX_Hero_Happy" }, () => _bus.Publish(new AlreadyFed())),
                (new[] { "SFX_Cow_Moo", "SFX_Heart_Pop" }, () => _bus.Publish(new AnimalTouched(CowId, Vector3.zero, true, true))),
                (new[] { "SFX_Cow_Moo" }, () => _bus.Publish(new AnimalTouched(CowId, Vector3.zero, false, false))),
                (new[] { "SFX_Chicken_Cluck" }, () => _bus.Publish(new AnimalTouched(ChickenId, Vector3.zero, false, false))),
                (new[] { "SFX_Otter_Happy", "SFX_Pet_Pat" }, () => _bus.Publish(new PetPatted(OtterId, Vector3.zero))),
                (new[] { "SFX_Sparrow_Happy", "SFX_Heart_Pop" }, () => _bus.Publish(Notice(PetNoticeKind.Fed, SparrowId))),
                (new[] { "SFX_Squirrel_Happy", "SFX_Heart_Pop" }, () => _bus.Publish(Notice(PetNoticeKind.Liked, SquirrelId))),
                (new[] { "SFX_Otter_Happy" }, () => _bus.Publish(Notice(PetNoticeKind.Follows, OtterId))),
                (new[] { "SFX_Sparrow_Happy" }, () => _bus.Publish(Notice(PetNoticeKind.Stays, SparrowId))),
                (new[] { "SFX_Squirrel_Happy" }, () => _bus.Publish(Notice(PetNoticeKind.AlreadyFed, SquirrelId))),
                (new[] { "SFX_Otter_Beg" }, () => _bus.Publish(Notice(PetNoticeKind.Hungry, OtterId))),
                (new[] { "SFX_Sparrow_Sulk" }, () => _bus.Publish(Notice(PetNoticeKind.Sulking, SparrowId))),
                (new[] { "SFX_Squirrel_Huff" }, () => _bus.Publish(Notice(PetNoticeKind.NotFood, SquirrelId))),

                // 하트의 수를 알리는 것은 쓰다듬기와 함께 온다. 목소리는 쓰다듬기에서만 난다
                (new string[0], () => _bus.Publish(Notice(PetNoticeKind.Hearts, OtterId))),
            };

            foreach ((string[] clips, Action publish) in cases)
            {
                yield return WaitForRest();
                ClearPlayed();
                publish();
                yield return Settle();
                AssertPlayed(clips);
            }
        }

        [UnityTest]
        public IEnumerator Delayed_VoicesFollowTheirSound()
        {
            yield return OpenVoices();
            _bus.Publish(new SleepStarted(false));
            yield return Settle();
            AssertPlayed("SFX_Jingle_Sleep");
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.SleepVoiceDelay);
            yield return Settle();
            AssertPlayed("SFX_Jingle_Sleep", "SFX_Hero_Yawn");

            ClearPlayed();
            _bus.Publish(Notice(PetNoticeKind.Befriended, OtterId));
            yield return Settle();
            AssertPlayed("SFX_Jingle_Friend");
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.FriendVoiceDelay);
            yield return Settle();
            AssertPlayed("SFX_Jingle_Friend", "SFX_Otter_Happy");
        }

        [UnityTest]
        public IEnumerator Eating_AnswersOnlySometimes()
        {
            yield return OpenVoices();
            int answers = 0;
            const int meals = 12;
            for (int i = 0; i < meals; i++)
            {
                yield return WaitForRest();
                ClearPlayed();
                _bus.Publish(new DishEaten());
                yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.EatVoiceDelay);
                yield return Settle();
                Assert.IsTrue(PlayedClips[0].StartsWith("SFX_Eat_Munch", StringComparison.Ordinal), "먹는 소리가 먼저다");
                answers += PlayedClips.Count(clip => clip.StartsWith("SFX_Hero_Happy", StringComparison.Ordinal));
            }

            // 반반이라 모두 같을 확률은 2 / 4096 이다
            Assert.That(answers, NUnit.Framework.Is.InRange(1, meals - 1), "먹을 때마다 같다");
        }

        [UnityTest]
        public IEnumerator Talk_ByDayAndNight_ChangesTheVoice()
        {
            yield return OpenVoices();
            _bus.Publish(new ClockChanged(1, Night - 1));
            _bus.Publish(new TalkRequested(MochiId));

            // 말을 걸면 창이 뜬다. 여는 소리 대신 고양이가 답한다
            _bus.Publish(new WindowToggled(true));
            yield return Settle();
            Assert.AreEqual(1, PlayedClips.Count, string.Join(", ", PlayedClips));
            StringAssert.IsMatch("^SFX_Mochi_(Trill|Meow)", PlayedClips[0]);
            Assert.AreEqual(
                CueVolume(MochiId, CatVoiceId.Trill) * Board.Audio.CatVoiceScale, PlayedVolumes[0], VolumeTolerance, "마을의 울음 크기");

            ClearPlayed();
            _bus.Publish(new ClockChanged(1, Night));
            _bus.Publish(new TalkRequested(NabiId));
            yield return Settle();
            AssertPlayed("SFX_Nabi_Yawn");
        }

        [UnityTest]
        public IEnumerator Talk_WithShyCat_LetsTheWindowAnswerWhenSilent()
        {
            yield return OpenVoices();
            int silent = 0;
            const int talks = 14;
            for (int i = 0; i < talks; i++)
            {
                yield return WaitForRest();
                ClearPlayed();
                _bus.Publish(new TalkRequested(KkamiId));
                _bus.Publish(new WindowToggled(true));
                yield return Settle();
                Assert.AreEqual(1, PlayedClips.Count, "말 한 번에 소리 하나다: " + string.Join(", ", PlayedClips));
                silent += PlayedClips[0].StartsWith("SFX_UI_Open", StringComparison.Ordinal) ? 1 : 0;
            }

            Assert.That(silent, NUnit.Framework.Is.InRange(1, talks - 1), "까미의 말수가 절반이 아니다");
        }

        [UnityTest]
        public IEnumerator Mouth_WhileRestingOrSpeaking_OnlyYieldsToHeavierWords()
        {
            yield return OpenVoices();
            _bus.Publish(Notice(PetNoticeKind.Hungry, OtterId));
            yield return Settle();

            // 같은 무게는 버린다
            _bus.Publish(Notice(PetNoticeKind.Hungry, OtterId));
            _bus.Publish(new PetPatted(OtterId, Vector3.zero));
            yield return Settle();
            AssertPlayed("SFX_Otter_Beg", "SFX_Pet_Pat");

            // 더 무거운 답은 하던 말을 끊고 나온다
            _bus.Publish(Notice(PetNoticeKind.Fed, OtterId));
            yield return Settle();
            AssertPlayed("SFX_Otter_Beg", "SFX_Pet_Pat", "SFX_Otter_Happy", "SFX_Heart_Pop");

            // 다른 입은 저마다 말한다. 같은 종이라도 자리가 다르면 다른 입이다
            ClearPlayed();
            _bus.Publish(new AnimalTouched(ChickenId, Vector3.zero, false, false));
            yield return PlayModeTestHelpers.WaitForRealSeconds(0.15f);
            _bus.Publish(new AnimalTouched(ChickenId, Vector3.right * 2f, false, false));
            yield return Settle();
            AssertPlayed("SFX_Chicken_Cluck", "SFX_Chicken_Cluck");

            // 쉬고 나면 다시 답한다
            yield return WaitForRest();
            ClearPlayed();
            _bus.Publish(Notice(PetNoticeKind.Hungry, OtterId));
            yield return Settle();
            AssertPlayed("SFX_Otter_Beg");
        }

        [UnityTest]
        public IEnumerator Mouth_InOneFrame_SaysTheHeaviestOnce()
        {
            yield return OpenVoices();
            _bus.Publish(new GiftReacted(MochiId, AnyId, GiftTaste.Liked));
            _bus.Publish(new TalkRequested(MochiId));
            yield return Settle();
            AssertPlayed("SFX_Mochi_Happy");
        }

        [UnityTest]
        public IEnumerator LovedGift_IsFollowedByAShortPurr()
        {
            yield return OpenVoices();
            Sounds.StopAllSounds();
            _bus.Publish(new GiftReacted(NabiId, AnyId, GiftTaste.Loved));
            yield return PlayModeTestHelpers.WaitUntil(() => PlayedClips.Count >= 3, "말이 끝나고 골골이 이어짐");
            AssertPlayed("SFX_Nabi_Happy", "SFX_Gift_Loved", "SFX_Nabi_Purr");

            // 골골은 고리다. 제때 멈춘다
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.PurrSeconds + Board.Audio.PurrFadeSeconds + 0.3f);
            Assert.AreEqual(0, Sounds.ActiveVoices, "골골이 멈추지 않는다");
            Assert.AreEqual(3, PlayedClips.Count, "골골이 또 났다");
        }

        // 재생기는 씬을 넘어 산다. 골골을 멈춰 줄 이가 이 씬뿐이다
        [UnityTest]
        public IEnumerator LeavingTheScene_StopsThePurr()
        {
            yield return OpenVoices();
            Sounds.StopAllSounds();
            _bus.Publish(new GiftReacted(NabiId, AnyId, GiftTaste.Loved));
            yield return PlayModeTestHelpers.WaitUntil(() => PlayedClips.Any(clip => clip.Contains("Purr")), "골골이 이어짐");

            // 함께 난 반짝이 골골보다 먼저 끝난다. 고리 하나만 남은 뒤에 내린다
            yield return PlayModeTestHelpers.WaitUntil(() => Sounds.ActiveVoices <= 1, "반짝이 끝남");
            Assert.AreEqual(1, Sounds.ActiveVoices, "전제: 골골은 아직 돈다");

            float hush = Board.Audio.VoiceHushSeconds;
            UnityEngine.Object.Destroy(Board.gameObject);
            yield return PlayModeTestHelpers.WaitForRealSeconds(hush + 0.2f);
            Assert.AreEqual(0, Sounds.ActiveVoices, "씬이 내려갔는데 골골이 계속 돈다");
        }

        [UnityTest]
        public IEnumerator LeavingTheRegion_HushesTheNeighbors()
        {
            yield return OpenVoices();
            _bus.Publish(new GiftReacted(NabiId, AnyId, GiftTaste.Loved));
            yield return Settle();
            _bus.Publish(new RegionEntered("Village", false));
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.VoiceHushSeconds + 1.5f);
            Assert.IsFalse(PlayedClips.Any(clip => clip.Contains("Purr")), "두고 온 고양이가 골골거린다");
        }

        [UnityTest]
        public IEnumerator SoftAnswer_IsQuieterThanTheHappyOne()
        {
            yield return OpenVoices();
            float volume = Board.Audio.Get(SoundId.OtterHappy).GetCue(0).Volume;
            _bus.Publish(Notice(PetNoticeKind.AlreadyFed, OtterId));
            yield return Settle();
            Assert.AreEqual(volume * Board.Audio.SoftVoiceScale, PlayedVolumes[0], VolumeTolerance, "배부른 펫의 크기");
        }

        [UnityTest]
        public IEnumerator Step_WithOtherSound_GivesWay()
        {
            yield return OpenVoices();
            Board.RequestStep(SoundId.StepGrass);
            yield return Settle();
            AssertPlayed("SFX_Step_Grass");

            ClearPlayed();
            Board.RequestStep(SoundId.StepGrass);
            _bus.Publish(new FieldWorked(ActionKind.Till, Vector3.zero));
            yield return Settle();
            AssertPlayed("SFX_Farm_Till");
        }

        [UnityTest]
        public IEnumerator VoicePath_WhenWarm_DoesNotAllocate()
        {
            yield return OpenVoices();
            StopListening();
            var pickAndPlay = (Action)Delegate.CreateDelegate(typeof(Action), Board, "LateUpdate");
            TestDelegate moments = () =>
            {
                _bus.Publish(new TalkRequested(MochiId));
                _bus.Publish(new GiftReacted(NabiId, AnyId, GiftTaste.Loved));
                _bus.Publish(new AlreadyFed());
                _bus.Publish(new AnimalTouched(CowId, Vector3.zero, true, true));
                _bus.Publish(new PetPatted(OtterId, Vector3.zero));
                _bus.Publish(Notice(PetNoticeKind.Hungry, SparrowId));
                pickAndPlay();
                Board.RequestStep(SoundId.StepSnow);
                pickAndPlay();
                _bus.Publish(new RegionEntered("Farm", false));
                pickAndPlay();
            };

            moments();
            yield return WaitForRest();
            Assert.That(moments, Is.Not.AllocatingGCMemory());
        }

        private IEnumerator OpenVoices()
        {
            yield return OpenAudioRoot();
            _bus = Services.Get<EventBus>();
        }

        private IEnumerator WaitForRest()
        {
            yield return PlayModeTestHelpers.WaitForRealSeconds(Board.Audio.VoiceRestSeconds + 0.1f);
        }

        private float CueVolume(string cat, CatVoiceId voice)
        {
            Assert.IsTrue(Board.Audio.TryGetCatVoice(cat, out CatVoiceEntry entry));
            return entry.Voice.Get(voice).Volume;
        }

        private static PetNotice Notice(PetNoticeKind kind, string petId)
        {
            return new PetNotice(kind, 1, 3, petId);
        }

        // 순서는 보지 않는다: 한 프레임 안에서 목소리와 효과음의 앞뒤는 들리지 않는다
        private void AssertPlayed(params string[] expected)
        {
            string played = string.Join(", ", PlayedClips);
            Assert.AreEqual(expected.Length, PlayedClips.Count, "기대 " + string.Join(", ", expected) + ", 난 것 " + played);
            List<string> left = PlayedClips.ToList();
            foreach (string clip in expected)
            {
                int index = left.FindIndex(name => name.StartsWith(clip, StringComparison.Ordinal));
                Assert.GreaterOrEqual(index, 0, clip + " 이 없다: " + played);
                left.RemoveAt(index);
            }
        }
    }
}
