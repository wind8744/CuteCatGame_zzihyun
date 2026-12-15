using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Audio;
using CatGames.Core.Settings;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>어떤 사건에 어떤 소리가 실제로 재생되는가. 표는 아래의 Expected 이고, 재생은 SoundPlayer.Played 로 센다.</summary>
    public sealed class MatchSoundTests : GameSceneTestBase
    {
        private const string LogVariable = "CATMAKJA_SOUND_LOG";
        private const float Frame = 1f / 60f;
        private const int MaxFrames = 60 * 150;
        private const int RealMatches = 4;
        private const float Quiet = 0.55f;

        private readonly List<string> _played = new List<string>();
        private SoundPlayer _player;

        [UnityTest]
        public IEnumerator Events_InRealMatches_PlayTheirSounds()
        {
            yield return OpenMatch();
            var heard = new HashSet<string>();
            var seen = new HashSet<SimEventType>();
            var all = new HashSet<string>();

            // MatchAudio 는 먼저 구독했다: 여기에 올 때 그 사건의 소리는 이미 났다
            Match.SimEventRaised += e =>
            {
                string expected = Expected(e);
                if (expected != null && _played.Contains(expected)) heard.Add(expected);
                seen.Add(e.Type);
            };
            for (int match = 0; match < RealMatches; match++)
            {
                Match.Restart();
                for (int frame = 0; frame < MaxFrames && Director.Stage != MatchStage.Result; frame++)
                {
                    _played.Clear();
                    _player.StopAllSounds();
                    Match.Advance(Frame, match % 2 == 0 ? ScriptedPlayer.Think(Director) : ScriptedPlayer.BreakBox(Director));
                    all.UnionWith(_played);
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

            foreach (string name in new[] { "SFX_Match_Ready", "SFX_Match_Go", "SFX_Charge_Ready", "SFX_Cat_Roll", "SFX_UI_Sticker" })
            {
                Assert.Contains(name, new List<string>(all), "구간과 상태의 소리");
            }

            TestContext.WriteLine("실제 경기에서 난 사건의 소리: " + string.Join(", ", heard));
            TestContext.WriteLine("실제 경기에서 난 모든 소리: " + string.Join(", ", all));
        }

        [UnityTest]
        public IEnumerator Events_RaisedOneByOne_PlayExactlyTheTable()
        {
            yield return OpenMatch();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);
            FieldInfo field = typeof(MatchRunner).GetField(nameof(MatchRunner.SimEventRaised), BindingFlags.Instance | BindingFlags.NonPublic);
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
                (Make(SimEventType.Hit, me, 2f, SimEvent.FlagCharged), new[] { "SFX_Hit_Charge", "SFX_Nabi_Fling" }),
                (Make(SimEventType.Bowl, me, 1f), new[] { "SFX_Hit_Light" }),
                (Make(SimEventType.Clash, me, 1f), new[] { "SFX_Clash" }),
                (Make(SimEventType.WallBounce, me, 3f), new[] { "SFX_Wall_Bounce" }),
                (Make(SimEventType.WallBounce, me, 9f), new[] { "SFX_Wall_Slam" }),
                (Make(SimEventType.ArmorBounce, me, 1f), new[] { "SFX_Grit_Deflect" }),
                (Make(SimEventType.GritGain, me, 1f), new[] { "SFX_Grit_Step1" }),
                (Make(SimEventType.GritGain, me, 2f), new[] { "SFX_Grit_Step2" }),
                (Make(SimEventType.GritGain, me, 3f), new[] { "SFX_Grit_Step3" }),
                (Make(SimEventType.ArmorOn, me), new[] { "SFX_Grit_Burst", "SFX_Hero_Hiss" }),
                (Make(SimEventType.GetUp, me), new[] { "SFX_Cat_GetUp" }),
                (Make(SimEventType.BoxTilt, me), new[] { "SFX_BoxPile_Tilt" }),
                (Make(SimEventType.BoxCollapse, me), new[] { "SFX_BoxPile_Collapse" }),
                (Make(SimEventType.Watchdog, me), new[] { "SFX_Cat_Return" }),
                (Make(SimEventType.Finish, me), new[] { "SFX_Match_Finish" }),
                (Make(SimEventType.TimeUp, me), new[] { "SFX_Match_TimeUp" }),
                (Make(SimEventType.Decided, me), new[] { "SFX_Match_TimeUp" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Yarn), Array.Empty<string>()),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Box), new[] { "SFX_Box_PutOn" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Spring), new[] { "SFX_Spring_Place" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Cucumber), new[] { "SFX_Cucumber_Place" }),
                (Make(SimEventType.ItemUsed, me, (float)ItemKind.Vacuum), new[] { "SFX_Vacuum_Start" }),
                (Make(SimEventType.YarnThrown, me), new[] { "SFX_Yarn_Throw" }),
                (Make(SimEventType.YarnBounce, me, 1f), new[] { "SFX_Yarn_Bounce" }),
                (Make(SimEventType.YarnReturned, me), new[] { "SFX_Hit_Light" }),
                (Make(SimEventType.YarnHit, me, 1f), new[] { "SFX_Yarn_Hit", "SFX_Nabi_Startle" }),
                (Make(SimEventType.ItemBlocked, me, (float)ItemKind.Box), new[] { "SFX_Box_Block" }),
                (Make(SimEventType.ItemBlocked, me, (float)ItemKind.Vacuum), new[] { "SFX_Vacuum_Bump" }),
                (Make(SimEventType.BoxOff, me), new[] { "SFX_Box_Burst" }),
                (Make(SimEventType.SpringLaunch, me), new[] { "SFX_Spring_Launch", "SFX_Nabi_Fling" }),
                (Make(SimEventType.SpringLand, me), new[] { "SFX_Spring_Land" }),
                (Make(SimEventType.CucumberScare, me), new[] { "SFX_Cucumber_Scare", "SFX_Nabi_Startle" }),
                (Make(SimEventType.VacuumBump, me, 1f), new[] { "SFX_Vacuum_Bump", "SFX_Nabi_Startle" }),
                (Make(SimEventType.VacuumCrash, me), new[] { "SFX_Vacuum_Bump", "SFX_Vacuum_Stop" }),
                (Make(SimEventType.VacuumOff, me), new[] { "SFX_Vacuum_Stop" }),
                (Make(SimEventType.WindWarn, -1), new[] { "SFX_Wind_Warn" }),
                (Make(SimEventType.WindBlow, -1), new[] { "SFX_Wind_Blow" }),
                (Make(SimEventType.BootWarn, -1), new[] { "SFX_Boot_Warn" }),
                (Make(SimEventType.PatrolTurn, -1), new[] { "SFX_RobotVac_Warn" }),
                (Make(SimEventType.GiantYarnStart, -1), new[] { "SFX_RobotVac_Warn" }),
                (Make(SimEventType.HazardBump, -1, 1f, (int)MoverKind.Boot), new[] { "SFX_Hit_Heavy", "SFX_Nabi_Startle" }),
                (Make(SimEventType.HazardBump, -1, 1f, (int)MoverKind.Patrol), new[] { "SFX_Vacuum_Bump", "SFX_Nabi_Startle" }),
                (Make(SimEventType.Fall, me), new[] { "SFX_Cat_Fall" }),
                (Make(SimEventType.FallReturn, me), new[] { "SFX_Cat_Return" }),
            };
            foreach ((SimEvent e, string[] sounds) in table)
            {
                // 같은 소리의 틈(MinInterval)을 지나 보낸다
                yield return new WaitForSecondsRealtime(Quiet);
                _player.StopAllSounds();
                _played.Clear();
                ((Action<SimEvent>)field.GetValue(Match)).Invoke(e);
                CollectionAssert.AreEquivalent(sounds, _played, e.Type + " 값 " + e.Value + " 깃발 " + e.Flags);
                Assert.AreEqual(sounds.Length, _player.ActiveVoices, e.Type + ": 재생기의 자리");
            }
        }

        [UnityTest]
        public IEnumerator Music_FollowsTheMatch_AndPauseHoldsSounds()
        {
            yield return BootToTitle();
            _player = Services.Get<SoundPlayer>();
            Assert.AreEqual("BGM_Title", _player.CurrentMusic.name);
            _player.Played += OnPlayed;
            yield return TouchStart();
            CollectionAssert.Contains(_played, "SFX_UI_Start", "시작 단추의 소리가 씬을 넘어 난다");
            Assert.AreEqual("BGM_Match_A", _player.CurrentMusic.name);
            Match.enabled = false;
            Match.Skip();
            Match.Restart();
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);

            Match.Advance(Frame, new SimInput { Shove = true });
            Match.PressShove();
            Match.Advance(Frame, new SimInput { Shove = true });
            Match.enabled = true;
            int playing = _player.ActiveVoices;
            Assert.Greater(playing, 0, "전제: 모으는 소리가 나고 있다");
            yield return Tap(PauseButton);
            Assert.IsTrue(_player.IsPaused);
            CollectionAssert.Contains(_played, "SFX_UI_Tap", "멈춘 뒤에도 단추의 소리는 난다");
            Assert.AreEqual("BGM_Match_A", _player.CurrentMusic.name, "음악은 낮게 이어진다");
            yield return Tap(ResumeButton);
            yield return WaitUntil(() => !_player.IsPaused, "소리 이어 틀기");

            Match.enabled = false;
            while (Director.Stage == MatchStage.Run && MatchClock.SecondsLeft(Director.World) > Match.Feel.RushSeconds + 1f) Match.Advance(Frame, default);
            Assert.AreEqual("BGM_Match_A", _player.CurrentMusic.name);
            while (Director.Stage == MatchStage.Run && MatchClock.SecondsLeft(Director.World) > 4f) Match.Advance(Frame, default);
            Assert.AreEqual("BGM_Match_Rush", _player.CurrentMusic.name, "남은 10초");
            CollectionAssert.Contains(_played, "SFX_Match_Tick", "마지막 5초의 째깍");
            for (int i = 0; i < MaxFrames && Director.Stage != MatchStage.Result; i++) Match.Advance(Frame, default);
            Assert.AreEqual(Director.PlayerWon ? "BGM_Win" : "BGM_Lose", _player.CurrentMusic.name);
            CollectionAssert.Contains(_played, Director.PlayerWon ? "SFX_Hero_Happy" : "SFX_Hero_Sad");
        }

        [UnityTest]
        public IEnumerator Volume_SettingsAtZero_PlaySilently()
        {
            yield return OpenMatch();
            Services.Get<DeviceSettings>().SetSfxVolume(0f);
            Services.Get<DeviceSettings>().SetMusicVolume(0f);
            yield return null;
            yield return null;
            float loudest = 0f;
            _player.Played += (cue, clip, volume, pitch) => loudest = Mathf.Max(loudest, volume);
            while (Director.Stage != MatchStage.Run) Match.Advance(Frame, default);
            for (int i = 0; i < 300; i++) Match.Advance(Frame, ScriptedPlayer.Think(Director));
            Assert.AreEqual(0f, loudest);
            foreach (AudioSource source in _player.GetComponents<AudioSource>())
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
            yield return OpenMatch();
            var lines = new List<string>();
            int most = 0;
            double start = Time.realtimeSinceStartupAsDouble;
            _player.Played += (cue, clip, volume, pitch) =>
            {
                lines.Add(string.Join("\t", new[]
                {
                    (Time.realtimeSinceStartupAsDouble - start).ToString("F4", CultureInfo.InvariantCulture), clip.name,
                    volume.ToString("F3", CultureInfo.InvariantCulture), pitch.ToString("F3", CultureInfo.InvariantCulture), cue.MaxVoices.ToString(), cue.Loop ? "loop" : "once",
                }));
                most = Mathf.Max(most, _player.ActiveVoices);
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

        private static SimEvent Make(SimEventType type, int actor, float value = 0f, int flags = 0)
        {
            return new SimEvent { Type = type, Actor = actor, Target = 1, Value = value, Flags = flags };
        }

        private IEnumerator OpenMatch()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Match.enabled = false;
            _player = Services.Get<SoundPlayer>();
            Match.Restart();
            _player.Played += OnPlayed;
        }

        // 변형의 번호를 뗀 이름으로 센다
        private void OnPlayed(SoundCue cue, AudioClip clip, float volume, float pitch)
        {
            string name = clip.name;
            int cut = name.LastIndexOf('_');
            _played.Add(int.TryParse(name.Substring(cut + 1), out _) ? name.Substring(0, cut) : name);
        }
    }
}
