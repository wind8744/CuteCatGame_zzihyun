using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>
    /// 표준 상태 열 10개를 자세 그림과 트윈으로 그리는 표. 상태마다 한 줄이고, 줄의 자리가 상태의 번호다.
    /// 모든 고양이가 같은 표를 쓰고 그림만 다르다 (CatPoseSet). 패키지의 SO_CatMotion_Standard 는 CatMotionBuilder 가 만든다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_CatMotion_New", menuName = "CatGames/Cats/Cat Motion")]
    public sealed class CatMotion : ScriptableObject
    {
        [SerializeField] private CatStateMotion[] _states = new CatStateMotion[0];

        /// <summary>표의 줄 수. 맞는 표는 상태의 수와 같다.</summary>
        public int Count => _states == null ? 0 : _states.Length;

        /// <summary>상태의 수 (CatAnimState 의 값의 수).</summary>
        public static int StateCount => (int)CatAnimState.Hurt + 1;

        /// <summary>그 상태의 줄. IsValid 를 지난 표에서만 부른다. 할당이 없다.</summary>
        public CatStateMotion Get(CatAnimState state)
        {
            return _states[(int)state];
        }

        // 에디터의 빌더와 테스트만 쓴다 (AssemblyInfo). 런타임에 SO 를 고치지 않는다.
        internal void SetStates(CatStateMotion[] states)
        {
            _states = (CatStateMotion[])states.Clone();
        }

        /// <summary>상태마다 한 줄이고 줄의 자리가 상태의 번호이고, 길이·빠르기가 음수가 아니면 true. 아니면 error 에 까닭을 적는다.</summary>
        public bool IsValid(out string error)
        {
            if (Count != StateCount)
            {
                error = "줄 수가 상태의 수와 다르다: " + Count + " (상태 " + StateCount + ")";
                return false;
            }

            for (int i = 0; i < _states.Length; i++)
            {
                CatStateMotion motion = _states[i];
                if ((int)motion.State != i)
                {
                    error = i + " 번째 줄의 상태가 " + motion.State + " 다 (" + (CatAnimState)i + " 여야 한다)";
                    return false;
                }

                if (motion.HopHeight < 0f || motion.HopsPerSecond < 0f || motion.BreathsPerSecond < 0f
                    || motion.SwaysPerSecond < 0f || motion.ShakesPerSecond < 0f || motion.OnceSeconds < 0f)
                {
                    error = motion.State + " 의 높이·빠르기·길이에 음수가 있다";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }
}
