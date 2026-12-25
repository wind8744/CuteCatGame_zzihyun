using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.View;
using Object = UnityEngine.Object;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 온라인 경기의 화면을 지연마다 남긴다 (M2 S4b): 누른 프레임의 시동, 맞는 순간, 되감기가 상대를 고친 순간, 턴의 끝, 카드들.
    /// 같은 조건의 경기는 같은 판이라, 먼저 한 번 돌려 순간의 프레임을 알아낸 뒤 다시 돌리며 그 앞부터 한 프레임씩 남긴다.
    /// 환경 변수 CATMAKJA_ONLINE_CAPTURE_DIR 이 없으면 건너뛴다. 사람이 눈으로 볼 때만 쓴다.
    /// </summary>
    public sealed partial class OnlineCaptureTests : OnlineTestBase
    {
        private const string DirVariable = "CATMAKJA_ONLINE_CAPTURE_DIR";
        private const int DepthBits = 24;
        private const float CanvasDistance = 1f;
        private const int FrontOrder = 20000;
        private const int PhoneWidth = 1170;
        private const int PhoneHeight = 2532;
        private const int CropWidth = 520;
        private const int CropHeight = 640;
        private const int CropBelow = 200;
        private const int MaxMatchSteps = 60 * 300;

        // 띠 (GO!) 가 걷힌 뒤의 순간만 고른다: 그 전의 것은 띠에 가려 보이지 않는다
        private const int ClearFrames = 100;

        // 걷는 한 걸음 (0.083) 의 두 배: 이보다 큰 한 프레임의 움직임은 튐으로 센다
        private const float PopStep = 0.17f;

        private readonly Dictionary<string, long> _moments = new Dictionary<string, long>();
        private readonly Dictionary<string, Vector2> _centers = new Dictionary<string, Vector2>();
        private float _worstPop;
        private string _dir;
        private Camera _camera;
        private RenderTexture _texture;

        protected override bool TakesPictures => true;

        [UnityTest]
        public IEnumerator Capture_Online_MomentsAtEachDelay([Values(0, 60, 120, 200)] int roundTripMs)
        {
            _dir = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore(DirVariable + " 이 없다");
            Directory.CreateDirectory(_dir);
            string tag = "rtt" + roundTripMs.ToString("000") + "_";

            // 가장 먼 판 (200 ms) 은 손님으로 본다: 판정과 시작을 방장에게서 받는 쪽이다
            var options = new OnlineBedOptions { Seed = 11u, RoundTripMs = roundTripMs, IsHost = roundTripMs < 200, RunsFirst = false };

            // 한 번 돌려 순간의 프레임을 안다
            _moments.Clear();
            _centers.Clear();
            _worstPop = 0f;
            yield return OpenOnline(options);
            Watch();
            yield return Play(null, tag);
            string hashes = Online.EndHash(0) + " " + Online.EndHash(1);
            WriteStats(tag.TrimEnd('_'));
            Match.enabled = true;
            yield return WaitUntil(() => Find(ResultButtons).GetComponent<CanvasGroup>().interactable, "결과 단추");
            yield return Tap(RematchButton);
            yield return WaitForScene(SceneNames.Title);

            // 다시 돌리며 남긴다
            yield return OpenOnline(options);
            _camera = Camera.main;
            UseCameraCanvases();
            _texture = new RenderTexture(PhoneWidth, PhoneHeight, DepthBits);
            _camera.targetTexture = _texture;
            yield return Play(new Dictionary<string, long>(_moments), tag);

            Assert.AreEqual(hashes, Online.EndHash(0) + " " + Online.EndHash(1), "같은 조건의 경기가 다른 판이었다: 순간의 프레임이 어긋난다");
            yield return CaptureClock.Wait(2.5f);
            Save(tag + "9_result");
            _camera.targetTexture = null;
            _texture.Release();
            Object.Destroy(_texture);
        }

        // moments 가 없으면 순간의 프레임을 적기만 하고, 있으면 그 앞뒤를 남긴다
        private IEnumerator Play(Dictionary<string, long> moments, string tag)
        {
            int me = Online.PlayerCat;
            int runFrames = 0;
            bool wasStarting = false;
            bool wasFree = false;
            Vector2 raw = default;
            Vector2 drawn = default;
            float rawMax = 0f;
            float drawnMax = 0f;
            int rawPops = 0;
            int drawnPops = 0;
            int feltSeen = 0;
            int cards = 0;
            MatchStage stage = Online.Stage;
            for (int i = 0; Online.Stage != MatchStage.Result || Bed.Remote.Stage != MatchStage.Result; i++)
            {
                Assert.Less(i, MaxMatchSteps, "경기가 끝나지 않는다");
                Assert.IsFalse(Online.IsFolded, "경기가 접혔다: " + Online.FoldReason);
                StepOnline(MyHand());
                me = Online.PlayerCat;
                long frame = Bed.Frames;
                World world = Online.World;
                bool isRunning = Online.Stage == MatchStage.Run && Online.Session != null && !Online.IsTurnOver;
                runFrames = isRunning ? runFrames + 1 : 0;
                bool isClear = runFrames > ClearFrames;

                if (moments == null)
                {
                    // 누른 프레임의 시동 (띠가 걷힌 뒤의 처음 것)
                    if (isClear && Online.IsStarting(me) && !wasStarting) Note("1_windup", frame, me);
                    wasStarting = Online.IsStarting(me);
                    for (; feltSeen < Felt.Count; feltSeen++)
                    {
                        SimEvent e = Felt[feltSeen];
                        if (e.Type != SimEventType.Hit || !isClear) continue;
                        if (e.Actor == me) Note("2_myhit", frame, e.Target);
                        if (e.Target == me) Note("3_gothit", frame, me);
                    }

                    // 되감기가 상대의 자리를 가장 크게 고친 프레임 (걷는 중, 화면 안). 세계의 자리와 그린 자리가 한 프레임에 움직인 거리를 함께 잰다.
                    int rival = Online.PlayerRuns ? OnlinePlan.BlockerSeat : OnlinePlan.RunnerSeat;
                    CatBody body = world.GetCat(rival);
                    var rawNow = new Vector2(body.X, body.Y);
                    var drawnNow = new Vector2(Online.DrawX(rival), Online.DrawY(rival));
                    bool isFree = isClear && body.State == CatState.Free;
                    if (isFree && wasFree)
                    {
                        float rawStep = Vector2.Distance(rawNow, raw);
                        float drawnStep = Vector2.Distance(drawnNow, drawn);
                        rawMax = Mathf.Max(rawMax, rawStep);
                        drawnMax = Mathf.Max(drawnMax, drawnStep);
                        if (rawStep > PopStep) rawPops++;
                        if (drawnStep > PopStep) drawnPops++;
                        if (rawStep > _worstPop && Mathf.Abs(body.Y - world.GetCat(me).Y) < 3f)
                        {
                            _worstPop = rawStep;
                            _moments["4_pop"] = frame;
                            _centers["4_pop"] = drawnNow;
                        }
                    }

                    wasFree = isFree;
                    raw = rawNow;
                    drawn = drawnNow;

                    if (Online.IsTurnOver && Online.Half == 1) Note("5_end", frame, World.RunnerIndex);
                }
                else
                {
                    Strip(moments, "1_windup", frame, 2, 12, tag);
                    Strip(moments, "2_myhit", frame, 10, 8, tag);
                    Strip(moments, "3_gothit", frame, 10, 8, tag);
                    Strip(moments, "4_pop", frame, 6, 10, tag);
                    Strip(moments, "5_end", frame, 14, 4, tag);
                    if (Online.Stage != stage)
                    {
                        // 구간이 바뀐 뒤 조금 지난 화면
                        stage = Online.Stage;
                        cards = 40;
                    }
                    else if (cards > 0 && --cards == 0)
                    {
                        yield return CaptureClock.Wait(0.5f);
                        Save(tag + "8_" + Online.Half + "_" + stage);
                    }
                }

                if (i % 120 == 119) yield return null;
            }

            if (moments != null) yield break;
            TestContext.WriteLine("[online-pop] " + tag.TrimEnd('_') + " 걷는 상대가 한 프레임에 움직인 가장 먼 거리: 세계 " + rawMax.ToString("0.000") + ", 그림 " + drawnMax.ToString("0.000")
                + ". " + PopStep + " 를 넘은 프레임: 세계 " + rawPops + ", 그림 " + drawnPops);
        }

        // 그 고양이가 그 순간에 그려진 자리를 띠의 한가운데로 적는다. 띠는 그 자리에 멈춰 있어 고양이가 튀면 그대로 보인다.
        private void Note(string moment, long frame, int cat)
        {
            if (_moments.ContainsKey(moment)) return;
            _moments.Add(moment, frame);
            _centers[moment] = new Vector2(Online.DrawX(cat), Online.DrawY(cat));
        }

        // 그 순간의 before 프레임 앞부터 after 프레임 뒤까지를 한 프레임씩 남긴다 (그 자리의 둘레만)
        private void Strip(Dictionary<string, long> moments, string moment, long frame, int before, int after, string tag)
        {
            if (!moments.TryGetValue(moment, out long at) || frame < at - before || frame > at + after) return;
            Vector2 center = _centers[moment];
            SaveAround(new Vector3(center.x, center.y, 0f), tag + moment + "_" + (frame - at + before).ToString("00"));
        }

        private void UseCameraCanvases()
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

                // 오버레이 캔버스는 RenderTexture 에 그려지지 않는다. 카메라 공간으로 바꿔 같은 그림에 담는다.
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = _camera;
                canvas.planeDistance = CanvasDistance;
                canvas.sortingOrder += FrontOrder;
            }
        }

        private void Save(string name)
        {
            Write(name, new Rect(0, 0, _texture.width, _texture.height));
        }

        private void SaveAround(Vector3 feet, string name)
        {
            Vector3 at = _camera.WorldToScreenPoint(feet);
            float x = Mathf.Clamp(at.x - CropWidth / 2f, 0f, _texture.width - CropWidth);
            float y = Mathf.Clamp(at.y - CropBelow, 0f, _texture.height - CropHeight);
            Write(name, new Rect(Mathf.Round(x), Mathf.Round(y), CropWidth, CropHeight));
        }

        private void Write(string name, Rect area)
        {
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            var picture = new Texture2D((int)area.width, (int)area.height, TextureFormat.RGB24, false);
            picture.ReadPixels(area, 0, 0);
            picture.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), picture.EncodeToPNG());
            RenderTexture.active = previous;
            Object.Destroy(picture);
        }
    }
}
