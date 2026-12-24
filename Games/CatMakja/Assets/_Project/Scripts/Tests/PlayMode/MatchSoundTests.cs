using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;
using CatGames.Core.TestSupport;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>어떤 사건에 어떤 소리가 실제로 재생되는가. 표는 아래의 Expected 이고, 재생은 SoundPlayer.Played 로 센다.</summary>
    public sealed class MatchSoundTests : SoundTestBase
    {
        private const string LogVariable = "CATMAKJA_SOUND_LOG";
        private const string RecordVariable = "CATMAKJA_SOUND_WAV";
        private const float AfterResult = 14f;
        private const int RealMatches = 4;
        private const float Quiet = 0.55f;

        [UnityTest]
        public IEnumerator Events_InRealMatches_PlayTheirSounds()
        {
            yield return OpenSoundMatch();
            var heard = new HashSet<string>();
            var seen = new HashSet<SimEventType>();
            var all = new HashSet<string>();

            // MatchAudio 는 먼저 구독했다: 여기에 올 때 그 사건의 소리는 이미 났다
            Match.SimEventRaised += e =>
            {
                string expected = Expected(e);
                if (expected != null && Heard.Contains(expected)) heard.Add(expected);
                seen.Add(e.Type);
            };
            for (int match = 0; match < RealMatches; match++)
            {
                Match.Restart();
                for (int frame = 0; frame < MaxFrames && Director.Stage != MatchStage.Result; frame++)
                {
                    Heard.Clear();
                    Player.StopAllSounds();
                    Match.Advance(Frame, match % 2 == 0 ? ScriptedPlayer.Think(Director) : ScriptedPlayer.BreakBox(Director));
                    all.UnionWith(Heard);
                }

                yield return null;
            }

            foreach (string name in new[]
                     {
                         "SFX_Shove_Dash", "SFX_Shove_Whiff", "SFX_Hit_Light", "SFX_Hit_Heavy", "SFX_Hit_Charge", "SFX_Charge_Build", "SFX_Cat_GetUp",
                         "SFX_BoxPile_Tilt", "SFX_BoxPile_Collapse",
                     })
            {
                Assert.Contains(name, new List<string>(heard), "사건이 났는데 소리가 안 났다. 본 사건: " + string.Join(", ", seen));
            }

            foreach (string name in new[] { "SFX_Match_Ready", "SFX_Match_Go", "SFX_Charge_Ready", "SFX_Cat_Roll", "SFX_UI_Card", "SFX_Sparrow" })
            {
                Assert.Contains(name, new List<string>(all), "구간과 상태의 소리");
            }

            TestContext.WriteLine("실제 경기에서 난 사건의 소리: " + string.Join(", ", heard));
            TestContext.WriteLine("실제 경기에서 난 모든 소리: " + string.Join(", ", all));
        }

        [UnityTest]
        public IEnumerator Events_RaisedOneByOne_PlayExactlyTheTable()
        {
            yield return OpenSoundMatch();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);

            // 중계의 자막은 같은 사건을 듣고 제 박자로 뜬다: 자막의 소리는 ScreenSoundTests 가 본다
            UnityEngine.Object.FindAnyObjectByType<MatchCommentary>().enabled = false;
            int me = Director.PlayerCat;
            (SimEvent Event, string[] Sounds)[] table =
            {
                (Make(SimEventType.ShoveStart, me), new[] { "SFX_Charge_Build" }),
                (Make(SimEventType.ShoveStart, 1), Array.Empty<string>()),
                (Make(SimEventType.LungeStart, me), new[] { "SFX_Shove_Dash" }),
                (Make(SimEventType.LungeStart, me, 0f, SimEvent.FlagCharged), new[] { "SFX_Shove_Dash", "SFX_Hero_Effort" }),
                (Make(SimEventType.Whiff, me), new[] { "SFX_Shove_Whiff" }),
                (Make(SimEventType.Hit, me, 1f), new[] { "SFX_Hit_Light", "SFX_Nabi_Startle" }),
                (Make(SimEventType.Hit, me, 1.3f), new[] { "SFX_Hit_Heavy", "SFX_Nabi_Startle" }),
                (Make(SimEventType.Hit, me, 1f, SimEvent.FlagCounter), new[] { "SFX_Hit_Heavy", "SFX_Nabi_Startle" }),
                (Make(SimEventType.Hit, me, 2f, SimEvent.FlagCharged), new[] { "SFX_Hit_Charge", "SFX_Nabi_Fling", "SFX_Sparrow" }),
                (Make(SimEventType.Hit, me, 1f, SimEvent.FlagOwnGoal), new[] { "SFX_Hit_Light", "SFX_Nabi_Startle", "SFX_Sparrow" }),
                (Make(SimEventType.Bowl, me, 1f), new[] { "SFX_Bowl", "SFX_Sparrow" }),
                (Make(SimEventType.Clash, me, 1f), new[] { "SFX_Clash" }),
                (Make(SimEventType.WallBounce, me, 3f), new[] { "SFX_Wall_Bounce" }),
                (Make(SimEventType.WallBounce, me, 9f), new[] { "SFX_Wall_Slam" }),
                (Make(SimEventType.ArmorBounce, me, 1f), new[] { "SFX_Grit_Deflect", "SFX_Sparrow" }),
                (Make(SimEventType.GritGain, me, 1f), new[] { "SFX_Grit_Step1" }),
                (Make(SimEventType.GritGain, me, 2f), new[] { "SFX_Grit_Step2" }),
                (Make(SimEventType.GritGain, me, 3f), new[] { "SFX_Grit_Step3" }),
                (Make(SimEventType.ArmorOn, me), new[] { "SFX_Grit_Burst", "SFX_Hero_Hiss", "SFX_Sparrow" }),
                (Make(SimEventType.ArmorOff, me), new[] { "SFX_Grit_Off" }),
                (Make(SimEventType.GetUp, me), new[] { "SFX_Cat_GetUp" }),
                (Make(SimEventType.BoxTilt, me), new[] { "SFX_BoxPile_Tilt" }),
                (Make(SimEventType.BoxCollapse, me), new[] { "SFX_BoxPile_Collapse", "SFX_Sparrow" }),
                (Make(SimEventType.Watchdog, me), new[] { "SFX_Cat_Return" }),
                (Make(SimEventType.Finish, me), new[] { "SFX_Match_Finish" }),
                (Make(SimEventType.TimeUp, me), new[] { "SFX_Match_TimeUp" }),
                // 전반에는 견줄 기록이 없다: 완주한 기록이 있을 때의 부저는 Decided_... 시험이 본다
                (Make(SimEventType.Decided, me), new[] { "SFX_Match_Broken" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Yarn), Array.Empty<string>()),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Box), new[] { "SFX_Box_PutOn" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Spring), new[] { "SFX_Spring_Place" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Cucumber), new[] { "SFX_Cucumber_Place" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Vacuum), new[] { "SFX_Vacuum_Start" }),
                (Make(SimEventType.YarnThrown, me), new[] { "SFX_Yarn_Throw" }),
                (Make(SimEventType.YarnBounce, me, 1f), new[] { "SFX_Yarn_Bounce" }),
                (Make(SimEventType.YarnReturned, me), new[] { "SFX_Yarn_Return" }),
                (Make(SimEventType.ItemGone, me), new[] { "SFX_Prop_Gone" }),
                (Make(SimEventType.ItemGone, me, 0f, SimEvent.FlagCleared), new[] { "SFX_Prop_Sucked" }),
                (Make(SimEventType.ItemRefill, me), new[] { "SFX_Item_Refill" }),
                (Make(SimEventType.ItemRefill, 1), Array.Empty<string>()),
                (Make(SimEventType.YarnHit, me, 1f), new[] { "SFX_Yarn_Hit", "SFX_Nabi_Startle" }),
                (Make(SimEventType.ItemBlocked, me, (float)ItemKind.Box), new[] { "SFX_Box_Block" }),
                (Make(SimEventType.ItemBlocked, me, (float)ItemKind.Vacuum), new[] { "SFX_Vacuum_Bump" }),
                (Make(SimEventType.BoxOff, me), new[] { "SFX_Box_Burst" }),
                (Make(SimEventType.SpringLaunch, me), new[] { "SFX_Spring_Launch", "SFX_Nabi_Fling", "SFX_Sparrow" }),
                (Make(SimEventType.SpringLand, me), new[] { "SFX_Spring_Land" }),
                (Make(SimEventType.SpringBump, me, 1f), new[] { "SFX_Hit_Light", "SFX_Nabi_Startle" }),
                (Make(SimEventType.CucumberScare, me), new[] { "SFX_Cucumber_Scare", "SFX_Nabi_Startle", "SFX_Sparrow" }),
                (Make(SimEventType.VacuumBump, me, 1f), new[] { "SFX_Vacuum_Bump", "SFX_Nabi_Startle" }),
                (Make(SimEventType.VacuumCrash, me), new[] { "SFX_Vacuum_Bump", "SFX_Vacuum_Stop" }),
                (Make(SimEventType.VacuumOff, me), new[] { "SFX_Vacuum_Stop" }),
                (Make(SimEventType.WindWarn, -1), new[] { "SFX_Wind_Warn" }),
                (Make(SimEventType.WindBlow, -1), new[] { "SFX_Wind_Blow" }),
                (Make(SimEventType.BootWarn, -1), new[] { "SFX_Boot_Warn" }),
                (Make(SimEventType.PatrolTurn, -1), new[] { "SFX_RobotVac_Warn" }),
                (Make(SimEventType.GiantYarnStart, -1), new[] { "SFX_GiantYarn_Warn" }),
                (Make(SimEventType.HazardBump, -1, 1f, (int)MoverKind.Boot), new[] { "SFX_Boot_Bump", "SFX_Nabi_Startle", "SFX_Sparrow" }),
                (Make(SimEventType.HazardBump, -1, 1f, (int)MoverKind.GiantYarn), new[] { "SFX_GiantYarn_Bump", "SFX_Nabi_Startle", "SFX_Sparrow" }),
                (Make(SimEventType.HazardBump, -1, 1f, (int)MoverKind.Patrol), new[] { "SFX_Vacuum_Bump", "SFX_Nabi_Startle", "SFX_Sparrow" }),
                (Make(SimEventType.Fall, me), new[] { "SFX_Cat_Fall", "SFX_Sparrow" }),
                (Make(SimEventType.FallReturn, me), new[] { "SFX_Cat_Return" }),
            };
            foreach ((SimEvent e, string[] sounds) in table)
            {
                // 같은 소리의 틈(MinInterval)을 지나 보낸다
                yield return new WaitForSecondsRealtime(Quiet);
                Player.StopAllSounds();
                Heard.Clear();
                Raise(e);
                CollectionAssert.AreEquivalent(sounds, Heard, e.Type + " 값 " + e.Value + " 깃발 " + e.Flags);
                Assert.AreEqual(sounds.Length, Player.ActiveVoices, e.Type + ": 재생기의 자리");
            }
        }

        [UnityTest]
        public IEnumerator Music_FollowsTheMatch_AndPauseHoldsSounds()
        {
            yield return BootToTitle();
            Listen();
            Assert.AreEqual("BGM_Title", Player.CurrentMusic.name);
            yield return TouchStart();
            CollectionAssert.Contains(Heard, "SFX_UI_Start", "시작 단추의 소리가 씬을 넘어 난다");
            Assert.AreEqual("BGM_Match_Alley", Player.CurrentMusic.name);
            Match.enabled = false;
            Match.Skip();
            Match.Restart();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);

            Match.Advance(Frame, new SimInput { Shove = true });
            Match.PressShove();
            Match.Advance(Frame, new SimInput { Shove = true });
            Match.enabled = true;
            int playing = Player.ActiveVoices;
            Assert.Greater(playing, 0, "전제: 모으는 소리가 나고 있다");
            yield return Tap(PauseButton);
            Assert.IsTrue(Player.IsPaused);
            CollectionAssert.Contains(Heard, "SFX_UI_Tap", "멈춘 뒤에도 단추의 소리는 난다");
            Assert.AreEqual("BGM_Match_Alley", Player.CurrentMusic.name, "음악은 낮게 이어진다");
            yield return Tap(ResumeButton);
            yield return WaitUntil(() => !Player.IsPaused, "소리 이어 틀기");

            Match.enabled = false;
            while (Director.Stage == MatchStage.Run && MatchClock.SecondsLeft(Director.World) > Match.Feel.RushSeconds + 1f) Match.Advance(Frame, default);
            Assert.AreEqual("BGM_Match_Alley", Player.CurrentMusic.name);
            while (Director.Stage == MatchStage.Run && MatchClock.SecondsLeft(Director.World) > 4f) Match.Advance(Frame, default);
            CollectionAssert.Contains(Heard, "SFX_Rush_Start", "남은 10초");
            yield return WaitUntil(() => Player.MusicLayerLevel >= 1f, "막판의 층");
            Assert.AreEqual("BGM_Match_Alley", Player.CurrentMusic.name, "곡은 끊기지 않고 층이 올라온다");
            Assert.Greater(Player.MusicPitch, 1f, "반음 올라가고 빨라진다");
            CollectionAssert.Contains(Heard, "SFX_Match_Tick", "마지막 5초의 째깍");
            for (int i = 0; i < MaxFrames && Director.Stage != MatchStage.Result; i++) Match.Advance(Frame, default);
            string result = Director.PlayerWon ? "BGM_Win" : "BGM_Lose";
            StringAssert.StartsWith(result, Player.CurrentMusic.name, "승패의 곡은 카드가 승패를 보이는 그 순간에 나온다");
            CollectionAssert.Contains(Heard, "SFX_Race_Roll");
            CollectionAssert.DoesNotContain(Heard, "SFX_News_Stamp", "전제: 두 기록이 아직 달린다");
            yield return WaitUntil(() => Heard.Contains("SFX_News_Stamp"), "기록이 찍히는 소리");
            StringAssert.StartsWith(result, Player.CurrentMusic.name, "다 달려도 곡은 끊기지 않는다");
            CollectionAssert.Contains(Heard, Director.PlayerWon ? "SFX_Hero_Happy" : "SFX_Hero_Sad");
        }

        [UnityTest]
        public IEnumerator Volume_SettingsAtZero_PlaySilently()
        {
            yield return OpenSoundMatch();
            Services.Get<DeviceSettings>().SetSfxVolume(0f);
            Services.Get<DeviceSettings>().SetMusicVolume(0f);
            yield return null;
            yield return null;
            float loudest = 0f;
            Player.Played += (cue, clip, volume, pitch) => loudest = Mathf.Max(loudest, volume);
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);
            for (int i = 0; i < 300; i++) Match.Advance(Frame, ScriptedPlayer.Think(Director));
            Assert.AreEqual(0f, loudest);
            foreach (AudioSource source in Player.GetComponents<AudioSource>())
            {
                if (source.clip != null) Assert.AreEqual(0f, source.volume, source.clip.name);
            }
        }

        /// <summary>실제 속도로 한 경기를 돌며 난 소리를 시각과 함께 적는다. 겹칠 때의 최대 음량을 밖에서 섞어 잰다. 환경 변수가 있을 때만 돈다 (1–2 분).</summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Log_RealTimeMatch_WritesWhatPlayed()
        {
            string path = Environment.GetEnvironmentVariable(LogVariable);
            if (string.IsNullOrEmpty(path)) Assert.Ignore(LogVariable + " 이 없다");
            yield return OpenSoundMatch();
            var lines = new List<string>();
            int most = 0;
            double start = Time.realtimeSinceStartupAsDouble;
            Player.Played += (cue, clip, volume, pitch) =>
            {
                lines.Add(string.Join("\t", new[]
                {
                    (Time.realtimeSinceStartupAsDouble - start).ToString("F4", CultureInfo.InvariantCulture), clip.name,
                    volume.ToString("F3", CultureInfo.InvariantCulture), pitch.ToString("F3", CultureInfo.InvariantCulture), cue.MaxVoices.ToString(), cue.Loop ? "loop" : "once",
                }));
                most = Mathf.Max(most, Player.ActiveVoices);
            };
            float last = Time.realtimeSinceStartup;
            while (Director.Stage != MatchStage.Result)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                if (now - last < Frame) continue;
                Match.Advance(now - last, ScriptedPlayer.Think(Director));
                last = now;
            }

            lines.Add("# voices " + most);
            File.WriteAllLines(path, lines);
        }

        /// <summary>
        /// 실제 경기 한 판을 게임이 섞은 그대로 녹음한다 (AudioRenderer: 장치로는 나가지 않는다). 효과음마다 나온 때를 옆의 .tsv 에 적는다.
        /// 환경 변수가 있을 때만 돈다 (2–3 분).
        /// </summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Record_RealTimeMatch_WritesWhatTheEngineMixed()
        {
            string path = Environment.GetEnvironmentVariable(RecordVariable);
            if (string.IsNullOrEmpty(path)) Assert.Ignore(RecordVariable + " 이 없다");
            yield return OpenSoundMatch();
            var lines = new List<string>();
            using var recorder = new EngineRecorder(path);
            Player.Played += (cue, clip, volume, pitch) =>
            {
                lines.Add(string.Join("\t", recorder.Seconds.ToString("F2", CultureInfo.InvariantCulture), clip.name, volume.ToString("F2", CultureInfo.InvariantCulture),
                    pitch.ToString("F2", CultureInfo.InvariantCulture), Director.Stage.ToString(), Player.ActiveVoices.ToString()));
            };
            string music = null;
            float sinceResult = 0f;
            while (sinceResult < AfterResult)
            {
                yield return recorder.NextFrame();
                Match.Advance(Frame, ScriptedPlayer.Think(Director));
                if (Director.Stage == MatchStage.Result) sinceResult += Frame;
                string now = Player.CurrentMusic != null ? Player.CurrentMusic.name : "-";
                if (now != music) lines.Add(recorder.Seconds.ToString("F2", CultureInfo.InvariantCulture) + "\t" + now + "\t-\t-\t" + Director.Stage + "\t-");
                music = now;
            }

            File.WriteAllLines(path + ".tsv", lines);
        }

        private static string Expected(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.ShoveStart: return "SFX_Charge_Build";
                case SimEventType.LungeStart: return "SFX_Shove_Dash";
                case SimEventType.Whiff: return "SFX_Shove_Whiff";
                case SimEventType.Hit when (e.Flags & SimEvent.FlagCharged) != 0: return "SFX_Hit_Charge";
                case SimEventType.Hit when (e.Flags & SimEvent.FlagCounter) != 0: return "SFX_Hit_Heavy";
                case SimEventType.Hit: return "SFX_Hit_Light";
                case SimEventType.GetUp: return "SFX_Cat_GetUp";
                case SimEventType.BoxTilt: return "SFX_BoxPile_Tilt";
                case SimEventType.BoxCollapse: return "SFX_BoxPile_Collapse";
                default: return null;
            }
        }
    }
}
