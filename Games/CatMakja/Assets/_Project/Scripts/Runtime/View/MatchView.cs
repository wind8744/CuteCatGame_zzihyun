using UnityEngine;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.View
{
    /// <summary>경기를 그리는 것. 세계를 읽기만 하고 고치지 않는다. 씬마다 하나를 꽂는다: 진짜 그림(PaintedMatchView)이나 도형(ProtoWorldView).</summary>
    public abstract class MatchView : MonoBehaviour
    {
        /// <summary>자리마다 누구의 그림인가. 연습은 장면마다 바꾸고, 다음 BeginTurn 부터 보인다.</summary>
        public IMatchCast Cast { get; set; }

        /// <summary>흔들림 줄이기를 쓰는가 (기기 설정). 되풀이해 번쩍이는 것과 크게 움직이는 것을 줄인다.</summary>
        public virtual bool IsCalm { get; set; }

        /// <summary>그 맵을 그릴 준비를 한다. Build 보다 먼저 부르고, 할 수 없으면 false 다.</summary>
        public virtual bool Prepare(MapKind map)
        {
            return true;
        }

        /// <summary>코스와 고양이를 만든다. 코스가 바뀔 때마다 부른다.</summary>
        public abstract void Build(IMatchScene scene, IMatchCast cast);

        /// <summary>새 턴이 차려졌다: 누가 달리고 누가 막는지 다시 맞춘다.</summary>
        public abstract void BeginTurn(IMatchScene scene);

        /// <summary>걸어갈 자리를 바닥에 표시한다 (연습). isShown 이 거짓이면 지운다.</summary>
        public virtual void MarkGoal(bool isShown, Vector2 point)
        {
        }

        /// <summary>그 틱의 사건 하나.</summary>
        public abstract void OnSimEvent(SimEvent e);

        /// <summary>다시 보기가 시작하거나 끝나 그리는 세계가 바뀌었다. 같은 턴이라 고양이와 코스는 그대로다.</summary>
        public virtual void SwitchScene(IMatchScene scene)
        {
        }

        /// <summary>한 프레임. deltaTime 은 화면의 시간이다 (히트스톱 중에도 흐른다). 할당하지 않는다.</summary>
        public abstract void Render(IMatchScene scene, float deltaTime);
    }
}
