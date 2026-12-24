using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 세션과 채널 인터페이스가 지키는 울타리 (불변식 8): 엔진을 모르고, 벽시계·기기 설정·저장·난수를 읽지 않고, static 상태가 없다.
    /// 엔진을 모르는 어셈블리에는 Unity 의 static 정리 표시를 붙일 수 없으니 static 필드를 아예 두지 않는다 (도메인 리로드를 끈 채로 둔다).
    /// 넷 스텝의 필드는 표로 지킨다: 새 필드는 상태 (Visit 에 더한다) 이거나 까닭과 함께 "상태 아님" 이다.
    /// </summary>
    public sealed class NetSourceRulesTests
    {
        private const string SessionFolder = "Assets/_Project/Scripts/Runtime/Net";
        private const string ChannelFolder = "../../Shared/com.catgames.services/Runtime/Net";
        private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static readonly Regex Forbidden = new Regex(
            @"\bUnityEngine\b|\bUnityEditor\b|\bDateTime\b|\bStopwatch\b|\bEnvironment\.|\bSystem\.Random\b|new Random\(|\bGuid\b|\bSystem\.IO\b|\bFile\.|\bThread\b|\bTask\b|\bPlayerPrefs\b|\bDeviceSettings\b|\bServices\.Get\b");

        private static readonly string[] StepState =
        {
            "_heldShove", "_heldItem", "_lastShove", "_frame", "_stopLeft", "_sinceStop", "_slowLeft", "_slowRest", "_slowUsed", "_slowSum", "_lastY", "_isRising",
        };

        private static readonly string[] StepNotState =
        {
            "_runner", "_world", // 상태는 러너의 Visit 이 지난다
            "_feel", "_feelPrint", "_seed", // 차림 (Check 로 견준다)
            "_repeatFrames", "_slowFrames", "_restFrames", "_slowPercent", // 생성자가 느낌 값에서 정한 프레임 수
            "_scratch", "_hands", // 걸음마다 다시 채우는 작업 공간
            "_walked", // 마지막 Advance 의 결과 (사건처럼 다음 Advance 가 지운다)
        };

        private static IEnumerable<Assembly> Assemblies()
        {
            yield return typeof(RollbackSession).Assembly;
            yield return typeof(INetChannel).Assembly;
        }

        [Test]
        public void Assemblies_DoNotKnowTheEngine()
        {
            foreach (Assembly assembly in Assemblies())
            {
                string[] engine = assembly.GetReferencedAssemblies().Select(a => a.Name).Where(n => n.StartsWith("Unity", StringComparison.Ordinal)).ToArray();
                Assert.IsEmpty(engine, assembly.GetName().Name + " 이 엔진을 참조한다");
            }

            foreach (string folder in new[] { SessionFolder, ChannelFolder })
            {
                string asmdef = File.ReadAllText(Directory.GetFiles(folder, "*.asmdef").Single());
                StringAssert.IsMatch("\"noEngineReferences\"\\s*:\\s*true", asmdef, folder);
            }
        }

        [Test]
        public void Assemblies_HaveNoStaticState()
        {
            var found = new List<string>();
            foreach (Assembly assembly in Assemblies())
            {
                foreach (Type type in assembly.GetTypes())
                {
                    // 배열 초기값의 바이트 (컴파일러가 만든 읽기 전용 자료)
                    if (type.FullName.StartsWith("<PrivateImplementationDetails>", StringComparison.Ordinal)) continue;
                    foreach (FieldInfo field in type.GetFields(Statics))
                    {
                        if (!field.IsLiteral) found.Add(type.FullName + "." + field.Name);
                    }
                }
            }

            Assert.IsEmpty(found, "static 필드 (const 만 둔다): " + string.Join(", ", found));
        }

        [Test]
        public void Sources_DoNotReadClocksSettingsOrFiles()
        {
            var found = new List<string>();
            int files = 0;
            foreach (string folder in new[] { SessionFolder, ChannelFolder })
            {
                foreach (string path in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
                {
                    files++;
                    string[] lines = File.ReadAllLines(path);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string code = lines[i];
                        int comment = code.IndexOf("//", StringComparison.Ordinal);
                        if (comment >= 0) code = code.Substring(0, comment);
                        if (Forbidden.IsMatch(code)) found.Add(Path.GetFileName(path) + ":" + (i + 1) + " " + code.Trim());
                    }
                }
            }

            Assert.Greater(files, 20, "소스를 찾지 못했다");
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        [Test]
        public void Session_TakesTimeOnlyAsAnArgument()
        {
            // 세션의 공개 면에서 시각을 받는 곳은 Host, Join, Update 의 now 뿐이다
            MethodInfo update = typeof(RollbackSession).GetMethod("Update");
            Assert.AreEqual(typeof(double), update.GetParameters()[0].ParameterType);
            Assert.AreEqual(typeof(PackedInput), update.GetParameters()[1].ParameterType);
        }

        [Test]
        public void NetStep_EveryFieldIsListed()
        {
            string[] actual = typeof(NetStep).GetFields(Fields).Select(f => f.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            string[] listed = StepState.Concat(StepNotState).OrderBy(n => n, StringComparer.Ordinal).ToArray();

            CollectionAssert.AreEqual(listed, actual, "넷 스텝의 필드가 표와 다르다: 상태면 Visit 과 StepState 에, 아니면 까닭과 함께 StepNotState 에 적는다");
        }

        [Test]
        public void NetStep_EveryStateFieldIsHashedAndCopied()
        {
            NetStep step = NewStep();
            NetStep twin = NewStep();
            var inputs = new PackedInput[TurnSetup.MaxSeats];
            for (int i = 0; i < 90; i++)
            {
                step.Advance(inputs, 0b0011, 0);
                twin.Advance(inputs, 0b0011, 0);
            }

            uint clean = step.Hash();
            Assert.AreEqual(clean, twin.Hash());
            foreach (string name in StepState)
            {
                FieldInfo field = typeof(NetStep).GetField(name, Fields);
                object value = field.GetValue(step);
                if (value is int n) field.SetValue(step, n + 1);
                else if (value is bool b) field.SetValue(step, !b);
                else if (value is float f) field.SetValue(step, f + 1f);
                else if (value is bool[] flags) flags[1] = !flags[1];
                else Assert.Fail(name + ": 흔들 줄 모르는 타입 " + field.FieldType);

                Assert.AreNotEqual(clean, step.Hash(), name + " 을 해시가 보지 않는다");
                step.CopyFrom(twin);
                Assert.AreEqual(clean, step.Hash(), name + " 을 복사가 되돌리지 않는다");
            }
        }

        private static NetStep NewStep()
        {
            SimConfig config = RealBed.Config(File.ReadAllText(RealBed.StartValuesPath), 0f);
            var setup = new TurnSetup { Turn = 1, Seed = 9u, Delay = 2, SeatCount = 4, Course = 0 };
            for (int i = 0; i < 4; i++)
            {
                setup.SetSeat(i, i < 2 ? i : TurnSetup.NoOwner, 0, 0, ItemKind.None);
            }

            return (NetStep)new NetStepFactory(config, RealBed.Feel()).Create(setup);
        }
    }
}
