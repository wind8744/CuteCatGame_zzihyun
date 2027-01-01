using System;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 연습 하나를 가르친 대로, 그리고 배우기 전처럼 많이 쳐 본다 (M2 §5.8, §8 S1). 세기는 그 연습의 폭에서 아무렇게나, 당점은 가르친 쪽으로 반 넘게 아무렇게나다.
    /// 손은 떨지 않는다: 잠근 겨눔은 그대로 나간다.
    /// </summary>
    internal sealed class CaromLessonCheck
    {
        private const ulong Seed = 77;
        private const ulong TaughtStream = 1;
        private const ulong UntaughtStream = 2;
        private const double LeastTip = 0.5;
        private const int OtherTips = 4;

        private readonly CaromLesson _lesson;
        private readonly CaromMatch _match;

        public CaromLessonCheck(CaromData data, string name)
        {
            _lesson = data.Lesson(name);
            _match = new CaromMatch(_lesson.ToSetup(data.Tuning, data.Table));
        }

        /// <summary>가르친 대로 쳐서 되는 비율 (%).</summary>
        public double Taught(int shots)
        {
            PoolRandom random = PoolRandom.Of(Seed, TaughtStream);
            CaromShot answer = _lesson.Answer;
            int made = 0;
            for (int i = 0; i < shots; i++)
            {
                double tip = LeastTip + (1.0 - LeastTip) * random.Next();
                if (Makes(CaromShot.Toward(answer.DirectionX, answer.DirectionY, Power(ref random), answer.TipX * tip, answer.TipY * tip), _lesson.AnswerSeat)) made++;
            }

            return 100.0 * made / shots;
        }

        /// <summary>
        /// 배우는 것만 모르고 쳐서 되는 비율 (%). 겨눔이면 아무 쪽으로나, 세기면 가르친 것보다 약하게, 당점이면 한가운데와 다른 세 쪽, 자리면 다른 자리들이다.
        /// </summary>
        public double Untaught(int shots)
        {
            PoolRandom random = PoolRandom.Of(Seed, UntaughtStream);
            CaromShot answer = _lesson.Answer;
            int made = 0;
            for (int i = 0; i < shots; i++)
            {
                double x = answer.DirectionX;
                double y = answer.DirectionY;
                double tipX = answer.TipX;
                double tipY = answer.TipY;
                double power = Power(ref random);
                int seat = _lesson.AnswerSeat;
                if (Teaches(CaromControl.Aim))
                {
                    do
                    {
                        x = random.NextSigned();
                        y = random.NextSigned();
                    }
                    while (x * x + y * y > 1.0 || x * x + y * y < 1e-6);
                }
                else if (Teaches(CaromControl.Power))
                {
                    power = answer.Power * random.Next();
                    if (power <= 0.0) power = answer.Power * LeastTip;
                }
                else if (Teaches(CaromControl.Tip)) TurnTip(i % OtherTips, ref tipX, ref tipY);
                else
                {
                    seat = i % (_match.Setup.Table.SeatCount - 1);
                    if (seat >= _lesson.AnswerSeat) seat++;
                }

                if (Makes(CaromShot.Toward(x, y, power, tipX, tipY), seat)) made++;
            }

            return 100.0 * made / shots;
        }

        /// <summary>되는 겨눔의 폭 (도): 반 도마다 가운데를 쳐서 열에 아홉 넘게 되는 것.</summary>
        public double WidthOfAim(int shotsPerAim)
        {
            const int Aims = 720;
            int wide = 0;
            PoolRandom random = PoolRandom.Of(Seed, TaughtStream);
            for (int i = 0; i < Aims; i++)
            {
                double angle = i * 2.0 * Math.PI / Aims;
                int made = 0;
                for (int k = 0; k < shotsPerAim; k++)
                {
                    if (Makes(CaromShot.Toward(Math.Cos(angle), Math.Sin(angle), Power(ref random)), _lesson.AnswerSeat)) made++;
                }

                if (made * 10 > shotsPerAim * 9) wide++;
            }

            return wide * 360.0 / Aims;
        }

        /// <summary>처음 놓인 그대로 세기만 주어도 되는 비율 (%).</summary>
        public double Untouched(int shots)
        {
            PoolRandom random = PoolRandom.Of(Seed, UntaughtStream);
            int made = 0;
            for (int i = 0; i < shots; i++)
            {
                double power = Teaches(CaromControl.Power) && !Teaches(CaromControl.Aim) ? _lesson.Answer.Power * (1.0 - random.Next()) : Power(ref random);
                if (Makes(CaromShot.Toward(_lesson.Start.DirectionX, _lesson.Start.DirectionY, power), _lesson.Seat)) made++;
            }

            return 100.0 * made / shots;
        }

        private bool Teaches(CaromControl control) => (_lesson.Controls & control) != 0;

        private double Power(ref PoolRandom random) => _lesson.Answer.Power + (_lesson.MostPower - _lesson.Answer.Power) * random.Next();

        // 가르친 당점을 90도씩 돌린 세 쪽과 한가운데
        private static void TurnTip(int which, ref double x, ref double y)
        {
            if (which == 0)
            {
                x = 0.0;
                y = 0.0;
                return;
            }

            for (; which > 0; which--)
            {
                double turned = -y;
                y = x;
                x = turned;
            }
        }

        private bool Makes(in CaromShot shot, int seat)
        {
            _match.Lay(_lesson);
            if (seat != _lesson.Seat && !_match.Sit(seat)) throw new InvalidOperationException("연습에서 앉을 수 없는 자리다: " + seat);
            _match.Shoot(shot);
            return _match.LastShot.IsPoint;
        }
    }
}
