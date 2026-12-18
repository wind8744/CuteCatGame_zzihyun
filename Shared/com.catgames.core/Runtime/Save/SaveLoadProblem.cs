namespace CatGames.Core.Save
{
    /// <summary>
    /// 세이브를 읽을 때 생긴 일. 게임이 플레이어에게 한 줄로 알릴 때 쓴다 (원본 파일은 어느 경우에도 지우지 않는다).
    /// 번호가 클수록 먼저 알릴 일이다.
    /// </summary>
    public enum SaveLoadProblem
    {
        /// <summary>문제없이 읽었거나 세이브가 없다.</summary>
        None = 0,

        /// <summary>주 파일을 읽지 못해 바로 앞의 저장(백업)에서 이어진다.</summary>
        UsedBackup = 1,

        /// <summary>파일이나 섹션을 읽지 못해 그 부분은 처음 상태다.</summary>
        Damaged = 2,

        /// <summary>더 새 버전의 게임이 쓴 것이라 읽지 않았다.</summary>
        NewerVersion = 3,
    }
}
