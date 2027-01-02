#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Audio;
using CatGames.Core.Audio;

namespace CatGames.CatPool.Tests.PlayMode
{
    /// <summary>재생기가 낸 소리를 프레임과 함께 적는다. 끝나면 GiveBack 으로 늦춘 틈을 돌려준다.</summary>
    internal sealed class SoundLog
    {
        private static readonly FieldInfo s_gap = typeof(SoundCue).GetField("_minInterval", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly Dictionary<SoundCue, float> _gaps = new Dictionary<SoundCue, float>();

        public List<HeardSound> Sounds { get; } = new List<HeardSound>();

        public static SoundSetAsset Set => AssetDatabase.LoadAssetAtPath<SoundSetAsset>("Assets/_Project/Data/SO_SoundSet_Main.asset");

        /// <summary>재생기가 내는 소리를 모두 적기 시작한다.</summary>
        public void Listen()
        {
            Sounds.Clear();
            foreach (PoolSoundId id in Enum.GetValues(typeof(PoolSoundId))) DropGap(Set.Get(id));
            GameAudio.EnsureStarted().Played += (cue, clip, volume, pitch) => Sounds.Add(new HeardSound(NameOf(clip.name), Time.frameCount, volume, pitch));
        }

        public void GiveBack()
        {
            foreach (KeyValuePair<SoundCue, float> gap in _gaps) s_gap.SetValue(gap.Key, gap.Value);
            _gaps.Clear();
        }

        // 틈은 실제 시간으로 잰다. 시험의 프레임은 실제보다 몇 배 빨리 흘러 멀쩡한 소리가 틈에 걸린다. 에셋의 파일은 바뀌지 않는다.
        private void DropGap(SoundCue cue)
        {
            if (!_gaps.ContainsKey(cue)) _gaps.Add(cue, cue.MinInterval);
            s_gap.SetValue(cue, 0f);
        }

        /// <summary>SFX_Ball_Soft_01 → BallSoft.</summary>
        private static string NameOf(string clip) => string.Concat(clip.Split('_').Skip(1).Where(part => !int.TryParse(part, out _)));
    }
}
#endif
