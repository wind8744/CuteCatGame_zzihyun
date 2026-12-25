using System;
using UnityEditor;
using UnityEngine;
using CatGames.Cats;
using CatGames.Cats.Editor;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.View;
using TMPro;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 경기를 그리는 에셋: 고양이의 그림(`SO_CatLook_*`), 함께 쓰는 그림(`SO_MatchArt_Main`), 맵(`SO_Map_*`)과 장치(`SO_HazardFx_Main`), 고양이 프리팹(`P_MatchCat`).
    /// 그림과 수치를 들여온 뒤에 부른다 (MakjaWorldBuilder).
    /// </summary>
    public static class MakjaViewBuilder
    {
        private const string CommonGroup = "Common";
        private const string FxGroup = "Fx";
        private const string PropsGroup = "Props";
        private const string PoseSetPrefix = CatPoseSetBuilder.PoseSetsFolder + "/SO_CatPoseSet_";
        private const string RunBackPrefix = CatPoseSetBuilder.PoseSetsFolder + "/SO_CatRunBackSet_";
        private const string ActionPrefix = CatPoseSetBuilder.PoseSetsFolder + "/SO_CatActionSet_";
        private const string BackingPrefix = "SPR_HeroBacking_";
        private const string DefaultLook = "HeroCheeseTabby";
        private const int ChokeNumbers = 5;
        private const int GritPips = 3;

        // 그림자와 고리는 발바닥 줄보다 조금 위 (발이 원의 앞쪽에 선다)
        private const float GroundMarkY = -0.32f;

        // 글자 딱지의 글 (u). 터진 모양의 안쪽에 든다.
        private const float StickerFontSize = 9.6f;
        private static readonly Vector2 StickerWordSize = new Vector2(1.9f, 1f);
        private static readonly Color32 Ink = new Color32(35, 29, 36, 255);

        [MenuItem("CatGames/Makja/Build View Assets (overwrites)")]
        public static void Build()
        {
            foreach (string name in LookNames())
            {
                BuildLook(name);
            }

            // 상대로 나온 주인공 고양이의 털은 맵마다 다르다 (허브 §9). M1 은 우리 편의 기본 털 하나다.
            SetLook(BalanceReport.Hero, DefaultLook);
            SetLook(BalanceReport.Mochi, BalanceReport.Mochi);
            SetLook(BalanceReport.Nabi, BalanceReport.Nabi);
            SetLook(BalanceReport.Kkami, BalanceReport.Kkami);
            BuildHeroFurs();
            BuildOnlineKit();
            StickerPageBuilder.BuildAlbum();

            // 수치만 있다. 사람이 고친 값을 지키고 파일의 모양만 지금의 필드에 맞춘다.
            EditorUtility.SetDirty(MakjaDataBuilder.LoadOrCreate<CatMoveAsset>(MakjaPaths.CatMove));
            EditorUtility.SetDirty(MakjaDataBuilder.LoadOrCreate<ImpactFxAsset>(MakjaPaths.ImpactFx));
            MakjaDataBuilder.LoadOrCreate<ItemFxAsset>(MakjaPaths.ItemFx);
            BuildMatchMotion();
            BuildMatchArt();
            AlleyMapBuilder.Build();
            RooftopMapBuilder.Build();
            MarketMapBuilder.Build();
            LivingMapBuilder.Build();
            MapGroupBuilder.Build();

            // 수치만 있다. 사람이 고친 값을 지키고 파일의 모양만 지금의 필드에 맞춘다.
            EditorUtility.SetDirty(MakjaDataBuilder.LoadOrCreate<HazardFxAsset>(MakjaPaths.HazardFx));
            BuildCatPrefab();
            BuildStickerPrefab();
            AssetDatabase.SaveAssets();
        }

        // 주인공의 털. 첫째가 기본이고, 저장 파일에는 cats 패키지의 털 이름이 적힌다.
        private static void BuildHeroFurs()
        {
            string[] ids = CatPoseSetBuilder.HeroFurIds();
            var furs = new SerializedObject(MakjaDataBuilder.LoadOrCreate<HeroFursAsset>(MakjaPaths.HeroFurs));
            SceneKit.SetStrings(furs, "_ids", ids);
            SceneKit.SetObjects(
                furs, "_looks",
                Array.ConvertAll(ids, id => (Object)MakjaDataBuilder.LoadRequired<CatLookAsset>(MakjaPaths.CatLook(CatPoseSetBuilder.HeroName + id))));
            furs.ApplyModifiedPropertiesWithoutUndo();
        }

        // 온라인 경기의 데이터 한 벌: 경기 씬의 MatchRunner 가 받는 것 (ProtoSceneBuilder.AddMatch) 과 같은 에셋을 가리킨다.
        // 타이틀이 이것으로 지문을 잰다. 둘이 갈라지면 방에서 잰 지문이 경기의 것이 아니게 된다 (OnlineKitTests 가 지킨다).
        private static void BuildOnlineKit()
        {
            var kit = new SerializedObject(MakjaDataBuilder.LoadOrCreate<OnlineKitAsset>(MakjaPaths.OnlineKit));
            SceneKit.SetObject(kit, "_tuning", MakjaDataBuilder.LoadRequired<SimTuningAsset>(MakjaPaths.SimTuning));
            SceneKit.SetObject(kit, "_items", MakjaDataBuilder.LoadRequired<ItemTuningAsset>(MakjaPaths.ItemTuning));
            SceneKit.SetObject(kit, "_hazards", MakjaDataBuilder.LoadRequired<HazardTuningAsset>(MakjaPaths.HazardTuning));
            SceneKit.SetObject(kit, "_ai", MakjaDataBuilder.LoadRequired<AiTuningAsset>(MakjaPaths.AiTuning));
            SceneKit.SetObject(kit, "_feel", MakjaDataBuilder.LoadRequired<FeelSettingsAsset>(MakjaPaths.FeelSettings));
            SceneKit.SetObject(kit, "_player", MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(BalanceReport.Hero)));
            SceneKit.SetObject(kit, "_menu", MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu));
            SceneKit.SetObject(kit, "_furs", MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs));
            kit.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static string[] LookNames()
        {
            string[] furs = Array.ConvertAll(CatPoseSetBuilder.HeroFurIds(), fur => CatPoseSetBuilder.HeroName + fur);
            string[] residents = CatPoseSetBuilder.ResidentIds();
            var names = new string[furs.Length + residents.Length];
            furs.CopyTo(names, 0);
            residents.CopyTo(names, furs.Length);
            return names;
        }

        internal static Sprite LoadSprite(string group, string name)
        {
            return MakjaDataBuilder.LoadRequired<Sprite>(MakjaPaths.ArtFolder + "/" + group + "/" + name + ".png");
        }

        private static Object[] LoadSprites(string group, params string[] names)
        {
            return Array.ConvertAll(names, name => (Object)LoadSprite(group, name));
        }

        private static void BuildLook(string name)
        {
            CatPoseSet poses = MakjaDataBuilder.LoadRequired<CatPoseSet>(PoseSetPrefix + name + MakjaPaths.AssetExtension);
            var serialized = new SerializedObject(MakjaDataBuilder.LoadOrCreate<CatLookAsset>(MakjaPaths.CatLook(name)));
            SceneKit.SetObject(serialized, "_poses", poses);
            Array values = Enum.GetValues(typeof(CatPose));
            SerializedProperty anchors = SceneKit.Find(serialized, "_anchors");
            anchors.arraySize = values.Length;
            foreach (CatPose pose in values)
            {
                WriteAnchor(anchors.GetArrayElementAtIndex((int)pose), PoseMeasure.Measure(poses.GetSprite(pose)));
            }

            CatRunBackSet runBack = MakjaDataBuilder.LoadRequired<CatRunBackSet>(RunBackPrefix + name + MakjaPaths.AssetExtension);
            CatActionSet actions = MakjaDataBuilder.LoadRequired<CatActionSet>(ActionPrefix + name + MakjaPaths.AssetExtension);
            BuildRunBack(serialized, runBack, actions);
            BuildActions(serialized, actions);
            BuildBackings(serialized, name.StartsWith(CatPoseSetBuilder.HeroName, StringComparison.Ordinal));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // 몸싸움 자세는 꼬리와 치켜든 주먹이 머리보다 높다. 정수리의 x 는 그림과 함께 온 값을 쓴다.
        private static void BuildActions(SerializedObject look, CatActionSet actions)
        {
            SceneKit.SetObject(look, "_actions", actions);
            SerializedProperty anchors = SceneKit.Find(look, "_actionAnchors");
            CatActionPose[] poses = CatPoseSetBuilder.ActionPoses();
            anchors.arraySize = poses.Length;
            float behind = 0f;
            foreach (CatActionPose pose in poses)
            {
                Sprite sprite = actions.GetSprite(pose);
                PoseAnchor measured = PoseMeasure.Measure(sprite, out _, out float tail);
                var crown = new Vector2(actions.GetCrown(pose).x, measured.Crown.y);
                WriteAnchor(anchors.GetArrayElementAtIndex((int)pose - 1), new PoseAnchor(crown, measured.Center));
                bool isSide = pose == CatActionPose.RunSideA || pose == CatActionPose.RunSideB || pose == CatActionPose.ShoveSide;
                if (isSide) behind = Mathf.Max(behind, tail);
            }

            SceneKit.Find(look, "_sideReach").floatValue = behind;
        }

        // 내 고양이의 받침은 주인공만 있다. 털 셋이 같은 그림이라 받침도 하나다.
        private static void BuildBackings(SerializedObject look, bool isHero)
        {
            if (!isHero)
            {
                SceneKit.SetObjects(look, "_backings", Array.Empty<Object>());
                return;
            }

            // CatLookAsset.GetBacking 의 순서: 표준 자세 다섯 (걷기와 시무룩은 이 게임이 보이는 그림의 것), 뒷모습 둘, 몸싸움 자세 다섯
            string[] names =
            {
                "Stand", "RunSide_A", "Happy", "Tearful", "Sleep", "RunBack_L", "RunBack_R", "RunSide_A", "RunSide_B", "ShoveSide", "ShoveBack", "Tearful",
            };
            if (names.Length != CatLookAsset.BackingCount) throw new InvalidOperationException("받침 그림의 수가 CatLookAsset 과 다르다");
            SceneKit.SetObjects(look, "_backings", Array.ConvertAll(names, pose => (Object)LoadSprite(FxGroup, BackingPrefix + pose)));
        }

        // 뒷모습은 꼬리가 머리 높이까지 올라와 머리의 가운데를 픽셀로 잴 수 없다. 정수리의 x 는 그림과 함께 온 값을 쓴다.
        private static void BuildRunBack(SerializedObject look, CatRunBackSet runBack, CatActionSet actions)
        {
            SceneKit.SetObject(look, "_runBack", runBack);
            SerializedProperty anchors = SceneKit.Find(look, "_runBackAnchors");
            CatRunBackStep[] steps = { CatRunBackStep.Left, CatRunBackStep.Right };
            anchors.arraySize = steps.Length;
            float farthest = 0f;
            for (int i = 0; i < steps.Length; i++)
            {
                PoseAnchor measured = PoseMeasure.Measure(runBack.GetSprite(steps[i]), out float reach);
                farthest = Mathf.Max(farthest, reach);
                var crown = new Vector2(runBack.GetCrown(steps[i]).x, measured.Crown.y);
                WriteAnchor(anchors.GetArrayElementAtIndex(i), new PoseAnchor(crown, measured.Center));
            }

            // 위로 밀치는 그림도 뒷모습이다: 치켜든 주먹과 꼬리의 밖에 표시가 선다
            PoseMeasure.Measure(actions.GetSprite(CatActionPose.ShoveBack), out float shove);
            SceneKit.Find(look, "_runBackReach").floatValue = Mathf.Max(farthest, shove);
        }

        private static void WriteAnchor(SerializedProperty anchor, PoseAnchor value)
        {
            anchor.FindPropertyRelative("_crown").vector2Value = value.Crown;
            anchor.FindPropertyRelative("_center").vector2Value = value.Center;
        }

        private static void SetLook(string persona, string look)
        {
            var serialized = new SerializedObject(MakjaDataBuilder.LoadRequired<PersonaAsset>(MakjaPaths.Persona(persona)));
            SceneKit.SetObject(serialized, "_look", MakjaDataBuilder.LoadRequired<CatLookAsset>(MakjaPaths.CatLook(look)));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // 공통 표를 그대로 베끼고 걷기와 달리기의 튐만 뺀다: 발 구르기는 CatView 가 간 거리로 세어 만든다.
        private static void BuildMatchMotion()
        {
            CatMotion standard = MakjaDataBuilder.LoadRequired<CatMotion>(MakjaPaths.CatMotion);
            CatMotion match = MakjaDataBuilder.LoadOrCreate<CatMotion>(MakjaPaths.MatchMotion);
            string name = match.name;
            EditorUtility.CopySerialized(standard, match);
            match.name = name;
            var serialized = new SerializedObject(match);
            SerializedProperty states = SceneKit.Find(serialized, "_states");
            foreach (CatAnimState state in new[] { CatAnimState.Walk, CatAnimState.Run })
            {
                SerializedProperty motion = states.GetArrayElementAtIndex((int)state);
                motion.FindPropertyRelative("_hopHeight").floatValue = 0f;
                motion.FindPropertyRelative("_hopsPerSecond").floatValue = 0f;
                motion.FindPropertyRelative("_squash").floatValue = 0f;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMatchArt()
        {
            var art = new SerializedObject(MakjaDataBuilder.LoadOrCreate<MatchArtAsset>(MakjaPaths.MatchArt));
            SceneKit.SetObject(art, "_spriteMaterial", MakjaDataBuilder.LoadRequired<Material>(MakjaPaths.SpriteMaterial));
            SceneKit.SetObject(art, "_shadow", LoadSprite(FxGroup, "SPR_Shadow_Cat"));
            SceneKit.SetObject(art, "_allyRing", LoadSprite(FxGroup, "SPR_TeamRing_Ally"));
            SceneKit.SetObject(art, "_enemyRing", LoadSprite(FxGroup, "SPR_TeamRing_Enemy"));
            SceneKit.SetObject(art, "_playerArrow", LoadSprite(FxGroup, "SPR_PlayerArrow_Idle"));
            SceneKit.SetObject(art, "_partnerMark", LoadSprite(FxGroup, "SPR_PartnerMark_Idle"));
            SceneKit.SetObjects(art, "_flags", new Object[] { LoadSprite(PropsGroup, "SPR_FishFlag_A"), LoadSprite(PropsGroup, "SPR_FishFlag_B") });
            SceneKit.SetObject(art, "_gritEmpty", LoadSprite(FxGroup, "SPR_Grit_Empty"));
            SceneKit.SetObject(art, "_gritFull", LoadSprite(FxGroup, "SPR_Grit_Full"));
            SceneKit.SetObject(art, "_gritAura", LoadSprite(FxGroup, "SPR_Grit_Aura"));
            SceneKit.SetObject(art, "_gapPost", LoadSprite(CommonGroup, "SPR_Gap_Post"));
            SceneKit.SetObject(art, "_gapMark", LoadSprite(CommonGroup, "SPR_Gap_Mark"));
            var numbers = new Object[ChokeNumbers];
            for (int i = 0; i < numbers.Length; i++)
            {
                numbers[i] = LoadSprite(CommonGroup, "SPR_ChokeNumber_" + (i + 1));
            }

            SceneKit.SetObjects(art, "_chokeNumbers", numbers);
            SceneKit.SetObject(art, "_recordLine", LoadSprite(FxGroup, "SPR_RecordLine_Idle"));
            SceneKit.SetObject(art, "_archPost", LoadSprite(CommonGroup, "SPR_FinishArch_Post"));
            SceneKit.SetObject(art, "_archBanner", LoadSprite(CommonGroup, "SPR_FinishArch_Banner"));
            SceneKit.SetObject(art, "_starBig", LoadSprite(FxGroup, "SPR_HitStar_Big"));
            SceneKit.SetObject(art, "_starSmall", LoadSprite(FxGroup, "SPR_HitStar_Small"));
            SceneKit.SetObject(art, "_speedLine", LoadSprite(FxGroup, "SPR_SpeedLine_Idle"));
            SceneKit.SetObjects(art, "_dust", LoadSprites(FxGroup, "SPR_Dust_1", "SPR_Dust_2", "SPR_Dust_3"));
            SceneKit.SetObjects(art, "_confetti", LoadSprites(FxGroup, "SPR_Confetti_FishBone", "SPR_Confetti_Pink", "SPR_Confetti_Mint"));
            SceneKit.SetObject(art, "_sparrowSit", LoadSprite(FxGroup, "SPR_Sparrow_Sit"));
            SceneKit.SetObject(art, "_sparrowHop", LoadSprite(FxGroup, "SPR_Sparrow_Hop"));
            SceneKit.SetObject(art, "_yarnBall", LoadSprite(PropsGroup, "SPR_Yarn_Ball"));
            SceneKit.SetObject(art, "_yarnUnravelled", LoadSprite(PropsGroup, "SPR_Yarn_Unravelled"));
            SceneKit.SetObject(art, "_boxWorn", LoadSprite(PropsGroup, "SPR_Box_Worn"));
            SceneKit.SetObject(art, "_boxDented", LoadSprite(PropsGroup, "SPR_Box_Dented"));
            SceneKit.SetObject(art, "_boxScrap", LoadSprite(PropsGroup, "SPR_Box_Scrap"));
            SceneKit.SetObject(art, "_springIdle", LoadSprite(PropsGroup, "SPR_Spring_Idle"));
            SceneKit.SetObject(art, "_springPopped", LoadSprite(PropsGroup, "SPR_Spring_Popped"));
            SceneKit.SetObject(art, "_springArrow", LoadSprite(PropsGroup, "SPR_Spring_Arrow"));
            SceneKit.SetObject(art, "_cucumber", LoadSprite(PropsGroup, "SPR_Cucumber_Idle"));
            SceneKit.SetObject(art, "_vacuum", LoadSprite(PropsGroup, "SPR_Vacuum_Ride"));
            SceneKit.SetObject(art, "_dangerZone", LoadSprite(FxGroup, "SPR_DangerZone_Ring"));
            SceneKit.SetObject(art, "_dangerDash", LoadSprite(FxGroup, "SPR_DangerDash_Idle"));
            SceneKit.SetObject(art, "_frontGuard", LoadSprite(FxGroup, "SPR_FrontGuard_Arc"));
            SceneKit.SetObject(art, "_warning", LoadSprite(FxGroup, "SPR_Warning_Idle"));
            art.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildCatPrefab()
        {
            MakjaDataBuilder.EnsureFolder(MakjaPaths.PrefabsFolder);
            MatchArtAsset art = MakjaDataBuilder.LoadRequired<MatchArtAsset>(MakjaPaths.MatchArt);
            CatMotion motion = MakjaDataBuilder.LoadRequired<CatMotion>(MakjaPaths.MatchMotion);
            CatPoseSet poses = MakjaDataBuilder.LoadRequired<CatLookAsset>(MakjaPaths.CatLook(DefaultLook)).Poses;
            var root = new GameObject("P_MatchCat");
            try
            {
                var view = new SerializedObject(root.AddComponent<CatView>());
                SceneKit.SetObject(view, "_shadow", AddSprite(root.transform, "Shadow", art.Shadow, art, GroundMarkY, DrawOrder.Shadow));
                SceneKit.SetObject(view, "_ring", AddSprite(root.transform, "Ring", art.AllyRing, art, GroundMarkY, DrawOrder.Ring));
                SceneKit.SetObject(view, "_aura", AddSprite(root.transform, "Aura", art.GritAura, art, 0f, 0));

                // 기울기는 Lean, 표준 상태의 트윈은 Sprite 에 걸린다. 둘이 같은 Transform 을 다투지 않는다.
                Transform lean = AddChild(root.transform, "Lean");
                Transform body = AddChild(lean, "Body");
                SpriteRenderer picture = AddSprite(body, "Sprite", poses.GetSprite(CatPose.Stand), art, 0f, 0);
                CatAnimator animator = body.gameObject.AddComponent<CatAnimator>();
                var animated = new SerializedObject(animator);
                SceneKit.SetObject(animated, "_renderer", picture);
                SceneKit.SetObject(animated, "_poses", poses);
                SceneKit.SetObject(animated, "_motion", motion);
                animated.ApplyModifiedPropertiesWithoutUndo();
                SceneKit.SetObject(view, "_lean", lean);
                SceneKit.SetObject(view, "_animator", animator);
                SceneKit.SetObject(view, "_motion", motion);
                SceneKit.SetObject(view, "_move", MakjaDataBuilder.LoadRequired<CatMoveAsset>(MakjaPaths.CatMove));

                SceneKit.SetObject(view, "_flag", AddSprite(root.transform, "Flag", art.GetFlag(0), art, 0f, 0));
                SceneKit.SetObject(view, "_arrow", AddSprite(root.transform, "Arrow", art.PlayerArrow, art, 0f, DrawOrder.Badge));
                Transform pipRoot = AddChild(root.transform, "Grit");
                var pips = new Object[GritPips];
                for (int i = 0; i < pips.Length; i++)
                {
                    pips[i] = AddSprite(pipRoot, "Pip" + i, art.GritEmpty, art, 0f, DrawOrder.Badge);
                }

                SceneKit.SetObject(view, "_pipRoot", pipRoot);
                SceneKit.SetObjects(view, "_pips", pips);
                view.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, MakjaPaths.MatchCatPrefab, out bool saved);
                if (!saved) throw new InvalidOperationException("프리팹 저장 실패: " + MakjaPaths.MatchCatPrefab);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // 낱말마다 표에 묶인 라벨이 하나씩이다 (WordKind 의 순서)
        private static void BuildStickerPrefab()
        {
            string[] keys =
            {
                MakjaStrings.WordHit, MakjaStrings.WordCharge, MakjaStrings.WordWhiff,
                MakjaStrings.WordClash, MakjaStrings.WordGrit, MakjaStrings.WordBounce,
                MakjaStrings.WordScare, MakjaStrings.WordSpring, MakjaStrings.WordDizzy,
            };
            MatchArtAsset art = MakjaDataBuilder.LoadRequired<MatchArtAsset>(MakjaPaths.MatchArt);
            Sprite burst = LoadSprite(FxGroup, "SPR_WordSticker_Burst");
            var root = new GameObject("P_WordSticker");
            try
            {
                var sticker = new SerializedObject(root.AddComponent<WordSticker>());
                SceneKit.SetObject(sticker, "_plate", AddSprite(root.transform, "Plate", burst, art, 0f, DrawOrder.Star));
                SceneKit.SetObject(sticker, "_burst", burst);
                SceneKit.SetObject(sticker, "_puff", LoadSprite(FxGroup, "SPR_WordSticker_Puff"));
                var words = new Object[keys.Length];
                for (int i = 0; i < keys.Length; i++)
                {
                    var text = new GameObject("Word_" + (WordKind)i).AddComponent<TextMeshPro>();
                    text.transform.SetParent(root.transform, false);
                    text.rectTransform.sizeDelta = StickerWordSize;
                    text.text = MakjaStrings.English(keys[i]);
                    text.enableAutoSizing = true;
                    text.fontSizeMax = StickerFontSize;
                    text.fontSizeMin = StickerFontSize * 0.4f;
                    text.color = Ink;
                    text.alignment = TextAlignmentOptions.Midline;
                    text.textWrappingMode = TextWrappingModes.NoWrap;
                    SceneKit.Localize(text, keys[i]);
                    words[i] = text;
                }

                SceneKit.SetObjects(sticker, "_words", words);
                sticker.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, MakjaPaths.WordStickerPrefab, out bool saved);
                if (!saved) throw new InvalidOperationException("프리팹 저장 실패: " + MakjaPaths.WordStickerPrefab);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Transform AddChild(Transform parent, string name)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, MatchArtAsset art, float y, int order)
        {
            return SpriteKit.Place(parent, name, sprite, art.SpriteMaterial, new Vector2(0f, y), order);
        }
    }
}
