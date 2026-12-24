using UnityEngine;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Cats;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.Audio
{
    /// <summary>
    /// 고양이들의 입. 한 마리는 한 번에 한 소리만 낸다. 힘주는 소리와 놀란 소리는 잦아서, 다른 말을 하는 중이거나 쉬는 시간이면 내지 않는다.
    /// 날아가는 비명이나 하악은 하던 말을 끊고 나온다.
    /// </summary>
    internal sealed class CatTalk
    {
        // 하던 말을 끊을 때 뚝 소리가 나지 않을 만큼
        private const float CutSeconds = 0.03f;

        private readonly MatchRunner _match;
        private readonly MatchEar _ear;
        private readonly SoundPlayer _player;
        private readonly SoundHandle[] _mouths = new SoundHandle[World.MaxCats];
        private readonly float[] _restUntil = new float[World.MaxCats];

        public CatTalk(MatchRunner match, MatchEar ear, SoundPlayer player)
        {
            _match = match;
            _ear = ear;
            _player = player;
        }

        /// <summary>새 턴에는 자리마다 다른 고양이가 선다.</summary>
        public void Begin()
        {
            for (int i = 0; i < _restUntil.Length; i++) _restUntil[i] = 0f;
        }

        public void Say(int cat, CatVoiceId id)
        {
            CatVoice voice = _match.GetPersona(cat).Voice;
            bool isSmall = id == CatVoiceId.Effort || id == CatVoiceId.Startle;
            float now = Time.unscaledTime;
            if (isSmall && (now < _restUntil[cat] || _player.IsPlaying(_mouths[cat]))) return;
            SoundHandle said = _player.Play(voice.Get(id), _ear.OfCat(cat), 1f, _ear.Pan(_match.Director.World.GetCat(cat).X));
            if (!said.IsValid) return;
            _player.Stop(_mouths[cat], CutSeconds);
            _mouths[cat] = said;
            _restUntil[cat] = now + voice.RestSeconds;
        }
    }
}
