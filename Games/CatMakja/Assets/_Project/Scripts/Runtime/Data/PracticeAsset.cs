using System;
using UnityEngine;

namespace CatGames.CatMakja.Data
{
    /// <summary>연습 한 벌: 골목과 다섯 장면 (허브 §11.1). 에셋 `SO_Practice_Main` 은 빌더가 만든다.</summary>
    public sealed class PracticeAsset : ScriptableObject
    {
        [SerializeField] private CourseAsset _course;
        [SerializeField] private AiLevelAsset _level;
        [SerializeField] private PersonaAsset _partner;
        [SerializeField] private PersonaAsset _runner;
        [SerializeField] private PersonaAsset _mate;
        [SerializeField] private PracticeScene[] _scenes = Array.Empty<PracticeScene>();

        [Header("Feel")]
        // 해낸 것을 보고 다음 장면으로 넘어가기까지
        [SerializeField] private float _praiseSeconds = 1f;

        // 이만큼 되풀이해도 안 되면 그냥 넘어간다: 연습에서 막히지 않는다
        [SerializeField] private int _triesBeforePass = 3;

        // 못 하고 넘어갈 때 그 말을 읽는 시간
        [SerializeField] private float _passSeconds = 1.8f;

        // 깃발 고양이가 이만큼 가까이 오면 "지금" 이라고 짚어 준다 (m). 앞발이 닿는 거리에 손이 따라오는 동안 다가오는 거리를 더한 것이다.
        [SerializeField] private float _cueDistance = 3.6f;

        public CourseAsset Course => _course;
        public AiLevelAsset Level => _level;

        /// <summary>막는 장면에서 달려오는 고양이.</summary>
        public PersonaAsset Runner => _runner;
        public PersonaAsset Partner => _partner;
        public PersonaAsset Mate => _mate;
        public int SceneCount => _scenes.Length;
        public float PraiseSeconds => _praiseSeconds;
        public int TriesBeforePass => _triesBeforePass;
        public float PassSeconds => _passSeconds;
        public float CueDistance => _cueDistance;

        public PracticeScene GetScene(int index)
        {
            return _scenes[index];
        }
    }
}
