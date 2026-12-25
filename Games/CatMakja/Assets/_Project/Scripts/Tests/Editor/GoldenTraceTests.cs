using NUnit.Framework;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>골든 트레이스 (M2 §3.2): 에디터의 값을 고정하고, 다른 빌드에 넘기는 데이터 글이 같은 판을 내는지 본다.</summary>
    public sealed class GoldenTraceTests
    {
        // 에디터 (Mono, Apple Silicon) 에서 잰 전체 해시. 시뮬의 규칙·수치·해시를 일부러 바꿨을 때만, 실패 메시지의 값으로 고친다.
        // Mono 는 float 의 중간값을 넓게 들고 가므로 (FloatProbe) IL2CPP 빌드의 값과 다르다. 다른 빌드의 값은 M2.md 진행 기록의 표에 있다.
        // v2 (M2 S2): 해시가 상태 한 벌 (SimState.Hash) 이 되어 새로 쟀다. 판은 v1 과 같다.
        private const string EditorTotal = "83417e2b";

        [Test]
        public void Trace_FromTheAssets_MatchesThePinnedEditorTotal()
        {
            string trace = GoldenTrace.Run(MakjaDataBuilder.LoadFromAssets());

            StringAssert.StartsWith("# makja golden trace v" + GoldenTrace.Version, trace);
            Assert.AreEqual(EditorTotal, GoldenTrace.TotalOf(trace));
        }

        [Test]
        public void Trace_ThroughTheConfigText_IsTheSameAsFromTheAssets()
        {
            // 다른 빌드는 SO 가 아니라 글로 받은 데이터로 돈다 (GoldenTraceEntry). 글이 한 비트라도 다르면 견주기가 뜻이 없다.
            SimConfig config = MakjaDataBuilder.LoadFromAssets();

            Assert.AreEqual(GoldenTrace.Run(config), GoldenTrace.Run(SimConfigText.Parse(SimConfigText.Format(config))));
        }

        [Test]
        public void Trace_OfDataWithoutTheHumanStandIn_StillRuns_WithTheFirstPersonaInTheHumanSeat()
        {
            // 온라인 경기의 데이터가 그렇다 (MatchRunner.BuildOnlineConfig): 주인공과 짝들뿐이고 변형 규칙이 없다. 방은 그 데이터로 기기의 부류를 잰다.
            SimConfig config = MakjaDataBuilder.LoadFromAssets();
            config.Personas = System.Array.FindAll(config.Personas, p => !p.IsHuman);
            config.Mutators = new MutatorData[0];

            string trace = GoldenTrace.Run(config);

            Assert.AreEqual(trace, GoldenTrace.Run(config), "같은 데이터의 판이 두 번 다르다");
            Assert.AreNotEqual(EditorTotal, GoldenTrace.TotalOf(trace));
            StringAssert.Contains(" human 0 ", trace);
            StringAssert.Contains(" human 1 ", trace);
        }

        [Test]
        public void Trace_CoversEveryCourseBothRolesAndEveryMutator()
        {
            SimConfig config = MakjaDataBuilder.LoadFromAssets();
            string trace = GoldenTrace.Run(config);

            foreach (CourseData course in config.Courses)
            {
                StringAssert.Contains(" " + course.Name + " ", trace);
            }

            foreach (MutatorData mutator in config.Mutators)
            {
                StringAssert.Contains(" " + mutator.Name + " seed ", trace);
            }

            StringAssert.Contains(" human 0 ", trace);
            StringAssert.Contains(" human 1 ", trace);
            StringAssert.Contains(" blockers 2\n", trace);
            StringAssert.Contains(" blockers 3\n", trace);
        }
    }
}
