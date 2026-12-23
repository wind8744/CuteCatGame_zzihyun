using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 한 홀에서 정해진 입력을 치고 모든 틱의 상태를 모은 지문. Unity 와 .NET 에서 같은 수가 나와야
    /// 바깥 실행기의 검증을 게임의 것으로 믿을 수 있다.
    /// </summary>
    public static class Fingerprint
    {
        private const int Shots = 48;
        private const int DirectionStride = 1367;
        private const int WeakestStep = 1500;
        private const int RangeStride = 200;

        /// <summary>티에서 방향과 세기를 바꿔 가며 48번 치고, 덮칠 수 있게 되고 조금 뒤에 컵 쪽으로 치거나 잡는다.</summary>
        public static ulong Of(Field field, WalkMap map)
        {
            var hash = new StateHash();
            var session = new HoleSession(field, map);
            for (int i = 0; i < Shots; i++)
            {
                session.Restart();
                session.Tap(new ShotInput((ushort)(i * DirectionStride), (ushort)(WeakestStep + i * RangeStride)));
                int wait = i % 8;
                while (session.Tick())
                {
                    if (!session.IsRolling || !session.Stroke.CanPounce || wait-- > 0) continue;
                    ref readonly BallState ball = ref session.Stroke.Ball;
                    session.TryPounce(i % 5 == 0 ? PounceInput.Catch : PounceInput.BatToward(field.Hole.CupX - ball.X, field.Hole.CupY - ball.Y));
                }

                hash.Add((long)session.Hash);
                hash.Add(session.Stroke.LastTick);
            }

            return hash.Value;
        }
    }
}
