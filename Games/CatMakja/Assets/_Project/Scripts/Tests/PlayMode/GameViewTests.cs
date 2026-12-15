using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using CatGames.Cats;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Proto;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>Game 씬의 진짜 그림: 프레임 할당, 앞뒤 순서, 보는 쪽, 깃발과 편의 표시, 폰에서의 크기 (M1 S3).</summary>
    public sealed class GameViewTests : GameSceneTestBase
    {
        private const float Frame = 1f / 60f;
        private const int MeasuredFrames = 600;
        private const int MatchFrames = 60 * 120;
        private const int WalkFrames = 30;
        private const int Visible = 40;
        private const float SmallestCatPoints = 60f;

        private ProtoMatch _match;
        private PaintedMatchView _view;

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

        [UnityTest]
        public IEnumerator Cats_WholeMatch_AreDrawnWhereTheyStand()
        {
            yield return OpenMatch();
            int faced = 0;
            int tumbled = 0;
            for (int frame = 0; frame < MatchFrames && Director.Stage != MatchStage.Result; frame++)
            {
                Step();
                World world = Director.World;
                for (int i = 0; i < world.CatCount; i++)
                {
                    CatBody cat = world.GetCat(i);
                    CatView view = _view.GetCat(i);
                    Assert.IsTrue(view.gameObject.activeInHierarchy);
                    Assert.AreEqual(i == World.RunnerIndex, view.Flag.enabled, "깃발은 깃발 고양이만 든다");
                    Assert.AreEqual(Director.DrawY(i), view.transform.localPosition.y, 0.2f, "몸이 시뮬레이션의 자리에 있다");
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

                    if (view.Flag.enabled)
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
            _match = Object.FindAnyObjectByType<ProtoMatch>();
            _view = Object.FindAnyObjectByType<PaintedMatchView>();
            Assert.IsNotNull(_view, "Game 씬에 진짜 그림의 뷰가 없다. 빌더를 돌린다");
            _match.enabled = false;
            _match.Restart();
        }

        private void Step()
        {
            _match.Advance(Frame, ScriptedPlayer.Think(Director));
        }

        private void StepMany()
        {
            for (int i = 0; i < MeasuredFrames; i++) _match.Advance(Frame, ScriptedPlayer.Think(_match.Director));
        }
    }
}
