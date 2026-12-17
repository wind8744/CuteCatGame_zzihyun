using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.TextCore.LowLevel;
using CatGames.Cats;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using TMPro;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>Game 씬의 진짜 그림: 프레임 할당, 앞뒤 순서, 보는 쪽, 깃발과 편의 표시, 폰에서의 크기 (M1 S3).</summary>
    public sealed class GameViewTests : GameSceneTestBase
    {
        private const int MeasuredFrames = 600;
        private const int MatchFrames = 60 * 120;
        private const int WalkFrames = 30;
        private const int Visible = 40;
        private const float SmallestCatPoints = 60f;
        private const int FrameRate = 60;
        private const int LateOrder = 100000;
        private const int InputOrder = -1000;
        private const string InputUpdateName = "InputSystem.Update";

        private MatchRunner _match;
        private PaintedMatchView _view;
        private List<Action> _updates;
        private Vector2 _stick;
        private Vector2 _shove;

        [UnityTest]
        public IEnumerator Frames_SixHundredOfAMatch_AllocateNothing()
        {
            yield return OpenMatch();

            // 한 경기를 끝까지 돌려 처음 한 번만 생기는 것(글자의 자리, 델리게이트)을 먼저 만든다
            for (int i = 0; i < MatchFrames && Director.Stage != MatchStage.Result; i++) Step();
            _match.Restart();
            TestDelegate frames = StepMany;
            StepMany();
            _match.Restart();

            Assert.That(frames, Is.Not.AllocatingGCMemory(), MeasuredFrames + " 프레임에 할당이 있다");
            Assert.AreEqual(MatchStage.Run, Director.Stage, "전제: 잰 동안 경기가 돌았다");
        }

        /// <summary>네 마리가 소품 다섯을 번갈아 쓰는 600 프레임. 내 소품은 100 프레임마다 다음 것으로 채운다.</summary>
        [UnityTest]
        public IEnumerator Frames_WithEveryItemInUse_AllocateNothing()
        {
            yield return OpenMatch();
            _match.Restart();
            for (int i = 0; i < MatchFrames && Director.Stage != MatchStage.Result; i++) StepWithItems(i);
            _match.Restart();
            while (Director.Stage != MatchStage.Run) Step();
            int used = 0;
            _match.SimEventRaised += e => used += e.Type == SimEventType.ItemUsed && e.Actor == _match.Director.PlayerCat ? 1 : 0;
            TestDelegate frames = () =>
            {
                for (int i = 0; i < MeasuredFrames; i++) StepWithItems(i);
            };

            Assert.That(frames, Is.Not.AllocatingGCMemory(), MeasuredFrames + " 프레임에 할당이 있다");
            Assert.GreaterOrEqual(used, 4, "전제: 재는 동안 소품을 썼다");
        }

        /// <summary>
        /// 글꼴의 둘째 아틀라스에 있는 글자는 TMP 가 딸린 메시로 그린다. 한국어는 자막이 몇 줄 지나면 첫 장이 차서, 그 뒤의 낱말이 딱지 뒤로 숨었다.
        /// </summary>
        [UnityTest]
        public IEnumerator WordSticker_WithGlyphsInSecondAtlas_ShowsAndHidesWholeWord()
        {
            const int SmallAtlas = 256;

            // 영어 글꼴 에셋에는 원본 글꼴이 없다
            yield return Relaunch(SystemLanguage.Korean);
            yield return OpenMatch();
            WordSticker sticker = Object.FindAnyObjectByType<WordSticker>();
            TextMeshPro word = Array.Find(sticker.GetComponentsInChildren<TextMeshPro>(), label => label.name == "Word_" + WordKind.Hit);
            TMP_FontAsset small = TMP_FontAsset.CreateFontAsset(
                word.font.sourceFontFile, 90, 9, GlyphRenderMode.SDFAA, SmallAtlas, SmallAtlas, AtlasPopulationMode.Dynamic, true);
            word.font = small;
            word.text = "ABCDEFGHIJKLMNOP";
            word.ForceMeshUpdate();
            MeshRenderer[] meshes = word.GetComponentsInChildren<MeshRenderer>();
            Assert.Greater(meshes.Length, 1, "전제: 글자가 아틀라스 둘에 걸쳐 딸린 메시가 생겼다");
            int plate = sticker.GetComponentInChildren<SpriteRenderer>().sortingOrder;

            sticker.Show(WordKind.Hit, Director.World.Runner, Director.World.Runner, 0f, 1f, 0f);
            foreach (MeshRenderer mesh in meshes)
            {
                Assert.IsTrue(mesh.enabled);
                Assert.AreEqual(plate + 1, mesh.sortingOrder, mesh.name + " 이 딱지 뒤에 있다");
                Assert.Greater(mesh.transform.localScale.x * word.transform.localScale.x, 0f);
            }

            sticker.Show(WordKind.Clash, Director.World.Runner, Director.World.Runner, 0f, 1f, 0f);
            foreach (MeshRenderer mesh in meshes) Assert.IsFalse(mesh.enabled, "앞 낱말이 남아 있다");
            sticker.Hide();
            Object.Destroy(small);
        }

        private void StepWithItems(int frame)
        {
            const int Stride = 100;
            if (frame % Stride == 0 && _match.Director.Stage == MatchStage.Run)
            {
                int kind = frame / Stride % (int)ItemKind.Vacuum + 1;
                for (int i = 0; i < _match.Director.World.CatCount; i++) _match.Director.World.GiveItem(i, (ItemKind)kind, 2);
            }

            // 맞아 누운 동안의 누름은 사라지므로 자주 누른다
            if (_match.Director.Stage == MatchStage.Run && frame % 10 == 5) _match.PressItem();
            _match.Advance(Frame, ScriptedPlayer.Think(_match.Director));
        }

        /// <summary>손가락이 움직이는 600 프레임: 입력 시스템과 EventSystem, 우리 컴포넌트의 Update 와 LateUpdate 전부, 캔버스 다시 그리기를 넣어 잰다.</summary>
        [UnityTest]
        public IEnumerator Frames_WithTouchInputAndEveryUpdate_AllocateNothing()
        {
            Time.captureFramerate = FrameRate;
            yield return OpenMatch();

            // 카드가 걷혀야 엄지가 스틱에 닿는다
            Step();
            yield return null;
            _updates = CollectUpdates();
            _stick = CenterOf(StickZone);
            _shove = CenterOf(ShoveButton);
            Touch(1, TouchPhase.Began, _stick);
            yield return null;

            // 한 경기를 돌려 처음 한 번만 생기는 것을 먼저 만든다
            for (int i = 0; i < MatchFrames && Director.Stage != MatchStage.Result; i++) FullFrame(i);
            _match.Restart();
            ManyFullFrames();
            _match.Restart();
            int ticks = Director.World.ClockTicks;

            Dictionary<string, int> counts = CountAllocations();

            // 패키지의 InputSystem.Update 는 에디터에서 빈 씬, 액션 없이도 한 번에 하나를 할당한다. 우리의 입력이 거기에 보태지 않는지 본다.
            int idle = counts[InputUpdateName];
            counts.Remove(InputUpdateName);
            Assert.LessOrEqual(idle, MeasuredFrames, "입력의 처리가 할당한다");
            foreach (KeyValuePair<string, int> count in counts) Assert.AreEqual(0, count.Value, count.Key + " 이(가) " + MeasuredFrames + " 프레임에 할당한 수");
            Time.captureFramerate = 0;
            Assert.AreEqual(MatchStage.Run, Director.Stage, "전제: 잰 동안 경기가 돌았다");
            Assert.Greater(Director.World.ClockTicks, ticks);
            Assert.Greater(Gamepad.current.leftStick.ReadValue().magnitude, 0.5f, "전제: 화면의 스틱이 들어왔다");
            Assert.Greater(_updates.Count, 8, "전제: 컴포넌트들을 모았다");
        }

        [UnityTest]
        public IEnumerator Steps_WhileRunning_FollowTheDistanceAndTheWeight()
        {
            yield return OpenMatch();
            while (Director.Stage != MatchStage.Run) Step();
            int heavy = 0;
            int light = 0;
            for (int i = 0; i < 60 * 14; i++)
            {
                Step();
                for (int cat = 0; cat < Director.World.CatCount; cat++)
                {
                    CatView view = _view.GetCat(cat);
                    Assert.That(view.StepPhase, NUnit.Framework.Is.InRange(0f, 1f));
                    if (view.SteppedThisFrame && cat == 1) light++;
                    if (view.SteppedThisFrame && cat == 2) heavy++;
                }
            }

            Assert.Greater(heavy, 3, "전제: 무거운 모찌가 걸었다");
            Assert.Greater(light, 3, "전제: 가벼운 나비가 걸었다");
        }

        [UnityTest]
        public IEnumerator Cats_WholeMatch_AreDrawnWhereTheyStand()
        {
            yield return OpenMatch();
            int faced = 0;
            int tumbled = 0;
            for (int frame = 0; frame < MatchFrames && Director.Stage != MatchStage.Result; frame++)
            {
                Step();

                // 다시 보기에서는 다시 돌린 장면을 그린다
                IMatchScene scene = Director.Stage == MatchStage.Replay ? Director.Replay : (IMatchScene)Director;
                World world = scene.World;
                for (int i = 0; i < world.CatCount; i++)
                {
                    CatBody cat = world.GetCat(i);
                    CatView view = _view.GetCat(i);
                    Assert.IsTrue(view.gameObject.activeInHierarchy);
                    Assert.AreEqual(i == World.RunnerIndex, view.Flag.enabled, "깃발은 깃발 고양이만 든다");
                    Assert.AreEqual(scene.DrawY(i), view.transform.localPosition.y, 0.2f, "몸이 시뮬레이션의 자리에 있다");
                    for (int j = 0; j < i; j++)
                    {
                        SpriteRenderer mine = view.Animator.Renderer;
                        SpriteRenderer other = _view.GetCat(j).Animator.Renderer;
                        float gap = view.transform.position.y - _view.GetCat(j).transform.position.y;
                        if (gap > 0.05f) Assert.Less(mine.sortingOrder, other.sortingOrder, "위에 선 고양이가 뒤다");
                        if (gap < -0.05f) Assert.Greater(mine.sortingOrder, other.sortingOrder, "아래에 선 고양이가 앞이다");
                    }

                    if (world.Phase == TurnPhase.Done) continue;
                    if (cat.State == CatState.Lunge && Mathf.Abs(cat.LungeX) > 0.5f)
                    {
                        Assert.AreEqual(cat.LungeX < 0f, view.Animator.IsFacingLeft, "치는 쪽을 본다");
                        faced++;
                    }

                    if (cat.State == CatState.Air)
                    {
                        Assert.AreEqual(CatAnimState.Sleep, view.Animator.State, "날아가는 고양이는 몸을 만다");
                        tumbled++;
                    }

                    // 뒷모습과 몸싸움 자세의 깃대는 귀 끝이 아니라 귀 사이의 정수리에서 잰다 (RunBackTests, ActionPoseTests)
                    if (view.Flag.enabled && !view.Animator.IsShowingRunBack && !view.Animator.IsShowingAction)
                    {
                        float above = view.CrownY - view.Flag.transform.localPosition.y;
                        Assert.That(above, NUnit.Framework.Is.InRange(0.2f, 0.4f), "깃대는 지금 자세의 정수리에 꽂힌다");
                    }
                }
            }

            Assert.AreEqual(MatchStage.Result, Director.Stage, "경기가 끝나지 않았다");
            Assert.Greater(faced, 0, "전제: 옆으로 친 적이 있다");
            Assert.Greater(tumbled, 0, "전제: 날아간 적이 있다");
        }

        [UnityTest]
        public IEnumerator Teams_AllyAndEnemy_HaveDifferentRingShapes()
        {
            yield return OpenMatch();
            Step();
            World world = Director.World;
            Sprite ally = _view.GetCat(Director.PlayerCat).Ring.sprite;
            for (int i = 0; i < world.CatCount; i++)
            {
                bool sameTeam = world.GetCat(i).Team == MatchDirector.PlayerTeam;
                Assert.AreEqual(sameTeam, _view.GetCat(i).Ring.sprite == ally, "고양이 " + i);
            }
        }

        // 그려진 픽셀로 잰다: 스프라이트의 크기(256 px 캔버스)는 빈 자리까지 들어 있어 고양이의 키가 아니다
        [UnityTest]
        public IEnumerator Cats_OnEveryPhone_AreTallerThanSixtyPoints()
        {
            yield return OpenMatch();
            while (Director.Stage == MatchStage.Prep) Step();
            for (int i = 0; i < WalkFrames; i++) _match.Advance(Frame, new SimInput { MoveY = 1f });
            SpriteRenderer body = _view.GetCat(Director.PlayerCat).Animator.Renderer;
            Assert.AreEqual(CatAnimState.Run, _view.GetCat(Director.PlayerCat).Animator.State, "전제: 주인공의 달리는 자세 (가장 작은 그림)");

            Camera camera = Camera.main;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>()) canvas.enabled = false;
            foreach (SpriteRenderer other in Object.FindObjectsByType<SpriteRenderer>()) other.enabled = other == body;
            camera.backgroundColor = Color.magenta;

            // 화면의 px 크기와 배율 (px ÷ pt)
            (int Width, int Height, float Scale)[] screens = { (750, 1334, 2f), (1170, 2532, 3f), (1290, 2796, 3f), (2048, 2732, 2f) };
            foreach ((int width, int height, float scale) in screens)
            {
                var texture = new RenderTexture(width, height, 24);
                camera.targetTexture = texture;
                camera.GetComponent<MatchCamera>().Snap(Director.World.Runner.Y, Director.World.Runner.Y, true);
                camera.Render();
                float points = DrawnRows(texture) / scale;
                camera.targetTexture = null;
                texture.Release();
                Object.Destroy(texture);
                Debug.Log("[GameViewTests] " + width + "x" + height + " 달리는 주인공 " + points.ToString("0.0") + " pt");
                Assert.Greater(points, SmallestCatPoints, width + "×" + height);
            }
        }

        private static int DrawnRows(RenderTexture texture)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var picture = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = previous;
            Color32[] pixels = picture.GetPixels32();
            Object.Destroy(picture);
            Color32 background = pixels[0];
            int rows = 0;
            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    Color32 pixel = pixels[y * texture.width + x];
                    if (Mathf.Abs(pixel.g - background.g) < Visible && Mathf.Abs(pixel.r - background.r) < Visible) continue;
                    rows++;
                    break;
                }
            }

            return rows;
        }

        private IEnumerator OpenMatch()
        {
            yield return BootToTitle();
            yield return TouchStart();
            _match = Object.FindAnyObjectByType<MatchRunner>();
            _view = Object.FindAnyObjectByType<PaintedMatchView>();
            Assert.IsNotNull(_view, "Game 씬에 진짜 그림의 뷰가 없다. 빌더를 돌린다");
            _match.enabled = false;
            _match.Restart();
            _match.Skip();
        }

        private void FullFrame(int index)
        {
            Feed(index);
            InputSystem.Update();
            for (int i = 0; i < _updates.Count; i++) _updates[i]();
            Canvas.ForceUpdateCanvases();
        }

        private void Feed(int index)
        {
            // 엄지가 조금씩 흔들리고, 밀치기를 짧게와 길게 번갈아 누른다
            float wave = Mathf.Sin(index * 0.05f);
            Touch(1, TouchPhase.Moved, _stick + new Vector2(wave * 0.04f, 0.3f) * Screen.height);
            int beat = index % 120;
            if (beat == 10 || beat == 50) Touch(2, TouchPhase.Began, _shove);
            if (beat == 14 || beat == 95) Touch(2, TouchPhase.Ended, _shove);
        }

        // 조각마다 할당한 수. 조각 사이의 재는 일은 세지 않는다.
        private Dictionary<string, int> CountAllocations()
        {
            var names = new List<string> { "손가락 흉내", InputUpdateName };
            foreach (Action update in _updates) names.Add(update.Target.GetType().Name + "." + update.Method.Name);
            names.Add("캔버스 다시 그리기");
            var counts = new int[names.Count];
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.FilterToCurrentThread();
            for (int frame = 0; frame < MeasuredFrames; frame++)
            {
                for (int part = 0; part < counts.Length; part++)
                {
                    recorder.enabled = false;
                    recorder.enabled = true;
                    if (part == 0) Feed(frame);
                    else if (part == 1) InputSystem.Update();
                    else if (part < _updates.Count + 2) _updates[part - 2]();
                    else Canvas.ForceUpdateCanvases();
                    recorder.enabled = false;
                    counts[part] += recorder.sampleBlockCount;
                }
            }

            recorder.CollectFromAllThreads();
            var result = new Dictionary<string, int>();
            for (int i = 0; i < counts.Length; i++)
            {
                result.TryGetValue(names[i], out int before);
                result[names[i]] = before + counts[i];
            }

            return result;
        }

        private void ManyFullFrames()
        {
            for (int i = 0; i < MeasuredFrames; i++) FullFrame(i);
        }

        // 실행 순서대로 부를 Update 와 LateUpdate. 델리게이트로 만들어 부르는 것 자체는 할당하지 않는다.
        private List<Action> CollectUpdates()
        {
            _match.enabled = true;
            var found = new List<(int Order, Action Call)>();
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                string space = behaviour.GetType().Namespace ?? string.Empty;
                if (!(behaviour is EventSystem) && !space.StartsWith("CatGames.", StringComparison.Ordinal)) continue;
                if (space.Contains(".Tests")) continue;
                var attribute = behaviour.GetType().GetCustomAttribute<DefaultExecutionOrder>();
                int order = behaviour is EventSystem ? InputOrder : (attribute != null ? attribute.order : 0);
                AddCall(found, behaviour, "Update", order);
                AddCall(found, behaviour, "LateUpdate", LateOrder + order);
            }

            found.Sort((a, b) => a.Order.CompareTo(b.Order));
            _match.enabled = false;
            return found.ConvertAll(each => each.Call);
        }

        private static void AddCall(List<(int Order, Action Call)> found, MonoBehaviour behaviour, string name, int order)
        {
            for (Type type = behaviour.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (method == null) continue;
                found.Add((order, (Action)Delegate.CreateDelegate(typeof(Action), behaviour, method)));
                return;
            }
        }

        private void StepMany()
        {
            for (int i = 0; i < MeasuredFrames; i++) _match.Advance(Frame, ScriptedPlayer.Think(_match.Director));
        }
    }
}
