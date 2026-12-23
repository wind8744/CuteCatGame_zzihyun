using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Events;
using Random = System.Random;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// Game 씬의 사건을 목소리로 바꾼다. 누가 언제 무슨 소리를 내는지의 표가 이 파일이다 (M10e §2.6). 효과음의 표는 EventSounds 이고, 겹침과 쉬는 시간은 SoundBoard 가 맡는다.
    /// 안 되는 일에도 거절음 대신 그 생물이 답한다: 배부른 펫은 작은 기쁨, 못 먹는 것은 "흥".
    /// 주사위는 제 것을 굴린다: 게임의 난수 차례를 건드리지 않는다.
    /// </summary>
    [RequireComponent(typeof(SoundBoard))]
    public sealed class EventVoices : MonoBehaviour
    {
        [Tooltip("The cat the player walks with.")]
        [SerializeField] private string _heroId;

        private readonly Random _dice = new Random();

        private SoundBoard _board;
        private EventBus _bus;
        private int _minuteOfDay;

        private void Awake()
        {
            _board = GetComponent<SoundBoard>();
            _bus = Services.Get<EventBus>();
        }

        private void OnEnable()
        {
            _bus.Subscribe<ClockChanged>(OnClockChanged);
            _bus.Subscribe<TalkRequested>(OnTalkRequested);
            _bus.Subscribe<GiftReacted>(OnGiftReacted);
            _bus.Subscribe<DishEaten>(OnDishEaten);
            _bus.Subscribe<AlreadyFed>(OnAlreadyFed);
            _bus.Subscribe<SleepStarted>(OnSleepStarted);
            _bus.Subscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Subscribe<PetPatted>(OnPetPatted);
            _bus.Subscribe<PetNotice>(OnPetNotice);
            _bus.Subscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnDisable()
        {
            _bus.Unsubscribe<ClockChanged>(OnClockChanged);
            _bus.Unsubscribe<TalkRequested>(OnTalkRequested);
            _bus.Unsubscribe<GiftReacted>(OnGiftReacted);
            _bus.Unsubscribe<DishEaten>(OnDishEaten);
            _bus.Unsubscribe<AlreadyFed>(OnAlreadyFed);
            _bus.Unsubscribe<SleepStarted>(OnSleepStarted);
            _bus.Unsubscribe<AnimalTouched>(OnAnimalTouched);
            _bus.Unsubscribe<PetPatted>(OnPetPatted);
            _bus.Unsubscribe<PetNotice>(OnPetNotice);
            _bus.Unsubscribe<RegionEntered>(OnRegionEntered);
        }

        private void OnClockChanged(ClockChanged message)
        {
            _minuteOfDay = message.MinuteOfDay;
        }

        private void OnTalkRequested(TalkRequested message)
        {
            AudioSetAsset audio = _board.Audio;
            if (audio.TryGetCatVoice(message.ResidentId, out CatVoiceEntry cat)
                && TalkVoice.TryPick(
                    cat.TalkChance, audio.TalkMeowShare, _minuteOfDay >= audio.NightMinute, _dice.NextDouble(), _dice.NextDouble(), out CatVoiceId voice))
            {
                _board.Say(new VoiceLine(new VoiceMouth(cat.Id), cat.Voice.Get(voice), audio.CatVoiceScale, VoiceRank.Talk));
            }
        }

        private void OnGiftReacted(GiftReacted message)
        {
            if (!_board.Audio.TryGetCatVoice(message.ResidentId, out CatVoiceEntry cat))
            {
                return;
            }

            // 싫어하는 선물은 이 게임에 없다. 말수가 적은 고양이도 선물에는 답한다
            CatVoiceId voice = message.Taste == GiftTaste.Neutral ? CatVoiceId.Meow : CatVoiceId.Happy;
            _board.Say(new VoiceLine(
                new VoiceMouth(cat.Id), cat.Voice.Get(voice), _board.Audio.CatVoiceScale, VoiceRank.Reaction,
                tail: message.Taste == GiftTaste.Loved ? cat.Voice.Get(CatVoiceId.Purr) : null));
        }

        private void OnDishEaten(DishEaten message)
        {
            if (_dice.NextDouble() < _board.Audio.EatVoiceChance)
            {
                SayAsHero(CatVoiceId.Happy, VoiceRank.Reaction, 1f, _board.Audio.EatVoiceDelay);
            }
        }

        // 주인공이 오늘 이미 먹었다. 안 되는 일이 아니라 배부른 것이다
        private void OnAlreadyFed(AlreadyFed message)
        {
            SayAsHero(CatVoiceId.Happy, VoiceRank.Talk, _board.Audio.SoftVoiceScale, 0f);
        }

        private void OnSleepStarted(SleepStarted message)
        {
            _board.HushExcept(_heroId);
            SayAsHero(CatVoiceId.Yawn, VoiceRank.Reaction, 1f, _board.Audio.SleepVoiceDelay);
        }

        private void OnAnimalTouched(AnimalTouched message)
        {
            if (_board.Audio.TryGetCreatureVoice(message.AnimalId, out CreatureVoiceEntry animal))
            {
                bool isFirst = message.IsTendedNow || message.IsFirstTouch;
                SayAsCreature(new VoiceMouth(animal.Id, message.Position), animal.Happy, isFirst ? VoiceRank.Reaction : VoiceRank.Talk);
            }
        }

        private void OnPetPatted(PetPatted message)
        {
            if (_board.Audio.TryGetCreatureVoice(message.PetId, out CreatureVoiceEntry pet))
            {
                SayAsCreature(new VoiceMouth(pet.Id), pet.Happy, VoiceRank.Talk);
            }
        }

        private void OnPetNotice(PetNotice message)
        {
            if (!_board.Audio.TryGetCreatureVoice(message.PetId, out CreatureVoiceEntry pet))
            {
                return;
            }

            var mouth = new VoiceMouth(pet.Id);
            switch (message.Kind)
            {
                case PetNoticeKind.Liked:
                case PetNoticeKind.Fed:
                case PetNoticeKind.Follows:
                    SayAsCreature(mouth, pet.Happy, VoiceRank.Reaction);
                    break;
                case PetNoticeKind.Befriended:
                case PetNoticeKind.BefriendedHome:
                    SayAsCreature(mouth, pet.Happy, VoiceRank.Reaction, 1f, _board.Audio.FriendVoiceDelay);
                    break;
                case PetNoticeKind.AlreadyFed:
                case PetNoticeKind.Stays:
                    SayAsCreature(mouth, pet.Happy, VoiceRank.Talk, _board.Audio.SoftVoiceScale);
                    break;
                case PetNoticeKind.Hungry:
                    SayAsCreature(mouth, pet.Beg, VoiceRank.Talk);
                    break;
                case PetNoticeKind.Sulking:
                    SayAsCreature(mouth, pet.Sulk, VoiceRank.Talk);
                    break;
                case PetNoticeKind.NotFood:
                    SayAsCreature(mouth, pet.Huff, VoiceRank.Talk);
                    break;
            }
        }

        // 두고 온 이웃의 말이 다음 지역까지 따라오지 않는다
        private void OnRegionEntered(RegionEntered message)
        {
            _board.HushExcept(_heroId);
        }

        private void SayAsHero(CatVoiceId voice, VoiceRank rank, float scale, float delaySeconds)
        {
            if (_board.Audio.TryGetCatVoice(_heroId, out CatVoiceEntry hero))
            {
                _board.Say(new VoiceLine(
                    new VoiceMouth(hero.Id), hero.Voice.Get(voice), _board.Audio.CatVoiceScale * scale, rank, delaySeconds));
            }
        }

        private void SayAsCreature(VoiceMouth mouth, SoundId sound, VoiceRank rank, float scale = 1f, float delaySeconds = 0f)
        {
            _board.Say(new VoiceLine(mouth, _board.Audio.Get(sound).GetCue(0), scale, rank, delaySeconds));
        }
    }
}
