using System.Runtime.CompilerServices;

// AI 상대가 본게임에 나오므로 플레이어에도 들어가는 어셈블리다. 규칙(Sim)만 알고 엔진은 모른다.
[assembly: InternalsVisibleTo("CatGames.CatPool.Editor")]
[assembly: InternalsVisibleTo("CatGames.CatPool.Tests.Sim")]
