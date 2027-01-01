using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>규칙과 봇이 엔진을 모른다: 화면 없이, 여러 스레드에서, Unity 밖에서도 돌 수 있다.</summary>
    public sealed class AssemblyTests
    {
        private const string SimAssembly = "CatGames.CatPool.Sim";

        [Test]
        public void Sim_KnowsNothingOfTheEngineOrTheGame()
        {
            string[] references = ReferencesOf(SimAssembly);

            Assert.IsFalse(references.Any(name => name.StartsWith("Unity") || name.StartsWith("CatGames")), string.Join(", ", references));
        }

        [Test]
        public void Bots_KnowOnlyTheSim()
        {
            string[] references = ReferencesOf("CatGames.CatPool.Bots");

            Assert.IsFalse(references.Any(name => name.StartsWith("Unity") || (name.StartsWith("CatGames") && name != SimAssembly)), string.Join(", ", references));
        }

        private static string[] ReferencesOf(string assembly)
        {
            return Assembly.Load(assembly).GetReferencedAssemblies().Select(name => name.Name).ToArray();
        }
    }
}
