using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 연습 장면 하나를 지켜보고 해냈는지 정한다. 세계를 읽기만 한다.
    /// 장면마다 맞는 일을 했을 때만 해낸 것이고, 안 하고 지나가 버리면 처음부터 다시 한다.
    /// </summary>
    public sealed class PracticeCoach
    {
        private PracticeGoal _goal;
        private float _goalY;
        private bool _hasDeed;

        /// <summary>해냈는가.</summary>
        public bool IsDone { get; private set; }

        /// <summary>안 하고 지나갔는가. 장면을 다시 차려야 한다.</summary>
        public bool IsMissed { get; private set; }

        /// <summary>막는 장면에서 깃발 고양이의 털이 선 적이 있는가.</summary>
        public bool IsArmored { get; private set; }

        /// <summary>막는 장면에서 깃발 고양이를 한 번이라도 밀쳤는가. 세 번을 채우지 못해도 막는 법은 해 본 것이다.</summary>
        public bool HasBlocked { get; private set; }

        public void Begin(PracticeGoal goal, float goalY)
        {
            _goal = goal;
            _goalY = goalY;
            _hasDeed = false;
            IsDone = false;
            IsMissed = false;
            IsArmored = false;
            HasBlocked = false;
        }

        public void OnSimEvent(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.BoxCollapse:
                    _hasDeed |= _goal == PracticeGoal.Break;
                    break;
                case SimEventType.Hit:
                    bool isMine = e.Actor == World.RunnerIndex;
                    _hasDeed |= isMine && _goal == PracticeGoal.Pass;
                    _hasDeed |= isMine && _goal == PracticeGoal.Charge && (e.Flags & SimEvent.FlagCharged) != 0;
                    HasBlocked |= _goal == PracticeGoal.Block && !isMine && e.Target == World.RunnerIndex;
                    break;
                case SimEventType.ArmorOn:
                    _hasDeed |= _goal == PracticeGoal.Block;
                    IsArmored |= _goal == PracticeGoal.Block;
                    break;
            }
        }

        /// <summary>
        /// 지금 밀치면 깃발 고양이를 막을 수 있는가 (거리는 보지 않는다). 나가떨어졌거나 숨을 고르는 중이면 앞발이 나가지 않고,
        /// 이미 지나간 고양이는 밀쳐도 골 쪽으로 보내 줄 뿐이다.
        /// </summary>
        public static bool CanBlock(CatBody me, CatBody runner)
        {
            if (me == null) throw new ArgumentNullException(nameof(me));
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            bool isShoving = me.State == CatState.Windup || me.State == CatState.Charge || me.State == CatState.Lunge;
            bool isReady = me.State == CatState.Free && me.Cooldown <= 0f;
            return (isReady || isShoving) && runner.Y < me.Y;
        }

        /// <summary>한 프레임. 할당이 없다.</summary>
        public void Observe(World world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (IsDone || IsMissed) return;
            bool isThere = world.Runner.Y >= _goalY;
            switch (_goal)
            {
                case PracticeGoal.Move:
                    IsDone = isThere;
                    break;
                case PracticeGoal.Break:
                case PracticeGoal.Charge:
                    IsDone = _hasDeed;
                    IsMissed = !_hasDeed && isThere;
                    break;
                default:
                    // 밀친 뒤에 지나가야(막은 뒤에 뚫려야) 끝난다
                    IsDone = _hasDeed && isThere;
                    IsMissed = !_hasDeed && isThere;
                    break;
            }
        }
    }
}
