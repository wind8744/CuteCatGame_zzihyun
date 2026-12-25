using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 다시 보기가 돌리는 것: 끝난 턴 하나를 처음부터 틱마다 되살리는 세계와 그 턴의 길이.
    /// 혼자 하는 경기는 적어 둔 모든 고양이의 입력을 세계에 넣고 (TapeReel), 온라인은 확정된 프레임의 손 입력을 넷 스텝에 넣는다 (NetReel).
    /// </summary>
    internal interface ITurnReel
    {
        /// <summary>되살리는 세계. 경기의 세계가 아니다.</summary>
        World World { get; }

        /// <summary>적힌 틱의 수.</summary>
        int Count { get; }

        /// <summary>그 틱을 돈다. 틱은 0 부터 차례로만 준다 (세계는 턴의 처음 모습에서 시작한다).</summary>
        void Step(int tick);

        /// <summary>그 틱을 돈 뒤에 그 고양이가 졸고 있었는가, 한눈을 팔고 있었는가.</summary>
        bool IsDozing(int tick, int cat);
        bool IsGazing(int tick, int cat);
    }
}
