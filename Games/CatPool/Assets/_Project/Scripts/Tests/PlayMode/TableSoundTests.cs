#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.Haptics;
using CatGames.OtherAudio;
using CatGames.UI;
using Object = UnityEngine.Object;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>허브 §13 의 표를 귀로: 일마다 제 소리가 제때 나고, 정적은 조용하고, 빨리 감아도 높이가 그대로고, 설정과 다른 앱의 음악을 따른다.</summary>
    public sealed class TableSoundTests : SoundTestBase
    {
        private static readonly string[] s_hits = { "BallSoft", "BallMid", "BallHard", "Cushion" };

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Moments_OfMatches_HaveTheirSoundsInTheSameFrame([Values(false, true)] bool isFast)
        {
            string[] wanted = { "BallSoft", "BallMid", "BallHard", "PawStrike", "Cushion", "Belly", "Rattle", "RollDown", "Tap", "Brush", "HopOff", "HopOn", "Catch", "ClockTick", "ChalkMark", "ChalkLine", "JingleWon", "JingleLost" };
            var met = new HashSet<string>();
            int mostHits = 0;
            float lowest = 1f;
            float highest = 1f;
            for (ulong seed = 0; seed < 40 && !met.IsSupersetOf(wanted); seed++)
            {
                FreshStart(SystemLanguage.Korean);
                Services.Get<PoolSettings>().SetAlwaysFast(isFast);
                yield return OpenMatch(seed % 2 == 0 ? 11 : 12, 700 + seed);
                Listen();
                var moments = new List<(PlayMoment Moment, int Frame)>();
                Table.Happened += moment => moments.Add((moment, Time.frameCount));
                PoolBot mind = MindOf(Play);
                var hushed = new HashSet<int>();
                while (Play.Stage != PlayStage.Over)
                {
                    Act(mind);
                    yield return null;

                    // 시험의 프레임은 실제보다 몇 배 빨리 흐른다. 비우지 않으면 아직 나고 있는 소리들이 자리를 다 차지한다.
                    Services.Get<SoundPlayer>().StopAllSounds();
                    if (Play.Stage == PlayStage.Hush && Play.StageTime > 0.02) hushed.Add(Time.frameCount);
                }

                for (int i = 0; i < 30; i++) yield return null;
                foreach ((PlayMoment moment, int frame) in moments) AgreeOnSound(moment, frame);
                foreach (HeardSound sound in Sounds) Assert.IsTrue(!hushed.Contains(sound.Frame) || sound.Name == "ClockTick", "정적에 " + sound.Name);
                HeardSound[] hits = Sounds.Where(sound => s_hits.Contains(sound.Name)).ToArray();
                mostHits = Math.Max(mostHits, hits.GroupBy(sound => sound.Frame).Max(frame => frame.Count()));
                lowest = Mathf.Min(lowest, hits.Min(sound => sound.Pitch));
                highest = Mathf.Max(highest, hits.Max(sound => sound.Pitch));
                met.UnionWith(Sounds.Select(sound => sound.Name));
            }

            TestContext.WriteLine($"빨리 감기 {isFast}: 한 프레임에 가장 많은 부딪힘 {mostHits}, 높이 {lowest:F2}–{highest:F2}, 들은 것 {string.Join(" ", met.OrderBy(name => name))}");
            CollectionAssert.IsSubsetOf(wanted, met);
            Assert.LessOrEqual(mostHits, HitMix.MostPerFrame);
            Assert.Greater(lowest, 0.88f, "높이");
            Assert.Less(highest, 1.12f, "높이");
        }

        [UnityTest]
        public IEnumerator Finger_AimingAndPulling_TicksAndRubsAndTrembles()
        {
            PassTheFirstRun();
            var haptics = new CountingHaptics();
            Services.Unregister<IHaptics>();
            Services.Register<IHaptics>(haptics);
            yield return OpenMatch(9);
            Listen();
            yield return WaitForStage(PlayStage.Aim);

            // 겨눔은 가장 가까운 공의 한가운데에서 시작한다. 한쪽으로 비켰다가 되돌아오면 한가운데를 한 번 지난다.
            Assert.AreEqual(ShotEventKind.Ball, Play.Preview.Hit);
            yield return TurnBy(1.5);
            int before = CountOf("AimTick");
            yield return TurnBy(-3.0);
            Assert.AreEqual(before + 1, CountOf("AimTick"));

            int light = haptics.Count(HapticKind.Light);
            yield return Pull(0.55);
            Assert.AreEqual(5, CountOf("ChalkRub"), "띠의 칸마다 한 번");
            Assert.Greater(haptics.Count(HapticKind.Light), light, "띠의 진동");
            Assert.AreEqual(0, haptics.Count(HapticKind.Medium));
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Haptics_OfAMatch_AreForPotsAndTapsOnly_AndNoneWhenOff([Values(true, false)] bool isOn)
        {
            FreshStart(SystemLanguage.Korean);
            var haptics = new CountingHaptics();
            Services.Unregister<IHaptics>();
            Services.Register<IHaptics>(haptics);
            Services.Get<DeviceSettings>().SetVibration(isOn);
            yield return OpenMatch(11, 5);
            int pots = 0;
            int taps = 0;
            Table.Happened += moment =>
            {
                if (moment.Kind == PlayMomentKind.Pocketed) pots++;
                if (moment.Kind == PlayMomentKind.Tapped) taps++;
            };
            PoolBot mind = MindOf(Play);
            while (Play.Stage != PlayStage.Over)
            {
                Act(mind);
                yield return null;
            }

            Assert.Greater(pots * taps, 0);
            if (isOn)
            {
                // 잇달아 온 것은 센 것 하나로 준다
                Assert.LessOrEqual(haptics.Count(HapticKind.Medium), pots);
                Assert.Greater(haptics.Count(HapticKind.Medium), 0);
                Assert.LessOrEqual(haptics.Count(HapticKind.Light), taps);
                Assert.Greater(haptics.Count(HapticKind.Light), 0);
            }

            Assert.AreEqual(isOn ? haptics.Count(HapticKind.Medium) + haptics.Count(HapticKind.Light) : 0, haptics.All);
        }

        [UnityTest]
        public IEnumerator OtherAudio_Playing_SilencesTheSongAndGivesItBack()
        {
            PassTheFirstRun();
            var other = new FixedOtherAudio(true);
            Services.Unregister<IOtherAudio>();
            Services.Register<IOtherAudio>(other);
            yield return OpenMatch(9);
            var player = Services.Get<SoundPlayer>();
            Assert.AreEqual(0f, player.BackdropScale, "처음부터 비켜 있다");
            Assert.IsTrue(player.IsMusicPlaying, "들리지 않는 채로 흐른다");
            other.Set(false);
            yield return WaitUntil(() => player.BackdropScale >= 1f, "돌아온다");
            other.Set(true);
            yield return WaitUntil(() => player.BackdropScale <= 0f, "다시 비킨다");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Scenes_FirstAndLast_SoundAtTheirBeats()
        {
            PassTheFirstRun();
            yield return OpenGame();
            Listen();
            Table.PlayArrival();
            yield return WaitUntil(() => Table.IsSceneOver, "첫 장면의 끝");
            Assert.AreEqual(3, CountOf("Step"));
            Assert.AreEqual(2, CountOf("HopOff"));
            Assert.AreEqual(3, CountOf("HopOn"));
            Table.Close();
            yield return null;

            SoundSetAsset set = Set;
            var player = Services.Get<SoundPlayer>();
            Sounds.Clear();
            Table.PlayEnding(Array.Empty<Footprint>());
            yield return WaitUntil(() => Table.SceneTime > EndingBeats.Light - 0.5f, "불이 켜지기 전");
            Assert.IsNull(player.CurrentMusic, "밤의 곡이 끝났다");
            yield return WaitUntil(() => Table.IsSceneOver, "엔딩의 끝");
            Assert.AreSame(set.Morning, player.CurrentMusic);
            CollectionAssert.AreEqual(new[] { "Key", "HopOff", "HopOff", "HopOff", "HopOff", "LampCord", "ChalkWrite", "ChalkWrite" }, Sounds.Select(sound => sound.Name).ToArray());
            Table.Close();
            yield return null;
            yield return null;
            Assert.AreSame(set.Night, player.CurrentMusic);

            // 끝까지 건너뛰면 지나간 마디의 소리가 한꺼번에 나지 않는다
            Sounds.Clear();
            Table.PlayEnding(Array.Empty<Footprint>());
            while (!Table.IsSceneOver)
            {
                Table.SkipScene();
                yield return null;
                yield return null;
            }

            Assert.LessOrEqual(Sounds.Count, 4, string.Join(" ", Sounds.Select(sound => sound.Name)));
        }

        [UnityTest]
        public IEnumerator Clock_AfterAWin_WindsAndStamps()
        {
            PassTheFirstRun();
            yield return LeaveFinished(9, true);
            ColdStart(SystemLanguage.Korean);
            yield return OpenGame();
            Listen();
            yield return WaitUntil(() => GameObject.Find("NextButton") != null, "결과");
            yield return Press("NextButton");
            yield return WaitUntil(() => CountOf("ChalkMark") == 1, "발자국이 찍히는 소리");
            Assert.AreEqual(1, CountOf("ClockWind"));
            Assert.AreEqual(1, CountOf("UITap"));
        }

        [UnityTest]
        public IEnumerator Buttons_OfBothScenes_AllSound([Values(SceneNames.Title, SceneNames.Game)] string scene)
        {
            PassTheFirstRun();
            yield return OpenScene(scene);
            int count = 0;
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                bool isSample = button.name == "EffectsLessButton" || button.name == "EffectsMoreButton";
                Assert.AreEqual(isSample ? 0 : 1, button.GetComponents<ButtonCue>().Length, button.name);
                if (isSample) continue;
                Assert.IsNotNull(button.GetComponent<ButtonCue>().Sound, button.name);
                count++;
            }

            Assert.Greater(count, 8);
            Assert.IsNotNull(Services.Get<SoundPlayer>().CurrentMusic, "이 씬에 곡이 없다");
        }

        // 일마다의 소리. 부딪힘은 한 프레임에 여섯까지라 다섯 아래일 때만 하나하나 본다.
        private void AgreeOnSound(PlayMoment moment, int frame)
        {
            switch (moment.Kind)
            {
                case PlayMomentKind.Struck:
                    Assert.IsTrue(IsHeard("PawStrike", frame), "치기");
                    Assert.IsTrue(s_hits.Any(name => IsHeard(name, frame)), "치기의 딱");
                    break;
                case PlayMomentKind.BallHit:
                    if (moment.Speed > 0.02) Assert.IsTrue(s_hits.Any(name => IsHeard(name, frame)), "부딪힘");
                    break;
                case PlayMomentKind.SoftHit:
                    Assert.IsTrue(IsHeard("Belly", frame, 4), "폭");
                    break;
                case PlayMomentKind.Pocketed:
                    Assert.IsTrue(IsHeard("Rattle", frame, 4), "달그락");
                    break;
                case PlayMomentKind.Tapped:
                    Assert.IsTrue(IsHeard("Tap", frame), "툭");
                    break;
                case PlayMomentKind.Missed:
                    Assert.IsTrue(Sounds.Any(sound => sound.Name == "Brush" && sound.Frame <= frame && frame - sound.Frame < 30), "허공을 젓기");
                    break;
                case PlayMomentKind.Seated:
                    if (moment.HasMoved) Assert.IsTrue(IsHeard("HopOff", frame), "옮겨 앉기");
                    break;
            }
        }

        // 같은 소리가 잇달아 나면 뒤의 것은 앞의 것에 묻힌다 (CUES 의 틈)
        private bool IsHeard(string name, int frame, int back = 0) => Sounds.Any(sound => sound.Name == name && sound.Frame <= frame && sound.Frame >= frame - back);

        private sealed class CountingHaptics : IHaptics
        {
            private readonly Dictionary<HapticKind, int> _counts = new Dictionary<HapticKind, int>();

            public bool IsSupported => true;
            public int All => _counts.Values.Sum();

            public int Count(HapticKind kind) => _counts.TryGetValue(kind, out int count) ? count : 0;

            public void Play(HapticKind kind) => _counts[kind] = Count(kind) + 1;
        }
    }
}
#endif
