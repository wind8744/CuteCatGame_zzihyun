using UnityEngine;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>경기를 그리는 것. 세계를 읽기만 하고 고치지 않는다. 씬마다 하나를 꽂는다: 진짜 그림(PaintedMatchView)이나 도형(ProtoWorldView).</summary>
    public abstract class MatchView : MonoBehaviour
    {
        /// <summary>코스와 고양이를 만든다. 씬에 한 번만 부른다.</summary>
        public abstract void Build(MatchDirector director, MatchCast cast);

        /// <summary>새 턴이 차려졌다: 누가 달리고 누가 막는지 다시 맞춘다.</summary>
        public abstract void BeginTurn(MatchDirector director);

        /// <summary>그 틱의 사건 하나.</summary>
        public abstract void OnSimEvent(SimEvent e);

        /// <summary>한 프레임. deltaTime 은 화면의 시간이다 (히트스톱 중에도 흐른다). 할당하지 않는다.</summary>
        public abstract void Render(MatchDirector director, float deltaTime);
    }
}
