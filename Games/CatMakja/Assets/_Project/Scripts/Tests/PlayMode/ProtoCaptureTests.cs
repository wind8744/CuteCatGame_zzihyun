using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 임시 판의 화면을 폰 세로 크기로 남긴다. 사람이 읽히는지 눈으로 볼 때만 쓴다.
    /// 환경 변수 CATMAKJA_CAPTURE_DIR 이 없으면 건너뛴다. 화면을 그리므로 -nographics 없이 돌린다.
    /// </summary>
    public sealed class ProtoCaptureTests : ProtoSceneTestBase
    {
        private const string DirVariable = "CATMAKJA_CAPTURE_DIR";
        private const int Width = 1170;
        private const int Height = 2532;
        private const int WideWidth = 1920;
        private const int WideHeight = 1080;
        private const int DepthBits = 24;
        private const float CanvasDistance = 1f;
        private const float FastTimeScale = 6f;

        protected override bool TakesPictures => true;

        [UnityTest]
        public IEnumerator Capture_ProtoMatch_KeyMoments()
        {
            string dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(dir);

            yield return LoadProto();
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            var texture = new RenderTexture(Width, Height, DepthBits);
            camera.targetTexture = texture;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

                // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다. 카메라 공간으로 바꿔 같은 그림에 담는다.
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = CanvasDistance;
            }

            yield return null;
            Save(camera, texture, Path.Combine(dir, "proto_1_prep.png"));

            // 달리는 턴: 앞으로 가며 단추를 누르고 있는다. 처음 맞는 순간을 남긴다.
            Time.timeScale = FastTimeScale;
            Hold(Key.W, Key.Space);
            bool hit = false;
            Action<SimEvent> onEvent = e => hit |= e.Type == SimEventType.Hit || e.Type == SimEventType.Clash;
            Director.SimEventRaised += onEvent;
            yield return WaitUntil(() => hit || Director.Stage != MatchStage.Run && Director.Stage != MatchStage.Prep, "첫 충돌");
            Director.SimEventRaised -= onEvent;
            Time.timeScale = 1f;
            yield return null;
            Save(camera, texture, Path.Combine(dir, "proto_2_run_hit.png"));

            Time.timeScale = FastTimeScale;
            yield return WaitUntil(() => Director.Stage == MatchStage.Swap, "공수 교대");
            Save(camera, texture, Path.Combine(dir, "proto_3_swap.png"));

            // 막는 턴: 길목 쪽으로 가서 버틴다
            yield return WaitUntil(() => Director.Stage == MatchStage.Run && Director.World.ClockSeconds > 2.5f || Director.Stage == MatchStage.Result, "후반의 2.5초");
            Save(camera, texture, Path.Combine(dir, "proto_4_block.png"));

            yield return WaitUntil(() => Director.Stage == MatchStage.Result, "결과");
            Hold();
            yield return null;
            Save(camera, texture, Path.Combine(dir, "proto_5_result.png"));

            // 에디터의 가로 창에서도 읽히는지: 다시 시작해 달리는 턴을 가로 화면으로 남긴다
            var wide = new RenderTexture(WideWidth, WideHeight, DepthBits);
            camera.targetTexture = wide;
            Hold(Key.R);
            yield return WaitUntil(() => Director.Stage == MatchStage.Prep && Director.Half == 0, "다시 하기");
            Hold(Key.W, Key.Space);
            yield return WaitUntil(() => Director.Stage == MatchStage.Run && Director.World.ClockSeconds > 3f, "전반의 3초");
            Hold();
            Time.timeScale = 1f;
            yield return null;
            Save(camera, wide, Path.Combine(dir, "proto_6_landscape.png"));

            camera.targetTexture = null;
            texture.Release();
            Object.Destroy(texture);
            wide.Release();
            Object.Destroy(wide);
        }

        private static void Save(Camera camera, RenderTexture texture, string path)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var picture = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            picture.Apply();
            File.WriteAllBytes(path, picture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.Destroy(picture);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
