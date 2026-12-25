using System;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 이 기기가 어떤 판을 내는가 (M2 검토 3.1, 7.3). 방에 들어올 때 방장의 것과 견준다: 다르면 같은 판이 나오지 않으니 받지 않는다.
    /// </summary>
    public readonly struct RoomIdentity
    {
        private const uint FnvStart = 2166136261u;
        private const uint FnvPrime = 16777619u;
        private const uint FusesBit = 1u;
        private const uint WidensBit = 2u;

        public RoomIdentity(uint simPrint, uint floatClass, int build)
        {
            SimPrint = simPrint;
            FloatClass = floatClass;
            Build = build;
        }

        /// <summary>시뮬 데이터의 지문: 수치, 코스, 성격, 수준, 느낌 값. 빌드가 같으면 같다.</summary>
        public uint SimPrint { get; }

        /// <summary>
        /// 결정성 부류의 열쇠: 이 기기에서 실제로 돌린 골든 판의 해시와 소수 계산의 탐침. 같은 빌드라도 기기의 종류가 다르면 다를 수 있다.
        /// </summary>
        public uint FloatClass { get; }

        /// <summary>빌드 번호. 판에는 닿지 않는다: 버전이 다를 때 어느 쪽이 업데이트할지 알리는 데만 쓴다.</summary>
        public int Build { get; }

        /// <summary>
        /// 이 기기에서 잰다. 골든 판 (코스마다 두 턴) 을 통째로 돌리므로 온라인에 들어설 때 한 번만 부른다. config 와 feel 은 온라인 경기가 쓸 것 그대로다.
        /// </summary>
        public static RoomIdentity Measure(SimConfig config, FeelTuning feel, int build)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (feel == null) throw new ArgumentNullException(nameof(feel));
            uint print = Fold(FnvStart, SimConfigText.Format(config));
            print = Fold(print, feel.HitStopShove);
            print = Fold(print, feel.HitStopChargeMin);
            print = Fold(print, feel.HitStopChargeMax);
            print = Fold(print, feel.HitStopCap);
            print = Fold(print, feel.HitStopRepeatWindow);
            print = Fold(print, feel.HitStopRepeatScale);
            print = Fold(print, feel.SlowScale);
            print = Fold(print, feel.SlowSeconds);
            print = Fold(print, feel.SlowPerTurn);
            print = Fold(print, feel.SlowRestSeconds);
            print = Fold(print, feel.SlowFinishRange);
            print = Fold(print, feel.SlowClockSeconds);
            print = Fold(print, feel.SlowRivalRange);
            print = Fold(print, feel.SlowBlockRange);

            uint kind = Fold(FnvStart, GoldenTrace.TotalOf(GoldenTrace.Run(config)));
            uint probe = (FloatProbe.FusesMultiplyAdd() ? FusesBit : 0u) | (FloatProbe.WidensIntermediates() ? WidensBit : 0u);
            kind = (kind ^ probe) * FnvPrime;
            return new RoomIdentity(print, kind, build);
        }

        private static uint Fold(uint hash, string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                hash = (hash ^ text[i]) * FnvPrime;
            }

            return hash;
        }

        private static uint Fold(uint hash, float value)
        {
            return Fold(hash, BitConverter.SingleToInt32Bits(value));
        }

        private static uint Fold(uint hash, int value)
        {
            return (hash ^ (uint)value) * FnvPrime;
        }
    }
}
