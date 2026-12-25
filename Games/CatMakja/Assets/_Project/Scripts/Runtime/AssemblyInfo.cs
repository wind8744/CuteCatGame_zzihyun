using System.Runtime.CompilerServices;

// 빌더와 테스트가 그리는 순서(DrawOrder)와 그림 도우미(SpriteKit)를 그대로 쓴다. 게임 코드가 쓰는 API 는 아니다.
[assembly: InternalsVisibleTo("CatGames.CatMakja.Editor")]
[assembly: InternalsVisibleTo("CatGames.CatMakja.Tests.Editor")]
[assembly: InternalsVisibleTo("CatGames.CatMakja.Tests.PlayMode")]

// 개발용 자동 대전 (M2 S5a) 이 온라인 경기의 데이터 한 벌을 씬의 경기에서 읽는다 (MatchRunner.BuildOnlineConfig). 그 어셈블리는 배포 빌드에 없다.
[assembly: InternalsVisibleTo("CatGames.CatMakja.AutoDuel")]
