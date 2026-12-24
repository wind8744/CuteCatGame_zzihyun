using System;

namespace CatGames.Net.TestSupport
{
    /// <summary>
    /// 가짜 기기의 시계와 갱신 일정 (M2 검토 1.2). 기기마다 자기 단조 시계가 있고 (가상 시각 + 제멋대로인 차), 렌더 주기와 멎음이 다르다.
    /// 시험은 NextUpdate 가 가장 이른 기기를 골라 가상 시계를 그리로 옮기고, 그 기기를 Local 시각으로 한 번 갱신한 뒤 Advance 를 부른다.
    /// </summary>
    public sealed class FakeDeviceClock
    {
        private FakeRandom _random;
        private FakeDeviceProfile _profile;

        public FakeDeviceClock(uint seed, FakeDeviceProfile profile)
        {
            if (profile.Hz <= 0.0) throw new ArgumentOutOfRangeException(nameof(profile), "렌더 주기는 양수다");
            _random = new FakeRandom(seed);
            _profile = profile;

            // 기기의 단조 시계는 켠 뒤의 시간이라 서로 상관이 없다
            Offset = _random.Range(100.0, 90000.0);
            NextUpdate = profile.StartSkew;
        }

        /// <summary>기기의 시계 − 가상 시각 (초).</summary>
        public double Offset { get; private set; }

        /// <summary>다음 갱신의 가상 시각.</summary>
        public double NextUpdate { get; private set; }

        /// <summary>지금까지의 멎음과 자리 비움의 수.</summary>
        public int Hiccups { get; private set; }
        public int Aways { get; private set; }

        /// <summary>그 가상 시각에 이 기기의 시계가 가리키는 값.</summary>
        public double Local(double virtualNow)
        {
            return virtualNow + Offset;
        }

        /// <summary>사정을 바꾼다 (어지럽힌 뒤 고르게 돌려 수렴을 잴 때).</summary>
        public void SetProfile(FakeDeviceProfile profile)
        {
            if (profile.Hz <= 0.0) throw new ArgumentOutOfRangeException(nameof(profile), "렌더 주기는 양수다");
            _profile = profile;
        }

        /// <summary>갱신 하나를 마쳤다. 다음 갱신의 시각을 정한다.</summary>
        public void Advance()
        {
            double period = 1.0 / _profile.Hz;
            if (_profile.PeriodJitter > 0.0) period *= 1.0 + _random.Range(-_profile.PeriodJitter, _profile.PeriodJitter);
            NextUpdate += period;
            if (_random.Chance(_profile.HiccupChance))
            {
                Hiccups++;
                NextUpdate += _random.Range(_profile.HiccupMin, _profile.HiccupMax);
            }

            if (_random.Chance(_profile.AwayChance))
            {
                Aways++;
                NextUpdate += _random.Range(_profile.AwayMin, _profile.AwayMax);
            }
        }

        /// <summary>다음 갱신을 그만큼 미룬다 (정한 때의 멎음).</summary>
        public void Freeze(double seconds)
        {
            if (seconds > 0.0) NextUpdate += seconds;
        }

        /// <summary>
        /// 기기가 그만큼 잠들었는데 시계도 함께 섰다 (잠든 동안 가지 않는 단조 시계). 다음 갱신은 그만큼 늦지만 기기의 시계로는 시간이 흐르지 않았다:
        /// 깨어난 기기는 자기가 잔 줄 모르고, 남들과의 시계 차가 그만큼 달라져 있다.
        /// </summary>
        public void Sleep(double seconds)
        {
            if (seconds <= 0.0) return;
            NextUpdate += seconds;
            Offset -= seconds;
        }
    }
}
