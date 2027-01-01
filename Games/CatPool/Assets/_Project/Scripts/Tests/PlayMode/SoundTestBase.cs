#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Audio;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>무슨 소리가 언제 났는지 적으며 판을 치는 시험의 바탕.</summary>
    public abstract class SoundTestBase : MatchTestBase
    {
        private static readonly FieldInfo s_gap = typeof(SoundCue).GetField("_minInterval", BindingFlags.Instance | BindingFlags.NonPublic);

        internal readonly List<Heard> Sounds = new List<Heard>();
        private readonly Dictionary<SoundCue, float> _gaps = new Dictionary<SoundCue, float>();

        internal static SoundSetAsset Set => AssetDatabase.LoadAssetAtPath<SoundSetAsset>("Assets/_Project/Data/SO_SoundSet_Main.asset");

        [TearDown]
        public void GiveGapsBack()
        {
            foreach (KeyValuePair<SoundCue, float> gap in _gaps) s_gap.SetValue(gap.Key, gap.Value);
            _gaps.Clear();
        }

        /// <summary>재생기가 내는 소리를 모두 적기 시작한다.</summary>
        protected void Listen()
        {
            Sounds.Clear();
            foreach (PoolSoundId id in Enum.GetValues(typeof(PoolSoundId))) DropGap(Set.Get(id));
            GameAudio.EnsureStarted().Played += (cue, clip, volume, pitch) => Sounds.Add(new Heard(NameOf(clip.name), Time.frameCount, volume, pitch));
        }

        // 틈은 실제 시간으로 잰다. 시험의 프레임은 실제보다 몇 배 빨리 흘러 멀쩡한 소리가 틈에 걸린다. 에셋의 파일은 바뀌지 않는다.
        private void DropGap(SoundCue cue)
        {
            if (!_gaps.ContainsKey(cue)) _gaps.Add(cue, cue.MinInterval);
            s_gap.SetValue(cue, 0f);
        }

        protected int CountOf(params string[] names) => Sounds.Count(sound => names.Contains(sound.Name));

        /// <summary>SFX_Ball_Soft_01 → BallSoft.</summary>
        private static string NameOf(string clip) => string.Concat(clip.Split('_').Skip(1).Where(part => !int.TryParse(part, out _)));

        /// <summary>봇이 고른 대로 바로 정한다. 정할 것이 없으면 아무 일도 없다.</summary>
        internal void Act(PoolBot mind)
        {
            if (Play.Stage == PlayStage.Seat)
            {
                Play.Sit(mind.ChooseSeat(Play.Match));
            }
            else if (Play.Stage == PlayStage.Aim)
            {
                Shot shot = mind.Tremble(Play.Match, mind.ChooseShot(Play.Match));
                Play.Aim(shot.DirectionX, shot.DirectionY);
                Play.Shoot(shot.Speed / Play.Setup.Tuning.MaxSpeed);
            }
        }

        internal readonly struct Heard
        {
            public Heard(string name, int frame, float volume, float pitch)
            {
                Name = name;
                Frame = frame;
                Volume = volume;
                Pitch = pitch;
            }

            public string Name { get; }
            public int Frame { get; }
            public float Volume { get; }
            public float Pitch { get; }
        }
    }
}
#endif
