using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 성장일과 작물의 일수로 그림 단계를 고르는 규칙을 고정한다.
    /// 에셋을 만들지 않고 순수 함수만 본다. 타일의 배선은 에셋 테스트가 본다.
    /// </summary>
    public sealed class CropDefinitionTests
    {
        // 물을 준 첫 밤(성장일 1)에 그림이 반드시 바뀐다: 다 자란 것이 아니면 새싹이다.
        // 일수가 2 인 작물은 Growing 을 거치지 않고, 일수가 1 이면 첫 밤에 바로 다 자란다.
        [TestCase(-1, 2, CropStage.Seed)]
        [TestCase(0, 2, CropStage.Seed)]
        [TestCase(1, 2, CropStage.Sprout)]
        [TestCase(2, 2, CropStage.Mature)]
        [TestCase(9, 2, CropStage.Mature)]
        [TestCase(1, 3, CropStage.Sprout)]
        [TestCase(2, 3, CropStage.Growing)]
        [TestCase(3, 3, CropStage.Mature)]
        [TestCase(1, 4, CropStage.Sprout)]
        [TestCase(2, 4, CropStage.Growing)]
        [TestCase(3, 4, CropStage.Growing)]
        [TestCase(4, 4, CropStage.Mature)]
        [TestCase(1, 1, CropStage.Mature)]
        public void GetStage_GrowthAndDaysToGrow_ReturnsStage(int growthDays, int daysToGrow, CropStage expected)
        {
            CropStage stage = CropDefinition.GetStage(growthDays, daysToGrow);

            Assert.AreEqual(expected, stage);
        }
    }
}
