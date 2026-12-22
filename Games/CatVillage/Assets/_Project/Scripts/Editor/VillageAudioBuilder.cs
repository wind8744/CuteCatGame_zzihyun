using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using CatGames.CatVillage.Audio;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.Core.Editor;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 소리의 들여오기 설정을 이름과 길이로 정하고 (M10e §4.6), 효과음·목소리·걸음의 묶음 SO_AudioSet_Main 을 채운다.
    /// 소리를 하나 더하려면 파일을 만들고 (Art/Pipeline/village/sound), SoundId 와 아래 표에 한 줄씩 더하고, 이 빌더를 돌린다.
    /// 다른 데이터처럼 값의 원본은 이 파일의 상수다. 돌릴 때마다 에셋의 모든 값을 다시 쓴다.
    /// </summary>
    public static class VillageAudioBuilder
    {
        internal const string AudioFolder = PlaceholderWorldBuilder.ProjectRoot + "/Audio";
        internal const string SoundFolder = AudioFolder + "/SFX";
        internal const string AudioSetPath = PlaceholderWorldBuilder.DataFolder + "/SO_AudioSet_Main.asset";

        // 효과음과 음악의 비율 (0.58 : 0.37) 은 냥막자와 같다 (§2.1). 크기 층은 파일에 구워 있어 모든 소리의 음량이 같다.
        private const float SoundVolume = 0.58f;

        // 음이 있는 소리는 높이를 흔들지 않는다: 몇 % 만 흔들려도 음계 밖으로 나간다 (S1 의 결정)
        private const float NoiseJitter = 0.04f;
        private const float InstantSeconds = 0.4f;

        // 맑은 음은 ADPCM 의 지글거림이 들린다 (냥막자의 실측)
        private const float ToneQuality = 0.7f;
        private const string JinglePrefix = "SFX_Jingle_";

        // 우선순위: 0 은 배경, 1 은 목소리 (CatVoiceBuilder). 모든 자리가 찼을 때 낮은 것부터 빼앗긴다
        private const int HandPriority = 2;
        private const int RewardPriority = 3;

        // 한 프레임에 하나만 나므로 (SoundBoard) 틈은 겹침이 아니라 연타를 거른다
        private const float HandInterval = 0.05f;
        private const float UiInterval = 0.05f;
        private const float RefuseInterval = 0.6f;

        // 겹침의 수치 (§3.5)
        private const float ChainSeconds = 1f;
        private const float MidDipScale = 0.708f;
        private const float MidDipSeconds = 0.4f;
        private const float BigDipScale = 0.398f;
        private const float DipReturnSeconds = 1f;
        private const int MorningLastMinute = PlaceholderWorldBuilder.WakeMinute + 30;
        private const float JingleCutSeconds = 0.5f;

        // 목소리 (§2.6). 고양이의 파일은 공통이라 (−18) 크기만 마을의 작은 층 (−22) 으로 줄이고, 동물과 펫의 파일은 −22 로 구웠다.
        internal const string HeroId = "Hero";
        private const string MochiId = "Mochi";
        private const string NabiId = "Nabi";
        private const string KkamiId = "Kkami";
        private const float AlwaysTalks = 1f;
        private const float KkamiTalkChance = 0.5f;
        private const float CatVoiceScale = 0.631f;
        private const float SoftVoiceScale = 0.5f;
        private const float CallScale = 0.282f;
        private const float VoiceRestSeconds = 1.5f;
        private const float VoiceCutSeconds = 0.03f;
        private const float VoiceHushSeconds = 0.3f;
        private const float TalkMeowShare = 0.3f;
        private const int NightMinute = 1260;
        private const float EatVoiceChance = 0.5f;
        private const float EatVoiceDelay = 0.45f;
        private const float SleepVoiceDelay = 0.35f;
        private const float FriendVoiceDelay = 0.35f;
        private const float PurrSeconds = 2f;
        private const float PurrFadeSeconds = 0.4f;
        private const float GreetRadius = 1.6f;
        private const float GreetLeaveRadius = 2.2f;
        private const float GreetRestSeconds = 90f;
        private const float CallMinSeconds = 25f;
        private const float CallMaxSeconds = 40f;
        private const int VoicePriority = 1;

        // 쉬는 시간은 입마다 SoundBoard 가 지킨다. 이 틈은 여러 마리가 한꺼번에 우는 것만 거른다
        private const float CreatureInterval = 0.1f;

        // 걸음 (§4.2). 통 튐이 0.25초마다라 틈은 그보다 짧아야 한다
        private const float StepMinDistance = 0.3f;
        private const float StepJitter = 0.05f;
        private const float StepInterval = 0.1f;
        private const int StepPriority = 0;

        // SoundId 의 순서. 칸이 있는 소리(isChain)는 파일 하나가 한 칸이고, 나머지는 파일들이 변형이다.
        private static readonly SoundSpec[] s_specs =
        {
            Hand(SoundId.FarmTill, "SFX_Farm_Till"),
            Hand(SoundId.FarmPlant, "SFX_Farm_Plant"),
            Hand(SoundId.FarmWater, "SFX_Farm_Water"),
            Chain(SoundId.FarmHarvest, "SFX_Farm_Harvest"),
            Chain(SoundId.ForagePick, "SFX_Forage_Pick"),
            Hand(SoundId.AtelierLoad, "SFX_Atelier_Load"),
            Tone(SoundId.AtelierCollect, "SFX_Atelier_Collect", SoundTier.Small),
            Hand(SoundId.FishCast, "SFX_Fish_Cast"),
            Tone(SoundId.FishBite, "SFX_Fish_Bite", SoundTier.Small),
            Tone(SoundId.FishCatch, "SFX_Fish_Catch", SoundTier.Mid),
            Tone(SoundId.FishEscape, "SFX_Fish_Escape", SoundTier.Small),
            new SoundSpec(SoundId.FishReel, "SFX_Fish_Reel", SoundTier.Step, NoiseJitter, HandInterval, HandPriority),
            Tone(SoundId.HeartPop, "SFX_Heart_Pop", SoundTier.Small),
            Chain(SoundId.RanchEgg, "SFX_Ranch_Egg"),
            Chain(SoundId.RanchMilk, "SFX_Ranch_Milk"),
            Hand(SoundId.PetPat, "SFX_Pet_Pat"),
            Tone(SoundId.GiftLoved, "SFX_Gift_Loved", SoundTier.Mid),
            Hand(SoundId.EatMunch, "SFX_Eat_Munch"),
            Tone(SoundId.CookDone, "SFX_Cook_Done", SoundTier.Mid),
            Tone(SoundId.CraftDone, "SFX_Craft_Done", SoundTier.Mid),
            Tone(SoundId.ShopCoin, "SFX_Shop_Coin", SoundTier.Small),
            Hand(SoundId.DecorPlace, "SFX_Decor_Place"),
            Hand(SoundId.DecorTake, "SFX_Decor_Take"),
            Hand(SoundId.ShipDrop, "SFX_Ship_Drop"),
            Tone(SoundId.QuestDeliver, "SFX_Quest_Deliver", SoundTier.Mid),
            Tone(SoundId.WorkHire, "SFX_Work_Hire", SoundTier.Mid),
            Tone(SoundId.WorkCrate, "SFX_Work_Crate", SoundTier.Small),
            Tone(SoundId.AlmanacNew, "SFX_Almanac_New", SoundTier.Small),
            Tone(SoundId.FestivalChime, "SFX_Festival_Chime", SoundTier.Small),
            Ui(SoundId.UiSoftNo, "SFX_UI_SoftNo", RefuseInterval),
            Ui(SoundId.UiTap, "SFX_UI_Tap", UiInterval),
            Ui(SoundId.UiOpen, "SFX_UI_Open", UiInterval),
            Ui(SoundId.UiClose, "SFX_UI_Close", UiInterval),
            Ui(SoundId.UiPage, "SFX_UI_Page", UiInterval),
            new SoundSpec(SoundId.UiSelect, "SFX_UI_Select", SoundTier.Step, 0f, UiInterval, HandPriority),
            Tone(SoundId.MapTravel, "SFX_Map_Travel", SoundTier.Small),
            Hand(SoundId.DoorOpen, "SFX_Door_Open"),
            Hand(SoundId.DoorClose, "SFX_Door_Close"),
            Tone(SoundId.JingleFriend, "SFX_Jingle_Friend", SoundTier.Big),
            Tone(SoundId.JingleBig, "SFX_Jingle_Big", SoundTier.Big),
            Tone(SoundId.JingleFestival, "SFX_Jingle_Festival", SoundTier.Big),
            Tone(SoundId.JingleFestivalThanks, "SFX_Jingle_FestivalThanks", SoundTier.Mid),
            Tone(SoundId.JingleSleep, "SFX_Jingle_Sleep", SoundTier.Day),
            Tone(SoundId.JingleSummary, "SFX_Jingle_Summary", SoundTier.Day),
            Tone(SoundId.JingleMorningSpring, "SFX_Jingle_Morning_Spring", SoundTier.Day),
            Tone(SoundId.JingleMorningSummer, "SFX_Jingle_Morning_Summer", SoundTier.Day),
            Tone(SoundId.JingleMorningAutumn, "SFX_Jingle_Morning_Autumn", SoundTier.Day),
            Tone(SoundId.JingleMorningWinter, "SFX_Jingle_Morning_Winter", SoundTier.Day),
            Voice(SoundId.ChickenCluck, "SFX_Chicken_Cluck"),
            Voice(SoundId.CowMoo, "SFX_Cow_Moo"),
            Voice(SoundId.SparrowHappy, "SFX_Sparrow_Happy"),
            Voice(SoundId.SparrowBeg, "SFX_Sparrow_Beg"),
            Voice(SoundId.SparrowSulk, "SFX_Sparrow_Sulk"),
            Voice(SoundId.SparrowHuff, "SFX_Sparrow_Huff"),
            Voice(SoundId.SquirrelHappy, "SFX_Squirrel_Happy"),
            Voice(SoundId.SquirrelBeg, "SFX_Squirrel_Beg"),
            Voice(SoundId.SquirrelSulk, "SFX_Squirrel_Sulk"),
            Voice(SoundId.SquirrelHuff, "SFX_Squirrel_Huff"),
            Voice(SoundId.OtterHappy, "SFX_Otter_Happy"),
            Voice(SoundId.OtterBeg, "SFX_Otter_Beg"),
            Voice(SoundId.OtterSulk, "SFX_Otter_Sulk"),
            Voice(SoundId.OtterHuff, "SFX_Otter_Huff"),
            Step(SoundId.StepGrass, "SFX_Step_Grass"),
            Step(SoundId.StepDirt, "SFX_Step_Dirt"),
            Step(SoundId.StepWood, "SFX_Step_Wood"),
            Step(SoundId.StepSnow, "SFX_Step_Snow"),
            Step(SoundId.StepPath, "SFX_Step_Path"),
        };

        /// <summary>들여오기와 SO 를 함께 만든다. 아이템과 타일 에셋이 먼저 있어야 한다 (산출물의 소리와 바닥의 표가 가리킨다).</summary>
        [MenuItem("CatGames/Setup/Build Village Audio")]
        public static void Build()
        {
            Validate();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
            {
                Import(AssetDatabase.GUIDToAssetPath(guid));
            }

            BuildAudioSet();
            AssetDatabase.SaveAssets();
        }

        /// <summary>그 소리의 설정: 이름과 길이만 본다. 짧은 소리는 풀어 두고 바로 틀고, 긴 소리와 징글은 누른 채 두고 틀 때 푼다.</summary>
        internal static AudioImporterSampleSettings SettingsFor(string clipName, float seconds)
        {
            bool isInstant = seconds <= InstantSeconds && !IsJingle(clipName);
            bool isPlainNoise = isInstant && !IsTone(clipName);
            return new AudioImporterSampleSettings
            {
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                loadType = isInstant ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory,
                compressionFormat = isPlainNoise ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis,
                quality = isPlainNoise ? 1f : ToneQuality,
                preloadAudioData = true,
            };
        }

        internal static bool IsJingle(string clipName)
        {
            return clipName.StartsWith(JinglePrefix, StringComparison.Ordinal);
        }

        /// <summary>음이 있는 소리인가 (표의 높이 흔들기가 0 이다). 표에 없는 소리는 음이 있는 것으로 본다: 더 곱게 누르는 쪽이다.</summary>
        internal static bool IsTone(string clipName)
        {
            foreach (SoundSpec spec in s_specs)
            {
                if (clipName.StartsWith(spec.Clip, StringComparison.Ordinal))
                {
                    return spec.Jitter <= 0f;
                }
            }

            return true;
        }

        private static void Validate()
        {
            if (s_specs.Length != Enum.GetValues(typeof(SoundId)).Length)
            {
                throw new InvalidOperationException("SoundId 와 소리 표의 수가 다르다");
            }

            for (int i = 0; i < s_specs.Length; i++)
            {
                if ((int)s_specs[i].Id != i)
                {
                    throw new InvalidOperationException("소리 표가 SoundId 의 순서가 아니다: " + s_specs[i].Id);
                }
            }
        }

        private static void Import(string path)
        {
            string clipName = Path.GetFileNameWithoutExtension(path);
            SoundImport.Apply(path, SettingsFor(clipName, SoundImport.WavSeconds(path)), !IsJingle(clipName), false);
        }

        private static void BuildAudioSet()
        {
            var set = LoadOrCreateAsset<AudioSetAsset>(AudioSetPath);
            var serialized = new SerializedObject(set);
            SerializedProperty sounds = serialized.FindProperty("_sounds");
            sounds.arraySize = s_specs.Length;
            for (int i = 0; i < s_specs.Length; i++)
            {
                FillSound(sounds.GetArrayElementAtIndex(i), s_specs[i]);
            }

            SerializedProperty products = serialized.FindProperty("_products");
            products.arraySize = 2;
            FillProduct(products.GetArrayElementAtIndex(0), PlaceholderRanch.EggId, SoundId.RanchEgg);
            FillProduct(products.GetArrayElementAtIndex(1), PlaceholderRanch.MilkId, SoundId.RanchMilk);

            serialized.FindProperty("_chainSeconds").floatValue = ChainSeconds;
            serialized.FindProperty("_midDipScale").floatValue = MidDipScale;
            serialized.FindProperty("_midDipSeconds").floatValue = MidDipSeconds;
            serialized.FindProperty("_bigDipScale").floatValue = BigDipScale;
            serialized.FindProperty("_dipReturnSeconds").floatValue = DipReturnSeconds;
            serialized.FindProperty("_morningFirstMinute").intValue = PlaceholderWorldBuilder.WakeMinute;
            serialized.FindProperty("_morningLastMinute").intValue = MorningLastMinute;
            serialized.FindProperty("_jingleCutSeconds").floatValue = JingleCutSeconds;
            FillVoices(serialized);
            FillFloors(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FillVoices(SerializedObject set)
        {
            SerializedProperty cats = set.FindProperty("_catVoices");
            cats.arraySize = 4;
            FillCatVoice(cats.GetArrayElementAtIndex(0), HeroId, AlwaysTalks);
            FillCatVoice(cats.GetArrayElementAtIndex(1), MochiId, AlwaysTalks);
            FillCatVoice(cats.GetArrayElementAtIndex(2), NabiId, AlwaysTalks);
            FillCatVoice(cats.GetArrayElementAtIndex(3), KkamiId, KkamiTalkChance);

            // 동물은 기분을 가르지 않는다: 네 칸이 같은 소리다
            SerializedProperty creatures = set.FindProperty("_creatureVoices");
            creatures.arraySize = 5;
            FillCreatureVoice(
                creatures.GetArrayElementAtIndex(0), PlaceholderRanch.ChickenId,
                SoundId.ChickenCluck, SoundId.ChickenCluck, SoundId.ChickenCluck, SoundId.ChickenCluck);
            FillCreatureVoice(
                creatures.GetArrayElementAtIndex(1), PlaceholderRanch.CowId, SoundId.CowMoo, SoundId.CowMoo, SoundId.CowMoo, SoundId.CowMoo);
            FillCreatureVoice(
                creatures.GetArrayElementAtIndex(2), PlaceholderPets.SparrowId,
                SoundId.SparrowHappy, SoundId.SparrowBeg, SoundId.SparrowSulk, SoundId.SparrowHuff);
            FillCreatureVoice(
                creatures.GetArrayElementAtIndex(3), PlaceholderPets.SquirrelId,
                SoundId.SquirrelHappy, SoundId.SquirrelBeg, SoundId.SquirrelSulk, SoundId.SquirrelHuff);
            FillCreatureVoice(
                creatures.GetArrayElementAtIndex(4), PlaceholderPets.OtterId,
                SoundId.OtterHappy, SoundId.OtterBeg, SoundId.OtterSulk, SoundId.OtterHuff);

            set.FindProperty("_catVoiceScale").floatValue = CatVoiceScale;
            set.FindProperty("_softVoiceScale").floatValue = SoftVoiceScale;
            set.FindProperty("_callScale").floatValue = CallScale;
            set.FindProperty("_voiceRestSeconds").floatValue = VoiceRestSeconds;
            set.FindProperty("_voiceCutSeconds").floatValue = VoiceCutSeconds;
            set.FindProperty("_voiceHushSeconds").floatValue = VoiceHushSeconds;
            set.FindProperty("_talkMeowShare").floatValue = TalkMeowShare;
            set.FindProperty("_nightMinute").intValue = NightMinute;
            set.FindProperty("_eatVoiceChance").floatValue = EatVoiceChance;
            set.FindProperty("_eatVoiceDelay").floatValue = EatVoiceDelay;
            set.FindProperty("_sleepVoiceDelay").floatValue = SleepVoiceDelay;
            set.FindProperty("_friendVoiceDelay").floatValue = FriendVoiceDelay;
            set.FindProperty("_purrSeconds").floatValue = PurrSeconds;
            set.FindProperty("_purrFadeSeconds").floatValue = PurrFadeSeconds;
            set.FindProperty("_greetRadius").floatValue = GreetRadius;
            set.FindProperty("_greetLeaveRadius").floatValue = GreetLeaveRadius;
            set.FindProperty("_greetRestSeconds").floatValue = GreetRestSeconds;
            set.FindProperty("_callMinSeconds").floatValue = CallMinSeconds;
            set.FindProperty("_callMaxSeconds").floatValue = CallMaxSeconds;
        }

        private static void FillCatVoice(SerializedProperty entry, string id, float talkChance)
        {
            entry.FindPropertyRelative("_id").stringValue = id;
            entry.FindPropertyRelative("_voice").objectReferenceValue = LoadRequiredAsset<CatVoice>(CatVoiceBuilder.VoicePath(id));
            entry.FindPropertyRelative("_talkChance").floatValue = talkChance;
        }

        private static void FillCreatureVoice(SerializedProperty entry, string id, SoundId happy, SoundId beg, SoundId sulk, SoundId huff)
        {
            entry.FindPropertyRelative("_id").stringValue = id;
            entry.FindPropertyRelative("_happy").enumValueIndex = (int)happy;
            entry.FindPropertyRelative("_beg").enumValueIndex = (int)beg;
            entry.FindPropertyRelative("_sulk").enumValueIndex = (int)sulk;
            entry.FindPropertyRelative("_huff").enumValueIndex = (int)huff;
        }

        // 그려진 바닥을 따른다: 겨울에도 길과 밭흙은 눈에 덮이지 않으므로 제 소리다. 지역을 잇는 포털 칸은 길 위의 발자국으로 그린다
        private static void FillFloors(SerializedObject set)
        {
            var floors = new List<(Object tile, SoundId step)>
            {
                (LoadTile("Path"), SoundId.StepPath),
                (LoadTile("Portal"), SoundId.StepPath),
                (LoadTile("Soil"), SoundId.StepDirt),
                (LoadTile("Floor"), SoundId.StepWood),
                (LoadTile("Door"), SoundId.StepWood),
            };
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                floors.Add((LoadRequiredAsset<TileBase>(PlaceholderSeasons.GetGrassTilePath((Season)i)), GrassStep((Season)i)));
            }

            // 잠긴 밭의 잡초 덮개. 계절마다 같은 수가 이어진다
            List<Object> weeds = PlaceholderExpansion.LoadWeedTiles();
            int perSeason = weeds.Count / GameCalendar.SeasonCount;
            for (int i = 0; i < weeds.Count; i++)
            {
                floors.Add((weeds[i], GrassStep((Season)(i / perSeason))));
            }

            SerializedProperty list = set.FindProperty("_floors");
            list.arraySize = floors.Count;
            for (int i = 0; i < floors.Count; i++)
            {
                SerializedProperty floor = list.GetArrayElementAtIndex(i);
                floor.FindPropertyRelative("_tile").objectReferenceValue = floors[i].tile;
                floor.FindPropertyRelative("_step").enumValueIndex = (int)floors[i].step;
            }

            set.FindProperty("_stepMinDistance").floatValue = StepMinDistance;
        }

        private static SoundId GrassStep(Season season)
        {
            return season == Season.Winter ? SoundId.StepSnow : SoundId.StepGrass;
        }

        private static TileBase LoadTile(string name)
        {
            return LoadRequiredAsset<TileBase>(PlaceholderArt.TilesFolder + "/TILE_" + name + ".asset");
        }

        private static void FillSound(SerializedProperty sound, SoundSpec spec)
        {
            sound.FindPropertyRelative("_tier").enumValueIndex = (int)spec.Tier;
            sound.FindPropertyRelative("_isExtra").boolValue = spec.Id == SoundId.AlmanacNew;
            sound.FindPropertyRelative("_endsDayJingles").boolValue = spec.Id >= SoundId.JingleMorningSpring && spec.Id <= SoundId.JingleMorningWinter;

            List<AudioClip> clips = FindVariants(spec.Clip);
            SerializedProperty cues = sound.FindPropertyRelative("_cues");
            cues.arraySize = spec.IsChain ? clips.Count : 1;
            for (int i = 0; i < cues.arraySize; i++)
            {
                FillCue(cues.GetArrayElementAtIndex(i), spec, spec.IsChain ? clips.GetRange(i, 1) : clips);
            }
        }

        private static void FillCue(SerializedProperty cue, SoundSpec spec, List<AudioClip> clips)
        {
            SerializedProperty list = cue.FindPropertyRelative("_clips");
            list.arraySize = clips.Count;
            for (int i = 0; i < clips.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }

            cue.FindPropertyRelative("_volume").floatValue = SoundVolume;
            cue.FindPropertyRelative("_pitchJitter").floatValue = spec.Jitter;
            cue.FindPropertyRelative("_maxVoices").intValue = spec.MaxVoices;
            cue.FindPropertyRelative("_minInterval").floatValue = spec.MinInterval;
            cue.FindPropertyRelative("_priority").intValue = spec.Priority;
            cue.FindPropertyRelative("_loop").boolValue = false;
        }

        private static void FillProduct(SerializedProperty product, string itemId, SoundId sound)
        {
            product.FindPropertyRelative("_item").objectReferenceValue =
                LoadRequiredAsset<ItemDefinition>(PlaceholderWorldBuilder.DataFolder + "/SO_Item_" + itemId + ".asset");
            product.FindPropertyRelative("_sound").enumValueIndex = (int)sound;
        }

        // 이름 하나짜리거나, 이름 뒤에 _01 부터 이어지는 변형들
        private static List<AudioClip> FindVariants(string clip)
        {
            var found = new List<AudioClip>();
            for (int i = 1; ; i++)
            {
                var variant = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath(clip + "_" + i.ToString("00")));
                if (variant == null)
                {
                    break;
                }

                found.Add(variant);
            }

            if (found.Count == 0)
            {
                found.Add(LoadRequiredAsset<AudioClip>(ClipPath(clip)));
            }

            return found;
        }

        private static string ClipPath(string clip)
        {
            return SoundFolder + "/" + clip + ".wav";
        }

        // 손일: 음이 없는 소리라 높이를 조금 흔들고 연타가 겹쳐 난다
        private static SoundSpec Hand(SoundId id, string clip)
        {
            return new SoundSpec(id, clip, SoundTier.Small, NoiseJitter, HandInterval, HandPriority, maxVoices: 3);
        }

        // 이어 하기: 칸마다 cue 가 따로라 앞 칸의 울림이 다음 칸에 끊기지 않는다
        private static SoundSpec Chain(SoundId id, string clip)
        {
            return new SoundSpec(id, clip, SoundTier.Small, 0f, HandInterval, HandPriority, maxVoices: 2, isChain: true);
        }

        private static SoundSpec Tone(SoundId id, string clip, SoundTier tier)
        {
            return new SoundSpec(id, clip, tier, 0f, HandInterval, tier > SoundTier.Small ? RewardPriority : HandPriority);
        }

        // 동물과 펫. 높이를 조금 흔든다: 미끄러지는 소리라 음계가 없다
        private static SoundSpec Voice(SoundId id, string clip)
        {
            return new SoundSpec(id, clip, SoundTier.Small, NoiseJitter, CreatureInterval, VoicePriority);
        }

        private static SoundSpec Step(SoundId id, string clip)
        {
            return new SoundSpec(id, clip, SoundTier.Step, StepJitter, StepInterval, StepPriority);
        }

        private static SoundSpec Ui(SoundId id, string clip, float minInterval)
        {
            return new SoundSpec(id, clip, SoundTier.Ui, 0f, minInterval, HandPriority);
        }

        /// <summary>소리 하나의 값.</summary>
        private readonly struct SoundSpec
        {
            private const int DefaultMaxVoices = 2;

            public SoundSpec(
                SoundId id,
                string clip,
                SoundTier tier,
                float jitter,
                float minInterval,
                int priority,
                int maxVoices = DefaultMaxVoices,
                bool isChain = false)
            {
                Id = id;
                Clip = clip;
                Tier = tier;
                Jitter = jitter;
                MinInterval = minInterval;
                Priority = priority;
                MaxVoices = maxVoices;
                IsChain = isChain;
            }

            public SoundId Id { get; }
            public string Clip { get; }
            public SoundTier Tier { get; }
            public float Jitter { get; }
            public float MinInterval { get; }
            public int Priority { get; }
            public int MaxVoices { get; }
            public bool IsChain { get; }
        }
    }
}
