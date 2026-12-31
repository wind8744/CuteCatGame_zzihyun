#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.Core.TestSupport;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 엔진이 섞은 소리를 파일로 뽑아 잰다 (장치로는 나가지 않는다): 첫 샷이 찌그러지지 않고, 정적에 곡이 0 이고, 튀지 않고 돌아온다.
    /// CATPOOL_SOUND_DIR 을 주면 잰 파일을 거기에 남긴다.
    /// </summary>
    public sealed class SoundWaveTests : SoundTestBase
    {
        private const string DirVariable = "CATPOOL_SOUND_DIR";
        private const double Hardest = 1.0;

        private readonly List<(PlayStage Stage, float At)> _stages = new List<(PlayStage, float)>();
        private string _path;

        [TearDown]
        public void StopListening()
        {
            AudioListener.volume = 0f;
            if (_path != null && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(DirVariable))) File.Delete(_path);
            _path = null;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Break_Mixed_IsNeverClipped([Values(false, true)] bool isFast)
        {
            yield return RecordShot(isFast ? "OneShot_Fast" : "OneShot", isFast, 1f, 1f);
            var wave = new WaveFile(_path);
            float roll = AtOf(PlayStage.Roll);
            float hush = AtOf(PlayStage.Hush);
            float peak = wave.PeakOf(0f, wave.Seconds);
            TestContext.WriteLine($"빨리 감기 {isFast}: 꼭대기 {Decibels(peak):F1} dBFS, 잘린 표본 {wave.CountClipped()}, 첫 0.5 초 RMS {Decibels(wave.RmsOf(roll, roll + 0.5f)):F1}, 꼭대기와 RMS 의 차 {Decibels(wave.PeakOf(roll, roll + 0.5f)) - Decibels(wave.RmsOf(roll, roll + 0.5f)):F1} dB, 툭의 꼭대기 {Decibels(wave.PeakOf(hush, wave.Seconds)):F1}, 구른 때 {hush - roll:F2} 초");
            Assert.AreEqual(0, wave.CountClipped());
            Assert.Less(peak, 0.95f);
            Assert.Greater(wave.PeakOf(roll, roll + 0.2f), 0.2f, "첫 딱이 들리지 않는다");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Song_IsZeroInTheHush_AndComesBackWithoutAJump([Values(false, true)] bool isFast, [Values(11, 2)] int hour)
        {
            // 비 오는 판의 창밖 빗소리는 효과음의 음량을 따른다. 다른 효과음은 재생기에 넣지 않고 곡과 비만 남긴다.
            yield return RecordShot("SongOnly_" + hour + (isFast ? "_Fast" : string.Empty), isFast, 1f, 0f, hour);
            var wave = new WaveFile(_path);
            float roll = AtOf(PlayStage.Roll);
            float hush = AtOf(PlayStage.Hush);
            float back = _stages[_stages.FindIndex(one => one.Stage == PlayStage.Tap) + 1].At;
            while (_stages.Exists(one => one.Stage == PlayStage.Tap && one.At >= back)) back = _stages.Find(one => one.Stage != PlayStage.Tap && one.At > back).At;

            // 섞는 버퍼 하나 (1024 표본) 만큼 늦게 들린다
            const float Latency = 0.05f;
            float quiet = wave.PeakOf(hush + Latency, back);
            float before = wave.RmsOf(roll - 1f, roll);
            float usual = wave.StepOf(roll - 1f, roll);
            float jump = wave.StepOf(back, back + 1.5f);
            var rises = new List<string>();
            float most = 0f;
            float last = 0f;
            for (float at = back; at < back + 1.5f; at += 0.05f)
            {
                float now = wave.RmsOf(at, at + 0.05f);
                most = Mathf.Max(most, now - last);
                last = now;
                rises.Add(Decibels(now).ToString("F0"));
            }

            TestContext.WriteLine($"{hour}시, 빨리 감기 {isFast}: 겨눌 때 RMS {Decibels(before):F1} dBFS, 구르는 처음 1 초 {Decibels(wave.RmsOf(roll + 0.4f, roll + 1.4f)):F1}, 멎기 0.1 초 앞 {Decibels(wave.RmsOf(hush - 0.15f, hush - 0.05f)):F1}, 정적과 툭의 꼭대기 {quiet:F6}, 돌아올 때 이웃 표본의 차 {jump:F4} (겨눌 때 {usual:F4}), 50 ms 마다 {string.Join(" ", rises)}");
            Assert.AreEqual(0f, quiet, "정적에 곡이 남아 있다");
            Assert.Greater(before, 0.001f, "겨누는 동안 곡이 없다");
            Assert.Less(jump, Mathf.Max(usual * 1.5f, 0.02f), "돌아오며 튄다");
            Assert.Greater(wave.RmsOf(back + 1f, back + 2f), 0.0005f, "곡이 돌아오지 않는다");
        }

        // 가장 센 첫 샷을 친다. 앞발이 색 공을 떨어뜨리는 쪽을 먼저 찾아 둔다: 처음부터 툭까지가 다 있어야 한다.
        private IEnumerator RecordShot(string name, bool isFast, float music, float effects, int hour = 11)
        {
            const float Before = 2.5f;
            const float After = 3f;
            FreshStart(SystemLanguage.Korean);
            PassTheFirstRun();
            Services.Get<PoolSettings>().SetAlwaysFast(isFast);
            Services.Get<DeviceSettings>().SetMusicVolume(music);
            (ulong seed, Shot shot) = FindBreak(hour);
            yield return OpenMatch(hour, seed);
            yield return WaitForStage(PlayStage.Aim);
            if (effects <= 0f) Mute();
            Play.Aim(shot.DirectionX, shot.DirectionY);
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) folder = Application.temporaryCachePath;
            Directory.CreateDirectory(folder);
            _path = Path.Combine(folder, name + ".wav");
            _stages.Clear();
            AudioListener.volume = 1f;
            using (var recorder = new EngineRecorder(_path))
            {
                while (recorder.Seconds < Before) yield return Next(recorder);
                Play.Shoot(Hardest);
                Note(recorder);
                float over = float.PositiveInfinity;
                bool hasTapped = false;
                while (recorder.Seconds < over)
                {
                    yield return Next(recorder);
                    hasTapped |= Play.Stage == PlayStage.Tap;
                    if (hasTapped && Play.Stage != PlayStage.Tap && float.IsPositiveInfinity(over)) over = recorder.Seconds + After;
                }
            }

            AudioListener.volume = 0f;
        }

        private IEnumerator Next(EngineRecorder recorder)
        {
            yield return recorder.NextFrame();
            Note(recorder);
        }

        private void Note(EngineRecorder recorder)
        {
            if (_stages.Count == 0 || _stages[_stages.Count - 1].Stage != Play.Stage) _stages.Add((Play.Stage, recorder.Seconds));
        }

        // 곡과 비만 남긴다: 효과음의 자리는 들리지 않게 하고 환경음은 그대로다
        private static void Mute()
        {
            UnityEngine.Object.Destroy(UnityEngine.Object.FindAnyObjectByType<Audio.TableAudio>());
        }

        private (ulong Seed, Shot Shot) FindBreak(int hour)
        {
            Assert.IsTrue(UnityEditor.AssetDatabase.LoadAssetAtPath<Data.NightAsset>("Assets/_Project/Data/SO_Night_Main.asset").TryGet(hour, out Data.RivalAsset rival));
            var tuning = UnityEditor.AssetDatabase.LoadAssetAtPath<Data.PoolTuningAsset>("Assets/_Project/Data/SO_PoolTuning_Main.asset").ToTuning();
            MatchSetup setup = rival.ToSetup(tuning, rival.ToRival());
            var match = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            (ulong, Shot) best = default;
            int most = -1;
            for (ulong seed = 1; seed < 6; seed++)
            {
                for (int degrees = 60; degrees < 120; degrees++)
                {
                    match.Open(seed, MatchPlay.Me);
                    Shot shot = Shot.Toward(Math.Cos(degrees * Math.PI / 180.0), Math.Sin(degrees * Math.PI / 180.0), Hardest * setup.Tuning.MaxSpeed);
                    match.Shoot(shot, record);
                    int hits = 0;
                    for (int i = 0; i < record.EventCount; i++)
                    {
                        ShotEvent one = record.EventAt(i);
                        if (one.Kind == ShotEventKind.Ball && one.Time < 0.6) hits++;
                    }

                    if (match.LastShot.OwnPawBall <= BallSet.Cue || match.Phase == MatchPhase.Over || hits <= most) continue;
                    most = hits;
                    best = (seed, shot);
                }
            }

            Assert.GreaterOrEqual(most, 6, "공이 흩어지며 앞발까지 가는 첫 샷이 없다");
            return best;
        }

        private float AtOf(PlayStage stage) => _stages.Find(one => one.Stage == stage).At;

        private static float Decibels(float value) => 20f * Mathf.Log10(Mathf.Max(value, 1e-6f));
    }
}
#endif
