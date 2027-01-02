using UnityEngine;
using CatGames.CatPool.Data;
using CatGames.CatPool.Play;
using CatGames.CatPool.Progress;

namespace CatGames.CatPool.View
{
    /// <summary>
    /// 고른 꾸미기와 흔들림 줄이기가 그림에서 무엇이 되는지 (허브 §10.3, §16). 판, 한 수, 첫 장면, 엔딩이 모두 이것 하나로 그린다: 한 군데에서만 바뀌는 일이 없다.
    /// 편의 표시 (주황 점과 파란 세모) 는 꾸미기와 상관없이 그대로다.
    /// </summary>
    internal sealed class TableStyle
    {
        private readonly CatLooksAsset _cats;
        private readonly WornLooks _worn;

        /// <param name="isCalm">흔들림 줄이기: 화면 흔들림, 초크 가루, 하늘의 비가 없다.</param>
        public TableStyle(TableArtAsset art, CatLooksAsset cats, WornLooks worn, bool isCalm)
        {
            Art = art;
            _cats = cats;
            _worn = worn;
            IsCalm = isCalm;
        }

        public TableArtAsset Art { get; }
        public bool IsCalm { get; }

        /// <summary>고른 털의 나.</summary>
        public CatLooksAsset.Look Mine => _cats.Mine(_worn.Fur);
        public Sprite Table => Art.Table(_worn.Cloth);

        /// <summary>고른 천. 옆 당구대는 제 그림 묶음에서 이 천의 것을 쓴다.</summary>
        public ClothChoice Cloth => _worn.Cloth;
        public Sprite MouseHole => Art.MouseHole(_worn.Cloth);

        /// <summary>창턱에 놓인 내 초크.</summary>
        public Sprite Chalk => Art.Chalk(_worn.Chalk);

        /// <summary>그 고양이의 모습. 창 속 고양이는 내 털을 따라온다.</summary>
        public CatLooksAsset.Look Find(string cat) => _cats.Find(cat, _worn.Fur);

        public Sprite Sky(NightSky sky) => Art.Sky(sky, IsCalm);
        public Sprite Moon(NightSky sky) => Art.Moon(sky);

        /// <summary>그 편의 초크: 발자국과 가루. 상대는 흰 초크를 쓰고, 내가 흰 초크를 골랐으면 파란 것을 쓴다. 그래서 두 편의 색이 늘 다르다.</summary>
        public Color ChalkOf(int side)
        {
            if (side == MatchPlay.Me) return PoolPalette.ChalkOf(_worn.Chalk);
            return PoolPalette.ChalkOf(_worn.Chalk == ChalkChoice.White ? ChalkChoice.Blue : ChalkChoice.White);
        }
    }
}
