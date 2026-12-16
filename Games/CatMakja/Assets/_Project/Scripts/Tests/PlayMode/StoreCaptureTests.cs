using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Stickers;
using CatGames.CatMakja.View;
using CatGames.Core;
using CatGames.Core.Events;
using CatGames.UI;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// App Store 스크린샷의 바탕: 다섯 장면 × 두 언어 × 애플이 받는 크기 셋. 경기의 장면은 손이 실제로 둔 경기에서 그 순간이 왔을 때 찍는다 (고양이를 옮겨 놓지 않는다).
    /// 환경 변수 CATMAKJA_STORE_DIR 이 없으면 건너뛴다. 띠 문구는 Art/Pipeline/makja/store_shots.py 가 얹는다 (Docs/CatMakja/store/README.md).
    /// </summary>
    public sealed class StoreCaptureTests : GameSceneTestBase
    {
        private const string DirVariable = "CATMAKJA_STORE_DIR";
        private const int DepthBits = 24;
        private const int FrontOrder = 20000;
        private const float CanvasDistance = 1f;
        private const int MaxFrames = 20000;
        private const int MaxTries = 12;

        // 자막은 실제 시간으로 들어오고 쉰다. 앞당기는 시간이 짧아야 그 사이의 자막이 그 사건의 것이다.
        private const float LeadSeconds = 0.4f;
        private const float QuietSeconds = 4f;
        private const float CaptionInSeconds = 0.4f;

        // 크기와 위아래 안전 영역 (px): 6.9", 6.3", iPad 13". 애플이 크기를 더하면 여기와 store_shots.py 의 SIZES 에 더한다.
        private static readonly (int Width, int Height, float Top, float Bottom)[] Sizes =
        {
            (1320, 2868, 186f, 102f),
            (1206, 2622, 186f, 102f),
            (2064, 2752, 48f, 40f),
        };

        private string _dir;
        private bool _hasEvent;
        private SimEventType _waited;
        private bool _hasCaption;

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator Capture_Store_FiveScenesInBothLanguages()
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            foreach (SystemLanguage language in new[] { SystemLanguage.Korean, SystemLanguage.English })
            {
                yield return Relaunch(language);
                SeedEverythingOpen();
                Services.Get<PlayerProfile>().ChooseFur("CheeseTabby");
                yield return BootToTitle();
                yield return ShootPages();
                yield return BootToTitle();
                yield return Tap(FreeButton);
                yield return Tap(FreeCard + "/StartButton");
                yield return WaitForScene(SceneNames.Game);
                yield return null;
                Match.enabled = false;
                Services.Get<EventBus>().Subscribe<CommentaryShown>(OnCaption);
                yield return Play("1_shove", "AlleyA", ItemKind.None, true, 14u, 10.97f, SimEventType.Hit);
                yield return Play("2_cucumber", "LivingA", ItemKind.Cucumber, false, 23u, 10.40f, SimEventType.CucumberScare);
                yield return Play("3_grit", "MarketA", ItemKind.None, true, 3u, 29.25f, SimEventType.ArmorOn);
                yield return ShootLineup();
                Services.Get<EventBus>().Unsubscribe<CommentaryShown>(OnCaption);
            }
        }

        // 스티커북은 모으는 중의 모습이다
        private IEnumerator ShootPages()
        {
            StickerSet some = default;
            for (int i = 0; i < StickerSet.StickerCount; i++)
            {
                if (i % 4 != 3) some = some.With((StickerId)i);
            }

            Services.Get<StickerBook>().Add(some);
            yield return Tap(StickersButton);
            yield return Tap(StickersCanvas + "/Card/Sticker_" + StickerId.OwnCucumber);
            yield return new WaitForSecondsRealtime(1f);
            SaveAll("5_stickers");
        }

        private IEnumerator ShootLineup()
        {
            ChooseCourse("RooftopA");
            Director.ChooseItem(ItemKind.Yarn);
            while (!Director.CanSkip) Match.Advance(Frame, default);
            yield return new WaitForSecondsRealtime(1f);
            SaveAll("4_lineup");
        }

        // 손이 이 씨앗의 경기를 두다가 시계가 at 이 된 순간을 찍는다. 경기는 씨앗이 정하지만 중계는 실제 시간으로 쉬므로, 그 사건에 중계가 따라붙을 때까지 다시 둔다.
        private IEnumerator Play(string name, string course, ItemKind item, bool runsFirst, uint seed, float at, SimEventType type)
        {
            ChooseCourse(course);
            _waited = type;
            for (int i = 0; i < MaxTries; i++)
            {
                Director.SimEventRaised -= OnEvent;
                Director.Begin(seed, runsFirst);
                Director.ChooseItem(item);
                Services.Get<EventBus>().Publish(new MatchBegan());
                yield return RunUntil(item, at - LeadSeconds);

                // 앞의 자막이 나가고 중계가 다시 말할 수 있을 때까지
                yield return new WaitForSecondsRealtime(QuietSeconds);
                _hasEvent = false;
                _hasCaption = false;
                Director.SimEventRaised += OnEvent;
                yield return RunUntil(item, at);
                yield return new WaitForSecondsRealtime(CaptionInSeconds);
                Director.SimEventRaised -= OnEvent;
                Assert.IsTrue(_hasEvent, name + ": 이 씨앗의 이 순간에 그 사건이 없다. 경기의 값이 바뀌었으면 새 순간을 고른다");
                if (!_hasCaption) continue;
                SaveAll(name);
                yield break;
            }

            Assert.Fail(name + ": 중계가 따라붙지 않았다");
        }

        private static IEnumerator RunUntil(ItemKind item, float seconds)
        {
            for (int i = 0; i < MaxFrames; i++)
            {
                if (Director.Stage == MatchStage.Run && Director.World.ClockSeconds >= seconds - Frame * 0.5f) yield break;
                Step(item);
            }

            Assert.Fail("시계가 " + seconds + " 초에 닿지 않았다");
        }

        private static void Step(ItemKind item)
        {
            if (Director.CanSkip) Match.Skip();

            // 막을 때 오이는 깃발 고양이가 올라오는 길목에 놓는다
            bool isItemTime = item != ItemKind.None && Director.Stage == MatchStage.Run
                && Mathf.Abs(Director.World.GetCat(Director.PlayerCat).Y - Director.World.Runner.Y - 4f) < 3f;
            if (isItemTime) Director.QueueItem();
            Match.Advance(Frame, ScriptedPlayer.Think(Director));
        }

        private void OnEvent(SimEvent e)
        {
            _hasEvent |= e.Type == _waited;
        }

        private void OnCaption(CommentaryShown shown)
        {
            _hasCaption = true;
        }

        private void SaveAll(string name)
        {
            Camera camera = Camera.main;
            var canvases = new List<Canvas>();
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay) canvases.Add(canvas);
            }

            foreach ((int width, int height, float top, float bottom) in Sizes)
            {
                var texture = new RenderTexture(width, height, DepthBits);
                camera.targetTexture = texture;
                if (Match != null && Director.Stage != MatchStage.Lineup)
                {
                    camera.GetComponent<MatchCamera>().Snap(Director.DrawY(Director.PlayerCat), Director.DrawY(World.RunnerIndex), Director.PlayerRuns);
                }

                foreach (Canvas canvas in canvases)
                {
                    // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = CanvasDistance;
                    canvas.sortingOrder += FrontOrder;
                }

                Canvas.ForceUpdateCanvases();
                foreach (Canvas canvas in canvases)
                {
                    // SafeAreaFitter 는 Screen 의 크기로 잰다. 그 기준으로 이 기기의 여백(픽셀)이 나오게 넘긴다.
                    if (canvas.TryGetComponent(out SafeAreaFitter fitter)) fitter.Apply(new Rect(0f, bottom, Screen.width, Screen.height - top - bottom));
                }

                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = texture;
                var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                picture.Apply();
                File.WriteAllBytes(Path.Combine(_dir, LocaleCode + "_" + width + "x" + height + "_" + name + ".png"), picture.EncodeToPNG());
                RenderTexture.active = null;
                Object.Destroy(picture);
                foreach (Canvas canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder -= FrontOrder;
                }

                camera.targetTexture = null;
                texture.Release();
                Object.Destroy(texture);
            }
        }
    }
}
