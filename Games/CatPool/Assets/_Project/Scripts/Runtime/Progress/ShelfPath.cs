using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Progress
{
    /// <summary>한 수의 목록에서 무엇이 열려 있고 다음이 무엇인가 (허브 §9). 따로 적지 않고 밤과 한 수에서 셈한다.</summary>
    public static class ShelfPath
    {
        /// <summary>그 묶음이 열리는 시각.</summary>
        public static int HourOf(OneShotShelfAsset shelf, int kind) => shelf.Problems[kind * OneShot.PerKind].Hour;

        /// <summary>밤이 그 수업의 시각에 닿았으면 열린다. 넘긴 밤에서도 첫 문제를 푼 묶음은 열려 있다.</summary>
        public static bool IsOpen(OneShotShelfAsset shelf, int kind, NightBook night, OneShotBook book)
        {
            return night.HasReached(HourOf(shelf, kind)) || book.MarkOf(kind * OneShot.PerKind + 1).IsSolved;
        }

        /// <summary>열린 것 가운데 그 번호 다음의 안 푼 문제. 끝까지 없으면 처음부터 찾고, 다 풀었으면 null 이다.</summary>
        public static OneShotAsset FindNext(OneShotShelfAsset shelf, int number, NightBook night, OneShotBook book)
        {
            for (int step = 1; step < OneShot.BookCount; step++)
            {
                int index = (number - 1 + step) % OneShot.BookCount;
                if (IsOpen(shelf, index / OneShot.PerKind, night, book) && !book.MarkOf(index + 1).IsSolved) return shelf.Problems[index];
            }

            return null;
        }
    }
}
