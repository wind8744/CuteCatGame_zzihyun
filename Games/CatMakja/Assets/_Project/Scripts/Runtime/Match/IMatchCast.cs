using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 경기의 배역: 세계의 그 자리에 선 고양이가 누구인가 (모습, 목소리, 이름). 자리는 턴마다 바뀌므로 답도 턴마다 다르다.
    /// 그림과 소리와 중계가 자리 번호로 묻는다: 누가 주인공이고 누가 짝꿍인지는 알 필요가 없다.
    /// </summary>
    public interface IMatchCast
    {
        /// <summary>이 경기에 나오는 고양이의 수 (응원하는 고양이까지). 턴이 바뀌어도 같다.</summary>
        int Count { get; }

        /// <summary>이 경기에 나오는 고양이 하나. 차례는 경기 내내 같다. 중계가 이름이 든 글을 미리 만든다.</summary>
        PersonaAsset Get(int index);

        /// <summary>그 고양이 (Get 의 번호) 를 부를 거리: 사람이 모는가, 그렇다면 고른 털.</summary>
        CastName NameOf(int index);

        /// <summary>이번 턴에 세계의 그 번호를 맡은 고양이가 Get 의 몇째인가.</summary>
        int IndexOf(int cat);

        /// <summary>이번 턴에 세계의 그 번호를 맡은 고양이.</summary>
        PersonaAsset PersonaOf(int cat);

        /// <summary>이번 턴에 세계의 그 번호를 맡은 고양이의 그림. 사람의 고양이는 고른 털이라 PersonaOf 의 그림과 다를 수 있다.</summary>
        CatLookAsset LookOf(int cat);

        /// <summary>달리는 편의 남은 하나의 그림. 세계에는 없고 결승선 너머에서 응원한다.</summary>
        CatLookAsset CheerLook { get; }
    }
}
