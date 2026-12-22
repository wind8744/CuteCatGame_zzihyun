using System.Collections.Generic;
using CatGames.Core.Audio;

namespace CatGames.CatVillage.Audio
{
    /// <summary>
    /// 마을의 입들. 한 입은 한 번에 한 소리만 낸다 (냥막자의 CatTalk 와 같은 생각이다).
    /// - 한 프레임에 여러 말이 오면 무거운 것 하나, 같으면 나중 것이 남는다.
    /// - 말하는 중이거나 쉬는 시간이면 더 무거운 말만 하던 말을 끊고 나온다.
    /// - 이어지는 골골은 바탕이다: 어떤 답이든 그것을 끊고 나온다.
    /// SoundBoard 만 부른다. 입은 처음 말할 때 하나 만들고 다시 쓴다. 그 뒤로는 할당이 없다.
    /// </summary>
    internal sealed class VoiceMouths
    {
        private readonly SoundPlayer _player;
        private readonly AudioSetAsset _audio;
        private readonly List<Mouth> _mouths = new List<Mouth>();

        public VoiceMouths(SoundPlayer player, AudioSetAsset audio)
        {
            _player = player;
            _audio = audio;
        }

        /// <summary>할 말을 넣는다. Tick 이 때가 되면 낸다.</summary>
        public void Say(in VoiceLine line, double now)
        {
            Mouth mouth = Find(line.Mouth);
            if (mouth.HasNext && line.Rank < mouth.Next.Rank)
            {
                return;
            }

            mouth.Next = line;
            mouth.NextTime = now + line.DelaySeconds;
            mouth.HasNext = true;
        }

        /// <summary>때가 된 말을 낸다. 누름에 대한 답(미루지 않은 말)이 하나라도 났으면 true.</summary>
        public bool Tick(double now)
        {
            bool hasAnswered = false;
            for (int i = 0; i < _mouths.Count; i++)
            {
                Mouth mouth = _mouths[i];
                if (mouth.HasNext && now >= mouth.NextTime)
                {
                    mouth.HasNext = false;
                    if (TrySpeak(mouth, now))
                    {
                        hasAnswered |= mouth.Next.Rank > VoiceRank.Call && mouth.Next.DelaySeconds <= 0f;
                    }
                }

                UpdateTail(mouth, now);
            }

            return hasAnswered;
        }

        /// <summary>그 id 의 입만 남기고 모두 조용히 한다 (지역을 떠나거나 잠들 때). 하려던 말도 버린다.</summary>
        public void HushExcept(string id)
        {
            for (int i = 0; i < _mouths.Count; i++)
            {
                if (_mouths[i].Id.Id != id)
                {
                    Hush(_mouths[i]);
                }
            }
        }

        /// <summary>모든 입을 조용히 한다 (씬을 떠날 때). 골골도 끝난다.</summary>
        public void HushAll()
        {
            for (int i = 0; i < _mouths.Count; i++)
            {
                Hush(_mouths[i]);
            }
        }

        private void Hush(Mouth mouth)
        {
            _player.Stop(mouth.Voice, _audio.VoiceHushSeconds);
            mouth.HasNext = false;
            mouth.Tail = null;
            mouth.IsTailing = false;
        }

        private bool TrySpeak(Mouth mouth, double now)
        {
            VoiceLine line = mouth.Next;
            bool isBusy = !mouth.IsTailing && (now < mouth.RestUntil || _player.IsPlaying(mouth.Voice));
            if ((isBusy && line.Rank <= mouth.Rank) || (line.Rank == VoiceRank.Call && IsAnyoneSpeaking()))
            {
                return false;
            }

            SoundHandle said = _player.Play(line.Cue, line.Volume);
            if (!said.IsValid)
            {
                return false;
            }

            _player.Stop(mouth.Voice, _audio.VoiceCutSeconds);
            mouth.Voice = said;
            mouth.Rank = line.Rank;
            mouth.RestUntil = now + _audio.VoiceRestSeconds;
            mouth.Tail = line.Tail;
            mouth.TailVolume = line.Volume;
            mouth.IsTailing = false;
            return true;
        }

        private void UpdateTail(Mouth mouth, double now)
        {
            if (mouth.IsTailing)
            {
                if (now >= mouth.TailEnd)
                {
                    mouth.IsTailing = false;
                    _player.Stop(mouth.Voice, _audio.PurrFadeSeconds);
                }

                return;
            }

            if (mouth.Tail == null || _player.IsPlaying(mouth.Voice))
            {
                return;
            }

            mouth.Voice = _player.Play(mouth.Tail, mouth.TailVolume);
            mouth.IsTailing = mouth.Voice.IsValid;
            mouth.TailEnd = now + _audio.PurrSeconds;
            mouth.Tail = null;
        }

        private bool IsAnyoneSpeaking()
        {
            for (int i = 0; i < _mouths.Count; i++)
            {
                if (_player.IsPlaying(_mouths[i].Voice))
                {
                    return true;
                }
            }

            return false;
        }

        private Mouth Find(VoiceMouth id)
        {
            for (int i = 0; i < _mouths.Count; i++)
            {
                if (_mouths[i].Id.IsSame(id))
                {
                    return _mouths[i];
                }
            }

            var mouth = new Mouth(id);
            _mouths.Add(mouth);
            return mouth;
        }

        // 입 하나의 지금: 내는 소리, 쉬는 때, 하려는 말, 이어질 골골
        private sealed class Mouth
        {
            public Mouth(VoiceMouth id)
            {
                Id = id;
            }

            public VoiceMouth Id { get; }
            public SoundHandle Voice { get; set; }
            public VoiceRank Rank { get; set; }
            public double RestUntil { get; set; }
            public VoiceLine Next { get; set; }
            public double NextTime { get; set; }
            public bool HasNext { get; set; }
            public SoundCue Tail { get; set; }
            public float TailVolume { get; set; }
            public double TailEnd { get; set; }
            public bool IsTailing { get; set; }
        }
    }
}
