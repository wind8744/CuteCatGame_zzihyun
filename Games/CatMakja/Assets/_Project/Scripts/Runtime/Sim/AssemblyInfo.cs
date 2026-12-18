using System.Runtime.CompilerServices;

// 규칙 테스트가 고양이를 원하는 자리와 상태에 놓는다 (internal 세터). 게임 코드는 세계를 읽기만 한다.
[assembly: InternalsVisibleTo("CatGames.CatMakja.Tests.Sim")]

// 화면 테스트와 캡처가 고양이를 그 자리에 세워 소품의 순간을 만든다
[assembly: InternalsVisibleTo("CatGames.CatMakja.Tests.PlayMode")]
