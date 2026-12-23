namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 막힌 사람에게 주는 늦은 힌트 (M10f S4). 안내의 주인이 진전이 없는 시간과 빈 누름을 재어 낸다. 안내 판이 글을 줄에 넣고, 가리킴이 잠깐 다시 보인다.
    /// 일이 풀리면 IsGiven 이 false 로 한 번 더 온다: 아직 뜨지 못한 글을 거둔다 (이미 한 일을 뒤늦게 가르치지 않는다).
    /// </summary>
    public readonly struct GuideHint
    {
        public GuideHint(bool isGiven, string key)
        {
            IsGiven = isGiven;
            Key = key;
        }

        /// <summary>거두는 힌트.</summary>
        public static GuideHint Withdrawn => default;

        /// <summary>힌트를 주면 true, 거두면 false.</summary>
        public bool IsGiven { get; }

        /// <summary>한 줄의 글자 키. 할 말이 없는 목표면 null 이고 가리킴만 다시 보인다.</summary>
        public string Key { get; }
    }
}
