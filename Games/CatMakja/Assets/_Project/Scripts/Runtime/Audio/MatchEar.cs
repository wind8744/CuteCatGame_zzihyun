using UnityEngine;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Audio
{
    /// <summary>판 위의 소리가 내 고양이에게 얼마나 크게, 어느 쪽에서 들리는가.</summary>
    internal sealed class MatchEar
    {
        private const float MaxPan = 0.5f;

        private readonly MatchRunner _match;
        private readonly AudioSetAsset _set;

        public MatchEar(MatchRunner match, AudioSetAsset set)
        {
            _match = match;
            _set = set;
        }

        public float Pan(float x)
        {
            return Mathf.Clamp(x * _set.PanPerUnit, -MaxPan, MaxPan);
        }

        /// <summary>누구의 것도 아닌 장치의 소리: 멀수록 작고, 아주 멀면 들리지 않는다.</summary>
        public float Near(float y)
        {
            float away = Mathf.Abs(y - _match.Director.World.GetCat(_match.Director.PlayerCat).Y);
            return Mathf.Clamp01(1f - away / _set.HazardHearing);
        }

        /// <summary>남들끼리의 일: 내 일보다 작고 멀수록 더 작지만, 어디선가 벌어지고 있다는 것은 들린다.</summary>
        public float Others(float y)
        {
            return Mathf.Lerp(_set.FarVolume, _set.OthersVolume, Near(y));
        }

        public float OfEvent(in SimEvent e)
        {
            // 상자 더미와 장치의 사건은 Target 이 고양이가 아니다: 번호가 같다고 내 일로 듣지 않는다
            int me = _match.Director.PlayerCat;
            return e.Actor == me || (e.HasCatTarget && e.Target == me) ? 1f : Others(e.Y);
        }

        public float OfCat(int cat)
        {
            return cat == _match.Director.PlayerCat ? 1f : Others(_match.Director.World.GetCat(cat).Y);
        }
    }
}
