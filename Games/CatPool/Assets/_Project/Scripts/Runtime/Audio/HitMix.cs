using System;

namespace CatGames.CatPool.Audio
{
    /// <summary>
    /// 한 프레임에 일어난 부딪힘을 모아 센 것 여섯만 남기고, 겹쳐도 찌그러지지 않게 크기를 나눈다 (허브 §15). 첫 샷에 공 아홉이 흩어질 때와 빨리 감기에서 뭉개지지 않는 까닭이다.
    /// 부딪힌 빠르기가 음색(셋), 크기, 높이를 정하고, 빨리 감기는 아무것도 바꾸지 않는다. 할당이 없다.
    /// </summary>
    public sealed class HitMix
    {
        /// <summary>한 프레임에 함께 나는 부딪힘의 한도.</summary>
        public const int MostPerFrame = 6;

        // 빠르기의 몫(가장 센 샷이 1)에서 음색이 바뀌는 자리
        private const float MidFrom = 0.12f;
        private const float HardFrom = 0.42f;

        // 이보다 작으면 틀지 않는다
        private const float LeastVolume = 0.02f;

        // 소리마다 파일의 꼭대기와, 함께 나는 것들의 꼭대기의 합의 한도. 소리 표의 음량 0.6 을 곱하면 0.75 라 곡이 얹혀도 1 을 넘지 않는다.
        private const float SoftPeak = 0.4f;
        private const float MidPeak = 0.72f;
        private const float HardPeak = 0.89f;
        private const float CushionPeak = 0.62f;
        private const float MostLoad = 1.25f;

        // 앞 프레임의 소리가 사라지는 빠르기 (초)
        private const float LoadFade = 0.02f;

        private readonly HitSound[] _hits = new HitSound[MostPerFrame];
        private float _load;

        /// <summary>이번 프레임에 틀 것의 수.</summary>
        public int Count { get; private set; }

        public ref readonly HitSound this[int index] => ref _hits[index];

        /// <summary>앞 프레임의 것을 비우고 그것이 차지하던 자리를 때만큼 돌려받는다.</summary>
        public void Begin(float seconds)
        {
            Count = 0;
            _load *= (float)Math.Exp(-seconds / LoadFade);
        }

        /// <summary>공이나 큐가 공을 때렸다. strength 는 가장 센 샷의 빠르기에 대한 몫이다.</summary>
        public void AddBall(float strength, float pan)
        {
            strength = Math.Min(1f, Math.Max(0f, strength));
            if (strength < MidFrom)
            {
                float share = strength / MidFrom;
                Add(PoolSoundId.BallSoft, Mix(0.1f, 0.8f, share), Mix(0.94f, 1.02f, share), pan, SoftPeak);
            }
            else if (strength < HardFrom)
            {
                float share = (strength - MidFrom) / (HardFrom - MidFrom);
                Add(PoolSoundId.BallMid, Mix(0.5f, 0.95f, share), Mix(0.96f, 1.03f, share), pan, MidPeak);
            }
            else
            {
                float share = (strength - HardFrom) / (1f - HardFrom);
                Add(PoolSoundId.BallHard, Mix(0.67f, 1f, share), Mix(0.97f, 1.04f, share), pan, HardPeak);
            }
        }

        public void AddCushion(float strength, float pan)
        {
            float share = (float)Math.Sqrt(Math.Min(1f, Math.Max(0f, strength)));
            Add(PoolSoundId.Cushion, share, Mix(0.95f, 1.05f, share), pan, CushionPeak);
        }

        /// <summary>모은 것의 크기를 정한다. 자리가 모자라면 모두 같은 몫으로 줄인다: 센 것과 여린 것의 차이는 남는다.</summary>
        public void Settle()
        {
            float wanted = 0f;
            for (int i = 0; i < Count; i++) wanted += _hits[i].Peak;
            float room = Math.Max(0f, MostLoad - _load);
            float scale = wanted > room ? room / wanted : 1f;
            for (int i = 0; i < Count; i++) _hits[i] = _hits[i].Scaled(scale);
            _load += wanted * scale;
        }

        // 센 차례로 넣고, 넘치면 가장 여린 것이 밀려난다
        private void Add(PoolSoundId id, float volume, float pitch, float pan, float peak)
        {
            if (volume < LeastVolume) return;
            var hit = new HitSound(id, volume, pitch, pan, volume * peak);
            int at = Count;
            while (at > 0 && _hits[at - 1].Peak < hit.Peak) at--;
            if (at >= MostPerFrame) return;
            Count = Math.Min(MostPerFrame, Count + 1);
            for (int i = Count - 1; i > at; i--) _hits[i] = _hits[i - 1];
            _hits[at] = hit;
        }

        private static float Mix(float from, float to, float share) => from + (to - from) * share;
    }
}
