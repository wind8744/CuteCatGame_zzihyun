using UnityEngine;
using CatGames.CatMakja.Audio;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.Cats;

namespace CatGames.CatMakja.Data
{
    /// <summary>
    /// 고양이 하나의 성격: 체급과 판단 수치 (허브 §10.2). 에셋 `SO_Persona_<이름>`.
    /// `SO_Persona_Human` 은 사람 흉내 두뇌다 (헤드리스 보고가 사람 자리에 앉힌다).
    /// </summary>
    [CreateAssetMenu(menuName = "CatMakja/Persona", fileName = "SO_Persona_New")]
    public sealed class PersonaAsset : ScriptableObject
    {
        [SerializeField] private string _personaName;
        [SerializeField] private CatClassAsset _catClass;

        // 그림과 목소리. 시뮬레이션은 모른다 (ToSim 에 넣지 않는다). 사람 흉내 두뇌는 화면에 나오지 않아 비어 있다.
        [SerializeField] private CatLookAsset _look;
        [SerializeField] private CatVoice _voice;

        // 판단
        [SerializeField] private float _react;
        [SerializeField] private float _predict;
        [SerializeField] private float _aimSigma;
        [SerializeField] private float _eager = 1f;
        [SerializeField] private float _juke;
        [SerializeField] private float _strike;
        [SerializeField] private float _mistake;
        [SerializeField] private float _patience;
        [SerializeField] private float _chargeLike;
        [SerializeField] private float _followLike;
        [SerializeField] private float _retreatLike;

        // 막는 대형
        [SerializeField] private bool _plug;
        [SerializeField] private Formation _formation;
        [SerializeField] private Formation _formationWithHuman;

        // 소품과 버릇, 실수 주머니의 가중치
        [SerializeField] private ItemKind _item;
        [SerializeField] private float _itemLike;
        [SerializeField] private float _yarnReturn;
        [SerializeField] private float _yarnChase;
        [SerializeField] private float _vacuumShy;
        [SerializeField] private float _bootShy;
        [SerializeField] private float _wetShy;
        [SerializeField] private float _stallGaze;
        [SerializeField] private float _dozeRange;
        [SerializeField] private float _lateWeight;
        [SerializeField] private float _whiffWeight;
        [SerializeField] private float _fooledWeight;
        [SerializeField] private float _ownItemWeight;
        [SerializeField] private float _ownGoalWeight;
        [SerializeField] private float _habitWeight;

        [SerializeField] private bool _isHuman;

        /// <summary>코드 이름 (`Docs/cat-roster.md`).</summary>
        public string PersonaName => _personaName;

        /// <summary>이 고양이의 그림.</summary>
        public CatLookAsset Look => _look;

        /// <summary>이 고양이의 목소리.</summary>
        public CatVoice Voice => _voice;

        /// <summary>즐겨 가져오는 소품.</summary>
        public ItemKind Item => _item;

        /// <summary>시뮬레이션에 넘길 복사본.</summary>
        public AiPersona ToSim()
        {
            return new AiPersona
            {
                Name = _personaName,
                Spec = _catClass.ToSim(),
                React = _react,
                Predict = _predict,
                AimSigma = _aimSigma,
                Eager = _eager,
                Juke = _juke,
                Strike = _strike,
                Mistake = _mistake,
                Plug = _plug,
                Patience = _patience,
                Formation = _formation,
                FormationWithHuman = _formationWithHuman,
                ChargeLike = _chargeLike,
                FollowLike = _followLike,
                RetreatLike = _retreatLike,
                Item = _item,
                ItemLike = _itemLike,
                YarnReturn = _yarnReturn,
                YarnChase = _yarnChase,
                VacuumShy = _vacuumShy,
                BootShy = _bootShy,
                WetShy = _wetShy,
                StallGaze = _stallGaze,
                DozeRange = _dozeRange,
                LateWeight = _lateWeight,
                WhiffWeight = _whiffWeight,
                FooledWeight = _fooledWeight,
                OwnItemWeight = _ownItemWeight,
                OwnGoalWeight = _ownGoalWeight,
                HabitWeight = _habitWeight,
                IsHuman = _isHuman,
            };
        }
    }
}
