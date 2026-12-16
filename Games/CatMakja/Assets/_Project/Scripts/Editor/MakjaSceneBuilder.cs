using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CatGames.Cats;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.UI;
using CatGames.CatMakja.View;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// Boot, Title, Game 씬의 내용을 만든다. Title 은 TitleBuilder 가 맡고, Game 은 진짜 그림의 판에 HUD(HudBuilder)와 창들(CardBuilder), 소리와 진동을 더한 것이다.
    /// 캔버스의 길이는 기준 1080×1920 의 단위다. 가장 작은 폰(750×1334)에서 1 단위가 0.35 pt 라 누르는 것의 높이는 128 이상이다 (44 pt).
    /// </summary>
    public static class MakjaSceneBuilder
    {
        internal const string BootstrapName = "GameBootstrap";
        internal const string SessionName = "GameSession";
        internal const string PracticeName = "PracticeSession";
        internal const string LanguageButtonPrefix = "LanguageButton_";

        [MenuItem("CatGames/Makja/Build Game Scenes (overwrites)")]
        public static void Build()
        {
            BuildBoot();
            TitleBuilder.Build();
            BuildGame();
            ProjectSetup.RegisterBuildScenes();
        }

        private static void BuildBoot()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.BootScene, UiPalette.Cream, out _);
            new GameObject(BootstrapName, typeof(GameBootstrap));
            SceneKit.Save(scene);
        }

        private static void BuildGame()
        {
            Scene scene = SceneKit.OpenEmptied(MakjaPaths.GameScene, Color.black, out Camera camera);

            MatchRunner match = ProtoSceneBuilder.AddMatch(camera, out PaintedMatchView view);
            var runner = new SerializedObject(match);
            SceneKit.Find(runner, "_isStaged").boolValue = true;
            runner.ApplyModifiedPropertiesWithoutUndo();

            // 연습은 GameSession 이 청받았을 때만 켠다
            var practiceAsset = MakjaDataBuilder.LoadRequired<PracticeAsset>(MakjaPaths.Practice);
            var practiceObject = new GameObject(PracticeName);
            practiceObject.SetActive(false);
            var practice = new SerializedObject(practiceObject.AddComponent<PracticeSession>());
            SceneKit.SetObject(practice, "_match", match);
            SceneKit.SetObject(practice, "_practice", practiceAsset);
            practice.ApplyModifiedPropertiesWithoutUndo();

            var session = new SerializedObject(new GameObject(SessionName).AddComponent<GameSession>());
            SceneKit.SetObject(session, "_match", match);
            SceneKit.SetObject(session, "_cup", MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.Cup));
            SceneKit.SetObject(session, "_league", MakjaDataBuilder.LoadRequired<CupAsset>(MakjaPaths.League));
            SceneKit.SetObject(session, "_menu", MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu));
            SceneKit.SetObject(session, "_furs", MakjaDataBuilder.LoadRequired<HeroFursAsset>(MakjaPaths.HeroFurs));
            SceneKit.SetObject(session, "_practiceData", practiceAsset);
            SceneKit.SetObject(session, "_practice", practiceObject.GetComponent<PracticeSession>());
            session.ApplyModifiedPropertiesWithoutUndo();

            var painted = new SerializedObject(view);
            SceneKit.SetObjects(painted, "_maps", System.Array.ConvertAll(System.Enum.GetNames(typeof(MapKind)), kind => (Object)MakjaDataBuilder.LoadRequired<MapAsset>(MakjaPaths.Map(kind))));
            SceneKit.SetObject(painted, "_camera", camera);
            SceneKit.SetObject(painted, "_art", MakjaDataBuilder.LoadRequired<MatchArtAsset>(MakjaPaths.MatchArt));
            SceneKit.SetObject(painted, "_catPrefab", MakjaDataBuilder.LoadRequired<CatView>(MakjaPaths.MatchCatPrefab));
            SceneKit.SetObject(painted, "_move", MakjaDataBuilder.LoadRequired<CatMoveAsset>(MakjaPaths.CatMove));
            SceneKit.SetObject(painted, "_itemFx", MakjaDataBuilder.LoadRequired<ItemFxAsset>(MakjaPaths.ItemFx));
            SceneKit.SetObject(painted, "_hazardFx", MakjaDataBuilder.LoadRequired<HazardFxAsset>(MakjaPaths.HazardFx));
            SceneKit.SetObject(painted, "_impactFx", MakjaDataBuilder.LoadRequired<ImpactFxAsset>(MakjaPaths.ImpactFx));
            SceneKit.SetObject(painted, "_stickerPrefab", MakjaDataBuilder.LoadRequired<WordSticker>(MakjaPaths.WordStickerPrefab));
            painted.ApplyModifiedPropertiesWithoutUndo();

            var audio = new SerializedObject(match.gameObject.AddComponent<MatchAudio>());
            SceneKit.SetObject(audio, "_match", match);
            SceneKit.SetObject(audio, "_set", MakjaDataBuilder.LoadRequired<AudioSetAsset>(MakjaPaths.AudioSet));
            audio.ApplyModifiedPropertiesWithoutUndo();
            var cards = new SerializedObject(match.gameObject.AddComponent<CardAudio>());
            SceneKit.SetObject(cards, "_set", MakjaDataBuilder.LoadRequired<AudioSetAsset>(MakjaPaths.AudioSet));
            cards.ApplyModifiedPropertiesWithoutUndo();
            var haptics = new SerializedObject(match.gameObject.AddComponent<MatchHaptics>());
            SceneKit.SetObject(haptics, "_match", match);
            haptics.ApplyModifiedPropertiesWithoutUndo();

            var commentary = new SerializedObject(match.gameObject.AddComponent<MatchCommentary>());
            SceneKit.SetObject(commentary, "_match", match);
            SceneKit.SetObject(commentary, "_set", MakjaDataBuilder.LoadRequired<CommentarySetAsset>(MakjaPaths.CommentarySet));
            SceneKit.Find(commentary, "_nameKeyPrefix").stringValue = MakjaStrings.CatPrefix;
            commentary.ApplyModifiedPropertiesWithoutUndo();

            HudBuilder.Build(out Button skipArea);
            ReplayBuilder.Build();
            CardBuilder.BuildCards(skipArea);
            PracticeBuilder.Build();
            CardBuilder.BuildResult();
            CardBuilder.BuildReward();
            CardBuilder.BuildPause(SettingsBuilder.Build(false));
            SceneKit.Save(scene);
        }
    }
}
