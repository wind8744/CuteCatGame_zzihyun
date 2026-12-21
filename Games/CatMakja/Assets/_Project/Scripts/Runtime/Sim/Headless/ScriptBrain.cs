using System;
using CatGames.CatMakja.Sim.Ai;

namespace CatGames.CatMakja.Sim.Headless
{
    /// <summary>
    /// 사람 자리의 대본 입력 (골든 트레이스). 틱 번호와 보이는 자리만으로 스틱을 기울이고, 밀치기를 톡 치거나 모으고, 소품 단추를 누른다.
    /// 사람이 보내는 모양 그대로다: 소품은 누른 틱 하나(ItemPress)이고 기억은 세계가 한다.
    /// </summary>
    public sealed class ScriptBrain : IBrain
    {
        private const int SwayTicks = 120;
        private const float HalfSway = SwayTicks / 2f;
        private const int TapEvery = 45;
        private const int ChargeEvery = 400;
        private const int ChargeFrom = 200;
        private const int ChargeTicks = 30;
        private const int ItemEvery = 150;
        private const int ItemAt = 75;
        private const uint PhaseSpread = 97u;
        private const float BlockerSway = 0.5f;
        private const float Tiny = 1e-4f;

        private int _cat;
        private int _tick;

        public void Reset(World world, int catIndex, uint seed)
        {
            _cat = catIndex;
            _tick = (int)(seed % PhaseSpread);
        }

        public void Visit<TV>(ref TV v) where TV : struct, IStateVisitor
        {
            _cat = v.Int(_cat);
            _tick = v.Int(_tick);
        }

        public SimInput Think(World world)
        {
            int t = _tick++;
            CatBody me = world.GetCat(_cat);

            // 깃발 고양이는 결승 쪽, 막는 고양이는 깃발 고양이 쪽으로 가며 옆으로 흔든다 (세모 물결이라 초월함수가 없다)
            int w = t % SwayTicks;
            float side = (w < HalfSway ? w : SwayTicks - w) / HalfSway * 2f - 1f;
            float x = side;
            float y = 1f;
            if (!me.IsRunner)
            {
                CatBody runner = world.Runner;
                float dx = runner.X - me.X;
                float dy = runner.Y - me.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                x = d > Tiny ? dx / d + side * BlockerSway : side;
                y = d > Tiny ? dy / d : -1f;
            }

            int c = t % ChargeEvery;
            return new SimInput
            {
                MoveX = x,
                MoveY = y,
                Shove = t % TapEvery == 0 || (c >= ChargeFrom && c < ChargeFrom + ChargeTicks),
                ItemPress = t % ItemEvery == ItemAt,
                AimAssist = true,
            };
        }
    }
}
