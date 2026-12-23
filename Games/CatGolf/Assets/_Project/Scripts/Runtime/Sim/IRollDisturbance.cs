namespace CatGames.CatGolf.Sim
{
    /// <summary>구르는 공을 흔드는 것. 봇이 "튕긴 뒤를 잘못 어림하는 사람" 을 흉내 낼 때만 쓴다. 게임에는 무작위가 없다.</summary>
    public interface IRollDisturbance
    {
        /// <summary>한 틱을 굴린 뒤에 부른다. bouncesBefore 는 그 틱 앞의 튕긴 수다.</summary>
        void AfterTick(int bouncesBefore, ref BallState ball);
    }
}
