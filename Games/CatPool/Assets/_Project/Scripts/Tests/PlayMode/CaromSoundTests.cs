#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.Core.TestSupport;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>
    /// 옆 당구대의 소리 (M2 §5.6, §8 S5): 셈의 음과 종이 그 일이 일어난 프레임에 나고, 곡은 친 공이 둘째 공에 가장 가까워지는 때에 가라앉는다. 놓치는 샷에서도 똑같다.
    /// CATPOOL_SOUND_DIR 을 주면 잰 파일을 거기에 남긴다.
    /// </summary>
    public sealed class CaromSoundTests : CaromTestBase
    {
        private const string DirVariable = "CATPOOL_SOUND_DIR";

        // 섞는 버퍼 하나 (1024 표본) 와 프레임 하나만큼 늦게 들린다
        private const float Latency = 0.05f;

        private static readonly string[] s_notes = { "CountOne", "CountTwo", "CountThree" };
        private static readonly string[] s_hits = { "BallSoft", "BallMid", "BallHard" };

        private readonly SoundLog _log = new SoundLog();
        private string _path;

        [TearDown]
        public void StopListening()
        {
            _log.GiveBack();
            AudioListener.volume = 0f;
            if (_path != null && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(DirVariable))) File.Delete(_path);
            _path = null;
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Moments_OfMatches_HaveTheirSoundsInTheSameFrame([Values] CaromGame game, [Values(false, true)] bool isFast)
        {
            var wanted = new HashSet<string>(new[] { "PawStrike", "Cushion", "Bell", "Brush", "JingleWon" });
            wanted.UnionWith(game == CaromGame.Three ? s_notes.Concat(new[] { "HopOff" }) : new[] { "PawDrag" });
            var met = new HashSet<string>();
            yield return OpenBoard();
            Services.Get<PoolSettings>().SetAlwaysFast(isFast);
            _log.Listen();
            var moments = new List<(CaromMoment Moment, int Frame)>();
            Carom.Happened += moment => moments.Add((moment, Time.frameCount));
            for (ulong seed = 1; seed < 12 && !wanted.IsSubsetOf(met); seed++)
            {
                moments.Clear();
                _log.Sounds.Clear();
                Opener.Open(1, game, 2, seed, CaromPlay.Me);
                yield return PlayRound(null, () =>
                {
                    // 시험의 프레임은 실제보다 몇 배 빨리 흐른다. 비우지 않으면 아직 나고 있는 소리들이 자리를 다 차지한다.
                    Services.Get<SoundPlayer>().StopAllSounds();
                    return false;
                });
                for (int i = 0; i < 30; i++) yield return null;
                foreach ((CaromMoment moment, int frame) in moments) AgreeOnSound(moment, frame);
                Assert.AreEqual(moments.Count(one => one.Moment.Kind == CaromMomentKind.Scored), CountOf("Bell"), "종은 득점에만 난다");
                Assert.AreEqual(moments.Where(one => one.Moment.Kind == CaromMomentKind.CushionCounted).Sum(one => one.Moment.Worth), CountOf(s_notes), "센 쿠션마다 음 하나");
                met.UnionWith(_log.Sounds.Select(sound => sound.Name));
            }

            TestContext.WriteLine(game + ", 빨리 감기 " + isFast + ": " + string.Join(" ", met.OrderBy(name => name)));
            CollectionAssert.IsSubsetOf(wanted, met);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Tip_SnappingToTheCentre_Clicks()
        {
            yield return OpenCarom();
            yield return WaitForStage(CaromStage.Aim);
            yield return TipTo(new Vector2(0.5f, 0.3f));
            _log.Listen();
            int centred = -1;
            Carom.TipCentred += () => centred = Time.frameCount;
            yield return TipTo(Vector2.zero);
            Assert.Greater(centred, 0, "전제: 가운데에 붙었다");
            Assert.IsTrue(IsHeard("TipCentre", centred), "똑");
        }

        /// <summary>둘째 공에 닿는 샷과 비껴가는 샷에서 곡이 같은 모양으로 가라앉는다: 가장 가까워지는 때에 0 이고, 그 앞 반 초에 내려가고, 샷이 끝날 때까지 조용하다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Song_SinksAtTheClosestPass_TheSameForHitsAndMisses([Values] CaromGame game, [Values(false, true)] bool isFast)
        {
            var shapes = new List<List<float>>();
            foreach (bool isPoint in new[] { true, false })
            {
                yield return OpenBoard();
                Services.Get<PoolSettings>().SetAlwaysFast(isFast);
                Opener.Open(0, game, 1, 7, CaromPlay.Me);
                yield return WaitForStage(CaromStage.Aim);
                var music = UnityEngine.Object.FindAnyObjectByType<CaromMusic>();
                float pace = isFast ? Carom.Feel.Fast : 1f;
                CaromShot shot = FindShot((one, outcome) => IsWatchable(one, outcome, isPoint, pace), isPoint ? "득점하는 샷" : "비껴가는 샷");
                Snap(shot);
                yield return Wait(2f);
                Assert.AreEqual(SoundLog.Set.CalmLevel, music.Level, "겨눌 때의 곡");
                Carom.Shoot(shot.Power);
                yield return null;
                double closest = music.Closest;
                float gap = (float)(closest - FirstTouch(Round.Record)) / pace;
                var shape = new List<float>();
                float sank = -1f;
                while (Round.Stage == CaromStage.Roll)
                {
                    var left = (float)((closest - Round.StageTime) / pace);
                    if (music.Level == 0f && sank < 0f) sank = left;
                    if (left < -0.02f) Assert.AreEqual(0f, music.Level, "가장 가까운 때가 지났는데 곡이 있다");
                    if (left > SoundLog.Set.HushSeconds + 0.1f) Assert.AreEqual(SoundLog.Set.RollLevel, music.Level, "너무 일찍 가라앉는다");
                    shape.Add(music.Level);
                    yield return null;
                }

                TestContext.WriteLine($"{game}, 빨리 감기 {isFast}, 득점 {isPoint}: 가장 가까운 때 {closest:F2} 초, 그보다 {sank:F2} 초 앞에서 가라앉기 시작했다");
                Assert.AreEqual(Mathf.Min(SoundLog.Set.HushSeconds + 0.03f, gap), sank, 0.05f, "가라앉기 시작하는 때");
                Assert.AreEqual(isPoint, Round.Match.LastShot.IsPoint);
                shapes.Add(shape);
                yield return WaitUntil(() => music.Level > 0f, "곡이 돌아온다");
            }

            // 두 샷의 곡은 같은 두 단이다: 구르는 크기, 그리고 0
            foreach (List<float> shape in shapes) CollectionAssert.AreEqual(new[] { SoundLog.Set.RollLevel, 0f }, shape.Distinct().ToArray());
        }

        /// <summary>엔진이 섞은 소리로 본다 (장치로는 나가지 않는다): 셈의 음과 종이 그 일의 때에 들리고, 찌그러지지 않고, 가장 가까운 때에 곡은 0 이다.</summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Mixed_NotesAndBell_AreHeardWhenTheyHappen_AndTheSongIsGone([Values(true, false)] bool isPoint, [Values(true, false)] bool hasEffects)
        {
            const float Before = 2.5f;
            yield return OpenBoard();
            Opener.Open(0, CaromGame.Three, 1, 7, CaromPlay.Me);
            yield return WaitForStage(CaromStage.Aim);
            Services.Get<DeviceSettings>().SetMusicVolume(hasEffects ? 0f : 1f);
            if (!hasEffects) UnityEngine.Object.Destroy(UnityEngine.Object.FindAnyObjectByType<CaromAudio>());
            var music = UnityEngine.Object.FindAnyObjectByType<CaromMusic>();
            CaromShot shot = FindShot((one, outcome) => IsWatchable(one, outcome, isPoint, 1f), "샷");
            Snap(shot);
            string folder = Environment.GetEnvironmentVariable(DirVariable);
            if (string.IsNullOrEmpty(folder)) folder = Application.temporaryCachePath;
            Directory.CreateDirectory(folder);
            _path = Path.Combine(folder, "Carom_" + (isPoint ? "Point" : "Miss") + (hasEffects ? "_Effects" : "_SongOnly") + ".wav");
            var counts = new List<float>();
            float bell = -1f;
            float struck;
            float closest = -1f;
            float hushed;
            AudioListener.volume = 1f;
            using (var recorder = new EngineRecorder(_path))
            {
                Carom.Happened += moment =>
                {
                    if (moment.Kind == CaromMomentKind.CushionCounted) counts.Add(recorder.Seconds);
                    if (moment.Kind == CaromMomentKind.Scored) bell = recorder.Seconds;
                };
                while (recorder.Seconds < Before) yield return recorder.NextFrame();
                struck = recorder.Seconds;
                Carom.Shoot(shot.Power);
                while (Round.Stage == CaromStage.Roll)
                {
                    if (closest < 0f && Round.StageTime >= music.Closest) closest = recorder.Seconds;
                    yield return recorder.NextFrame();
                }

                hushed = recorder.Seconds;
                while (recorder.Seconds < hushed + 2.5f) yield return recorder.NextFrame();
            }

            AudioListener.volume = 0f;
            var wave = new WaveFile(_path);
            Assert.AreEqual(0, wave.CountClipped(), "찌그러진다");
            if (hasEffects)
            {
                TestContext.WriteLine($"득점 {isPoint}: 친 때 {struck:F2}, 센 때 {string.Join(" ", counts.Select(at => at.ToString("F2")))}, 종 {bell:F2}, 꼭대기 {wave.PeakOf(0f, wave.Seconds):F2}");
                Assert.Greater(counts.Count, 0, "전제: 쿠션을 세었다");
                foreach (float at in counts) AssertRises(wave, at, 2f, "셈의 음");
                Assert.AreEqual(isPoint, bell >= 0f);
                if (isPoint) AssertRises(wave, bell, 1.5f, "종");
                yield break;
            }

            float quiet = wave.PeakOf(closest + Latency, hushed);
            TestContext.WriteLine($"득점 {isPoint}: 겨눌 때 RMS {wave.RmsOf(struck - 1f, struck):F4}, 구를 때 {wave.RmsOf(closest - 1f, closest - 0.6f):F4}, 가장 가까운 때 ({closest:F2}) 부터 멎을 때 ({hushed:F2}) 까지의 꼭대기 {quiet:F6}");
            Assert.Greater(wave.RmsOf(struck - 1f, struck), 0.001f, "겨누는 동안 곡이 없다");
            Assert.AreEqual(0f, quiet, "가장 가까운 때에 곡이 남아 있다");
        }

        // 가라앉는 것을 볼 만한 샷: 첫 공에 닿고 얼마쯤 뒤에 둘째 공에 닿거나 비껴가고, 그 뒤로도 더 구른다
        private bool IsWatchable(CaromShot shot, CaromOutcome outcome, bool isPoint, float pace)
        {
            const double Least = 0.35;
            const double Rest = 0.3;
            if (outcome.IsPoint != isPoint || outcome.First == CaromBalls.None || (!isPoint && outcome.Second != CaromBalls.None)) return false;
            if (Round.Setup.Game == CaromGame.Three && outcome.Cushions == 0) return false;
            var record = new CaromRecord(Round.Setup);
            var trial = new CaromMatch(Round.Setup);
            trial.CopyFrom(Round.Match);
            trial.Shoot(shot, record);
            double closest = ClosestApproach.TimeOf(record, Round.Setup);
            return closest - FirstTouch(record) > Least * pace && closest < record.Duration - Rest * pace;
        }

        private static double FirstTouch(CaromRecord record)
        {
            for (int i = 0; i < record.EventCount; i++) if (record.EventAt(i).Kind == CaromEventKind.Ball) return record.EventAt(i).Time;
            return record.Duration;
        }

        private void AgreeOnSound(CaromMoment moment, int frame)
        {
            switch (moment.Kind)
            {
                case CaromMomentKind.Struck:
                    Assert.IsTrue(IsHeard("PawStrike", frame), "치기");
                    break;
                case CaromMomentKind.BallHit:
                    if (moment.Speed > 0.02) Assert.IsTrue(s_hits.Any(name => IsHeard(name, frame)), "부딪힘");
                    break;
                case CaromMomentKind.CushionCounted:
                    int first = Math.Min(moment.Cushions - moment.Worth, s_notes.Length - 1);
                    Assert.IsTrue(IsHeard(s_notes[first], frame), "쿠션 " + moment.Cushions + " 의 첫 음");
                    break;
                case CaromMomentKind.Scored:
                    Assert.IsTrue(IsHeard("Bell", frame), "종");
                    break;
                case CaromMomentKind.Pawed:
                    Assert.IsTrue(IsHeard("PawDrag", frame), "끌기");
                    break;
            }
        }

        private bool IsHeard(string name, int frame) => _log.Sounds.Any(sound => sound.Name == name && sound.Frame == frame);

        private int CountOf(params string[] names) => _log.Sounds.Count(sound => names.Contains(sound.Name));

        // 그때의 바로 뒤가 바로 앞보다 그만큼은 크다
        private static void AssertRises(WaveFile wave, float at, float times, string what)
        {
            float before = wave.RmsOf(at - 0.05f, at);
            float after = wave.RmsOf(at + 0.01f, at + 0.01f + Latency);
            TestContext.WriteLine($"  {what} {at:F2}: {before:F4} → {after:F4}");
            Assert.Greater(after, Mathf.Max(0.002f, before * times), what + " 이 그때 들리지 않는다");
        }
    }
}
#endif
