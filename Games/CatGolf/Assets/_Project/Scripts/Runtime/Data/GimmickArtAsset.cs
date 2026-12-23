using System;
using UnityEngine;

namespace CatGames.CatGolf.Data
{
    /// <summary>
    /// 코스마다의 배경과 장치의 그림 (`SO_GimmickArt_Main`). 그림 표에 있는 것만 빌더가 채운다: 빈 칸은 뷰가 도형으로 그리므로, 그림이 하나씩 들어와도 코드를 고치지 않는다.
    /// 이름은 빌더(GolfArtBuilder.FillGimmickArt)에 있다.
    /// </summary>
    public sealed class GimmickArtAsset : ScriptableObject
    {
        [Tooltip("Tiled pattern outside the room, one per course. Empty: the living room's.")]
        [SerializeField] private Sprite[] _backdrops = Array.Empty<Sprite>();
        [Tooltip("The box that the ball enters. Drawn upright.")]
        [SerializeField] private Sprite _boxIn;
        [Tooltip("The box that the ball leaves. Drawn upright.")]
        [SerializeField] private Sprite _boxOut;
        [Tooltip("Points up. Turned to where the ball leaves the box.")]
        [SerializeField] private Sprite _boxArrow;
        [Tooltip("A catnip patch of radius 0.5 u. Scaled to the patch.")]
        [SerializeField] private Sprite _catnip;
        [Tooltip("Points up. The marks on the floor where Nabi sends the ball.")]
        [SerializeField] private Sprite _nabiPrint;
        [Tooltip("A ring of radius 0.5 u. Scaled to where Nabi reaches.")]
        [SerializeField] private Sprite _nabiRing;
        [Tooltip("Under Nabi's feet.")]
        [SerializeField] private Sprite _nabiCushion;
        [SerializeField] private Sprite _kkamiPrint;
        [SerializeField] private Sprite _kkamiRing;
        [SerializeField] private Sprite _kkamiCushion;
        [SerializeField] private Sprite _waterDrop;
        [SerializeField] private Sprite _sandGrain;
        [SerializeField] private Sprite _catnipLeaf;

        public Sprite BoxIn => _boxIn;
        public Sprite BoxOut => _boxOut;
        public Sprite BoxArrow => _boxArrow;
        public Sprite Catnip => _catnip;
        public Sprite NabiPrint => _nabiPrint;
        public Sprite NabiRing => _nabiRing;
        public Sprite NabiCushion => _nabiCushion;
        public Sprite KkamiPrint => _kkamiPrint;
        public Sprite KkamiRing => _kkamiRing;
        public Sprite KkamiCushion => _kkamiCushion;
        public Sprite WaterDrop => _waterDrop;
        public Sprite SandGrain => _sandGrain;
        public Sprite CatnipLeaf => _catnipLeaf;

        /// <summary>그 코스의 배경 무늬. 아직 없으면 null 이다.</summary>
        public Sprite GetBackdrop(int course)
        {
            return course >= 0 && course < _backdrops.Length ? _backdrops[course] : null;
        }
    }
}
