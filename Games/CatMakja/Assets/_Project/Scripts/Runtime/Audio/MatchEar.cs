using UnityEngine;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Audio
{
    /// <summary>판 위의 소리가 내 고양이에게 얼마나 크게, 어느 쪽에서 들리는가. 내가 판에 없는 턴에는 화면이 따라가는 고양이의 자리에서 듣고, 어느 것도 내 일이 아니다.</summary>
    internal sealed class MatchEar
    {
        private const float MaxPan = 0.5f;

        private readonly MatchFeed _match;
        private readonly AudioSetAsset _set;

        public MatchEar(MatchFeed match, AudioSetAsset set)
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
            IMatchState state = _match.State;
            float away = Mathf.Abs(y - state.World.GetCat(state.FocusCat).Y);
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
            int me = _match.State.PlayerCat;
            return e.Actor == me || (e.HasCatTarget && e.Target == me) ? 1f : Others(e.Y);
        }

        public float OfCat(int cat)
        {
            return cat == _match.State.PlayerCat ? 1f : Others(_match.State.World.GetCat(cat).Y);
        }
    }
}
