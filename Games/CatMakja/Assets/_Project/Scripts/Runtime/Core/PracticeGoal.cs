namespace CatGames.CatMakja.Core
{
    /// <summary>연습의 다섯 장면 (허브 §11.1). 장면의 차례와 같다. 번호가 연습 화면의 글의 자리다.</summary>
    public enum PracticeGoal
    {
        /// <summary>표시까지 걸어간다.</summary>
        Move,

        /// <summary>틈에서 조는 고양이를 밀치고 지나간다.</summary>
        Pass,

        /// <summary>모아 쳐서 맞힌다.</summary>
        Charge,

        /// <summary>길을 막은 상자 더미를 모아 치기로 무너뜨린다.</summary>
        Break,

        /// <summary>틈을 막는다. 깃발 고양이가 근성으로 뚫는 것까지 본다.</summary>
        Block,
    }
}
