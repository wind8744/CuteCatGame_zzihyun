namespace CatGames.CatPool.Play
{
    /// <summary>
    /// 처음 한 번만 하는 말을 이미 했는가. 앱이 떠 있는 동안만 기억한다. S5a 가 이 상태를 저장 섹션으로 만든다: 부르는 쪽은 바뀌지 않는다.
    /// </summary>
    public sealed class FirstTips
    {
        private int _told;

        public bool IsTold(FirstTip tip) => (_told & (1 << (int)tip)) != 0;

        public void Tell(FirstTip tip)
        {
            _told |= 1 << (int)tip;
        }
    }
}
