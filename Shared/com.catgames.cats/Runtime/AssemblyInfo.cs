using System.Runtime.CompilerServices;

// 표와 자세 모음의 값을 코드로 넣는 internal 설정자는 에디터의 빌더와 테스트만 쓴다. 런타임에는 SO 를 고치지 않는다.
[assembly: InternalsVisibleTo("CatGames.Cats.Editor")]
[assembly: InternalsVisibleTo("CatGames.Cats.Editor.Tests")]
[assembly: InternalsVisibleTo("CatGames.Cats.Tests")]
