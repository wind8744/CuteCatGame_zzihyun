using UnityEngine;
using CatGames.Cats;

namespace CatGames.CatGolf.Data
{
    /// <summary>내 고양이의 털 하나에 딸린 그림 (`SO_HeroLook_Fur`): 자세, 발자국, 아래에서 내민 앞발. 빌더가 채운다. 쓰는 털 하나만 씬이 가리킨다.</summary>
    public sealed class HeroLookAsset : ScriptableObject
    {
        [SerializeField] private CatPoseSet _poses;
        [SerializeField] private CatRunBackSet _runBack;
        [SerializeField] private CatActionSet _actions;
        [SerializeField] private Sprite _pawPrint;
        [SerializeField] private Sprite _armReady;
        [SerializeField] private Sprite _armUsed;

        public CatPoseSet Poses => _poses;
        public CatRunBackSet RunBack => _runBack;
        public CatActionSet Actions => _actions;

        /// <summary>바닥의 발자국. 위가 가는 쪽이다.</summary>
        public Sprite PawPrint => _pawPrint;

        /// <summary>덮치기가 남았다.</summary>
        public Sprite ArmReady => _armReady;

        /// <summary>덮치기를 썼다.</summary>
        public Sprite ArmUsed => _armUsed;
    }
}
