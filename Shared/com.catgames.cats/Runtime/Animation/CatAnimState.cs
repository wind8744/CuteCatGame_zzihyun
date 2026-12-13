namespace CatGames.Cats
{
    /// <summary>
    /// 표준 애니메이션 상태 열 (.claude/rules/art.md). 번호가 CatMotion 의 표의 자리이므로 순서를 바꾸지 않는다.
    /// 더할 수는 있어도 뺄 수는 없다. 더하면 끝에 붙이고 CatMotion 의 에셋을 다시 만든다.
    /// </summary>
    public enum CatAnimState
    {
        Idle,
        Walk,
        Run,
        Jump,
        Fall,
        Land,
        Happy,
        Sad,
        Sleep,
        Hurt,
    }
}
