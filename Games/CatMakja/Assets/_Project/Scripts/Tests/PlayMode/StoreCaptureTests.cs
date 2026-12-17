using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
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
    /// 그림마다 같은 이름의 .json 에 그 장면에서 꼭 보여야 하는 것(고양이, 오이)의 상자를 적는다. 그 둘레를 크게 자르는 것과 띠 문구는 Art/Pipeline/makja/store_shots.py 가 한다.
    /// 환경 변수 CATMAKJA_STORE_DIR 이 없으면 건너뛴다 (Docs/CatMakja/store/README.md).
    /// </summary>
    public sealed class StoreCaptureTests : GameSceneTestBase
    {
        private const string DirVariable = "CATMAKJA_STORE_DIR";
        private const int DepthBits = 24;
        private const int FrontOrder = 20000;
        private const float CanvasDistance = 1f;
        private const int MaxFrames = 20000;

        // 찍기 바로 앞 이 시간 안에 그 사건이 나야 한다 (글자 딱지가 0.5 s 떠 있다)
        private const float LeadSeconds = 0.4f;

        // 고양이 한 마리가 화면에서 차지하는 상자 (u, 발 기준): 깃발과 꼬리까지
        private const float CatHalfWidth = 1.1f;
        private const float CatBelow = 0.5f;
        private const float CatAbove = 2.7f;
        private const float ItemHalf = 0.7f;

        // 첫 장의 조건: 깃발 고양이 앞에 막는 둘이 이 거리 안에 서 있고 그 사이에 길목이 있다
        private const float ChokeGroup = 4.5f;
        private const float ChokeNear = 4.5f;

        // 크기와 위아래 안전 영역 (px): 6.9", 6.3", iPad 13". 애플이 크기를 더하면 여기와 store_shots.py 의 SIZES 에 더한다.
        // 첫 장의 순간. 씨앗과 시각은 손이 둔 경기들에서 조건이 맞는 것을 찾아 눈으로 골랐다.
        private const string ChokeCourse = "AlleyA";
        private const uint ChokeSeed = 2u;
        private const float ChokeSeconds = 13.95f;

        private static readonly (int Width, int Height, float Top, float Bottom)[] Sizes =
        {
            (1320, 2868, 186f, 102f),
            (1206, 2622, 186f, 102f),
            (2064, 2752, 48f, 40f),
        };

        private readonly List<Vector2> _subjects = new List<Vector2>();
        private readonly List<Vector2> _extents = new List<Vector2>();
        private string _dir;
        private Vector2 _eventAt;
        private bool _hasEvent;
        private SimEventType _waited;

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
                yield return PlayToChoke("1_choke", ChokeCourse, ChokeSeed, ChokeSeconds);
                yield return Play("2_cucumber", "LivingA", ItemKind.Cucumber, false, 23u, 4.00f, SimEventType.CucumberScare);
                yield return Play("3_grit", "MarketA", ItemKind.None, true, 1u, 31.82f, SimEventType.ArmorOn);
                yield return ShootLineup();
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
            _subjects.Clear();
            SaveAll("5_stickers");
        }

        private IEnumerator ShootLineup()
        {
            ChooseCourse("RooftopA");
            Director.ChooseItem(ItemKind.Yarn);
            while (!Director.CanSkip) Match.Advance(Frame, default);
            yield return new WaitForSecondsRealtime(1f);
            _subjects.Clear();
            SaveAll("4_lineup");
        }

        // 첫 장: 깃발 든 내 고양이 하나와 길목을 막아선 둘. 손이 둔 경기의 그 순간이 정말 그런 장면인지 보고 찍는다.
        private IEnumerator PlayToChoke(string name, string course, uint seed, float at)
        {
            ChooseCourse(course);
            Director.Begin(seed, true);
            Director.ChooseItem(ItemKind.None);
            Services.Get<EventBus>().Publish(new MatchBegan());
            yield return RunUntil(ItemKind.None, at);
            World world = Director.World;
            CatBody runner = world.Runner;
            string moved = name + ": 이 씨앗의 이 순간이 그 장면이 아니다. 경기의 값이 바뀌었으면 새 순간을 고른다";
            Assert.IsTrue(Director.PlayerRuns, moved);
            _subjects.Clear();
            _extents.Clear();
            float choke = float.MaxValue;
            foreach (ChokeData each in world.Course.Chokes)
            {
                if (each.Y > runner.Y) choke = Mathf.Min(choke, each.Y - runner.Y);
            }

            Assert.Less(choke, ChokeNear, moved + " (길목이 멀다)");
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                if (i != World.RunnerIndex)
                {
                    Assert.Greater(cat.Y, runner.Y, moved + " (막는 고양이가 뒤에 있다)");
                    Assert.Less(Vector2.Distance(new Vector2(cat.X, cat.Y), new Vector2(runner.X, runner.Y)), ChokeGroup, moved + " (막는 고양이가 멀다)");
                }

                AddCat(cat);
            }

            yield return null;
            SaveAll(name);
        }

        // 손이 이 씨앗의 경기를 두다가 시계가 at 이 된 순간을 찍는다. 그 사건이 바로 앞 LeadSeconds 안에 났는지 본다.
        // 중계의 줄은 기다리지 않는다: 줄이 뜨는지는 앞의 줄과 띠 뒤의 고양이에 달려 있어 언어마다 달라지고 (실측), 잘라 낸 그림에는 자막의 띠가 들어오지 않는다.
        private IEnumerator Play(string name, string course, ItemKind item, bool runsFirst, uint seed, float at, SimEventType type)
        {
            ChooseCourse(course);
            _waited = type;
            Director.SimEventRaised -= OnEvent;
            Director.Begin(seed, runsFirst);
            Director.ChooseItem(item);
            Services.Get<EventBus>().Publish(new MatchBegan());
            yield return RunUntil(item, at - LeadSeconds);
            _hasEvent = false;
            Director.SimEventRaised += OnEvent;
            yield return RunUntil(item, at);
            Director.SimEventRaised -= OnEvent;
            Assert.IsTrue(_hasEvent, name + ": 이 씨앗의 이 순간에 그 사건이 없다. 경기의 값이 바뀌었으면 새 순간을 고른다");
            yield return null;
            Aim(type);
            SaveAll(name);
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

        // 그 사건의 주인공들: 당한 고양이, 사건이 난 자리(오이), 그 곁의 고양이들
        private void Aim(SimEventType type)
        {
            const float Near = 2.5f;
            World world = Director.World;
            _subjects.Clear();
            _extents.Clear();
            if (type == SimEventType.CucumberScare)
            {
                _subjects.Add(_eventAt);
                _extents.Add(new Vector2(ItemHalf, ItemHalf));
            }

            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                bool isNear = Vector2.Distance(new Vector2(cat.X, cat.Y), new Vector2(world.Runner.X, world.Runner.Y)) < Near;
                if (i == World.RunnerIndex || isNear) AddCat(cat);
            }

            // 그 사건의 글자 딱지 ("오이다!", "근성!") 도 잘리지 않게
            foreach (WordSticker sticker in Object.FindObjectsByType<WordSticker>())
            {
                if (!sticker.IsShown) continue;
                Bounds plate = sticker.GetComponentInChildren<SpriteRenderer>().bounds;
                _subjects.Add(plate.center);
                _extents.Add(plate.extents);
            }
        }

        private void AddCat(CatBody cat)
        {
            _subjects.Add(new Vector2(cat.X, cat.Y + (CatAbove - CatBelow) * 0.5f));
            _extents.Add(new Vector2(CatHalfWidth, (CatAbove + CatBelow) * 0.5f));
        }

        private void OnEvent(SimEvent e)
        {
            _hasEvent |= e.Type == _waited;

            // 놀래킨 오이의 자리는 오이가 사라지는 사건에 실려 온다
            bool isCucumberGone = e.Type == SimEventType.ItemGone && Mathf.RoundToInt(e.Value) == (int)ItemKind.Cucumber;
            if (isCucumberGone && _waited == SimEventType.CucumberScare) _eventAt = new Vector2(e.X, e.Y);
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
                string file = Path.Combine(_dir, LocaleCode + "_" + width + "x" + height + "_" + name);
                File.WriteAllBytes(file + ".png", picture.EncodeToPNG());
                File.WriteAllText(file + ".json", Boxes(camera));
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

        // 꼭 보여야 하는 것들의 상자를 화면의 0..1 로 (왼쪽 아래가 0). 비어 있으면 화면 전체를 쓴다.
        private string Boxes(Camera camera)
        {
            var text = new StringBuilder("{\"boxes\": [");
            for (int i = 0; i < _subjects.Count; i++)
            {
                Vector2 low = camera.WorldToViewportPoint(_subjects[i] - _extents[i]);
                Vector2 high = camera.WorldToViewportPoint(_subjects[i] + _extents[i]);
                if (i > 0) text.Append(", ");
                text.AppendFormat(CultureInfo.InvariantCulture, "[{0:0.0000}, {1:0.0000}, {2:0.0000}, {3:0.0000}]", low.x, low.y, high.x, high.y);
            }

            return text.Append("]}\n").ToString();
        }
    }
}
