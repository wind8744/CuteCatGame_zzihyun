namespace CatGames.CatPool.Play
{
    /// <summary>엔딩의 마디 (허브 §10.2). 당구대의 그림과 칠판의 글씨가 같은 때를 본다. 초.</summary>
    public static class EndingBeats
    {
        /// <summary>사장님의 손: 줄로 다가와 당기고, 난간에 얹혀 천을 내려다보고, 창턱의 초크를 집고, 다 쓰면 돌려놓고 나간다. 글씨의 때 사이에 든다.</summary>
        public const float Reach = 2f;
        public const float Grip = 2.6f;
        public const float LetGo = 3.3f;
        public const float Rest = 3.9f;
        public const float Rise = 4.6f;
        public const float Pick = 5.1f;
        public const float PutBack = 10.9f;
        public const float Gone = 11.6f;

        /// <summary>고양이 넷이 창으로 나간다.</summary>
        public const float Flee = 0.5f;
        public const float Fled = 2.6f;

        /// <summary>불이 켜진다. 천의 발자국이 그대로 있다.</summary>
        public const float Light = 3.1f;
        public const float Looked = 5.4f;

        /// <summary>첫 줄을 쓴다.</summary>
        public const float First = Looked;
        public const float FirstDone = 7.2f;

        /// <summary>둘째 줄을 쓴다.</summary>
        public const float Second = 8.6f;
        public const float SecondDone = 10.4f;

        /// <summary>아침 볕이 천을 가로지른다.</summary>
        public const float Sun = 10.8f;
        public const float SunDone = 14.6f;
        public const float End = 15.6f;
    }
}
