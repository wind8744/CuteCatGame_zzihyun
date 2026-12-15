using System.Runtime.CompilerServices;

// 빌더와 테스트가 그리는 순서(DrawOrder)와 그림 도우미(SpriteKit)를 그대로 쓴다. 게임 코드가 쓰는 API 는 아니다.
[assembly: InternalsVisibleTo("CatGames.CatMakja.Editor")]
[assembly: InternalsVisibleTo("CatGames.CatMakja.Tests.Editor")]
[assembly: InternalsVisibleTo("CatGames.CatMakja.Tests.PlayMode")]
