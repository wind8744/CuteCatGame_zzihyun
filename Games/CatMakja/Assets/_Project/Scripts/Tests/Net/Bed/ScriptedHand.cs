using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 씨앗으로 정해지는 손: 스틱을 잠깐씩 쥐고, 밀치기를 쥐었다 놓고, 소품 단추를 가끔 누른다. 갱신마다 그때의 값을 낸다.
    /// 깃발 고양이 자리는 앞으로 가는 쪽에 치우친다 (턴이 끝나야 한다).
    /// </summary>
    internal sealed class ScriptedHand
    {
        private const double PressGapMin = 0.4;
        private const double PressGapMax = 2.5;

        private readonly bool _isRunner;
        private FakeRandom _random;
        private double _stickUntil;
        private double _shoveUntil;
        private double _pressAt;
        private sbyte _x;
        private sbyte _y;
        private bool _isShoving;
        private bool _hasAimAssist;

        public ScriptedHand(uint seed, bool isRunner)
        {
            _random = new FakeRandom(seed);
            _isRunner = isRunner;
            _pressAt = _random.Range(0.5, PressGapMax);
            _hasAimAssist = _random.Chance(0.5);
        }

        /// <summary>누른 소품 단추의 수.</summary>
        public int Presses { get; private set; }

        /// <summary>단추를 누르지 않는다 (끝나기를 기다리는 시험).</summary>
        public bool IsQuiet { get; set; }

        public PackedInput Sample(double now)
        {
            if (now >= _stickUntil)
            {
                _stickUntil = now + _random.Range(0.05, 0.6);
                _x = (sbyte)(_random.Below(255) - 127);
                _y = (sbyte)(_isRunner ? 20 + _random.Below(108) : _random.Below(255) - 127);
                if (_random.Chance(0.15)) _y = 0;
            }

            if (now >= _shoveUntil)
            {
                _shoveUntil = now + _random.Range(0.03, 0.7);
                _isShoving = _random.Chance(0.4);
            }

            int bits = _isShoving ? 1 : 0;
            if (!IsQuiet && now >= _pressAt)
            {
                _pressAt = now + _random.Range(PressGapMin, PressGapMax);
                bits |= 2;
                Presses++;
            }

            if (_hasAimAssist) bits |= 4;
            return new PackedInput(_x, _y, (byte)bits);
        }
    }
}
