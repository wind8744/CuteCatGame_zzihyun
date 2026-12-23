#if UNITY_EDITOR
using System;
using UnityEngine;
using CatGames.CatGolf.Play;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.PlayMode
{
    /// <summary>덮치기를 누르고 있는 동안 칠 방향을 고른다: 지금 놓으면 들어가는 방향 가운데 가장 넓은 묶음의 한가운데.</summary>
    internal sealed class HoleBot
    {
        private const int Directions = 72;

        private readonly BallTrack _track = new BallTrack();
        private readonly bool[] _isHoled = new bool[Directions];

        /// <summary>들어가는 방향이 이어진 폭 (도).</summary>
        public float Width { get; private set; }
        public float Degrees { get; private set; }

        /// <summary>한 타로 넣을 수 있는 톡의 방향(도)과 세기(u). Tools/HoleRunner 의 plans 가 찾은 길이다.</summary>
        public static (double Degrees, double Range) RouteOf(int number)
        {
            switch (number)
            {
                case 1: return (39.0, 8.8);
                case 2: return (140.0, 10.4);
                case 3: return (125.0, 9.3);
                case 4: return (78.0, 7.1);
                case 6: return (96.0, 10.4);
                case 11: return (48.0, 8.2);
                case 20: return (66.0, 10.8);
                case 22: return (46.0, 10.8);
                default: return (90.0, 10.4);
            }
        }

        public bool TryFind(HolePlay play)
        {
            Width = 0f;
            if (!play.Session.IsRolling || !play.Session.Stroke.IsAimingPounce) return false;
            for (int i = 0; i < Directions; i++)
            {
                PounceInput input = PounceInput.BatAtAngle(i * 2.0 * Math.PI / Directions);
                _isHoled[i] = play.Session.Stroke.TryPreviewPounce(input, _track) && _track.End == BallEnd.Holed;
            }

            const float Step = 360f / Directions;
            for (int start = 0; start < Directions; start++)
            {
                int length = 0;
                while (length < Directions && _isHoled[(start + length) % Directions]) length++;
                if (length * Step <= Width) continue;
                Width = length * Step;
                Degrees = (start + (length - 1) * 0.5f) * Step;
            }

            return Width > 0f;
        }
    }
}
#endif
