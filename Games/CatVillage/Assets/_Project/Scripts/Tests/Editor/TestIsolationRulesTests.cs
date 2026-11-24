using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>PlayMode 테스트가 실제 저장 폴더를 건드리지 못하게 하는 규칙을 PlayMode 를 돌리기 전에 확인한다.</summary>
    public sealed class TestIsolationRulesTests
    {
        private const string PlayModeAssemblyName = "CatGames.CatVillage.Tests";
        private const string BaseTypeName = "CatGames.CatVillage.Tests.SceneTestBase";

        [Test]
        public void EveryPlayModeFixture_DerivesFromSceneTestBase()
        {
            var fixtures = new HashSet<Type>();
            CollectFixtures(TypeCache.GetMethodsWithAttribute<UnityTestAttribute>(), fixtures);
            CollectFixtures(TypeCache.GetMethodsWithAttribute<TestAttribute>(), fixtures);
            Assert.Greater(fixtures.Count, 0, "PlayMode 픽스처를 하나도 찾지 못했다");

            var offenders = new List<string>();
            foreach (Type fixture in fixtures)
            {
                Type baseType = fixture.Assembly.GetType(BaseTypeName, true);
                if (!baseType.IsAssignableFrom(fixture))
                {
                    offenders.Add(fixture.FullName);
                }
            }

            Assert.IsEmpty(offenders, "SceneTestBase 를 상속하지 않은 PlayMode 픽스처: " + string.Join(", ", offenders));
        }

        [Test]
        public void PlayModeFixtures_DoNotUseOneTimeSetUp()
        {
            // [OneTimeSetUp] 과 [UnityOneTimeSetUp] 은 SceneTestBase 의 [UnitySetUp] 보다 먼저 돈다.
            // 거기서 씬을 불러오면 임시 폴더의 SaveSystem 이 올라가기 전에 실제 저장 폴더를 읽는다.
            var offenders = new List<string>();
            CollectPlayModeMethods(TypeCache.GetMethodsWithAttribute<OneTimeSetUpAttribute>(), offenders);
            CollectPlayModeMethods(TypeCache.GetMethodsWithAttribute<UnityOneTimeSetUpAttribute>(), offenders);

            Assert.IsEmpty(offenders, "PlayMode 테스트에 한 번만 도는 준비 메서드를 두지 않는다: " + string.Join(", ", offenders));
        }

        private static void CollectPlayModeMethods(IEnumerable<MethodInfo> methods, List<string> names)
        {
            foreach (MethodInfo method in methods)
            {
                Type type = method.DeclaringType;
                if (type != null && type.Assembly.GetName().Name == PlayModeAssemblyName)
                {
                    names.Add(type.FullName + "." + method.Name);
                }
            }
        }

        private static void CollectFixtures(IEnumerable<MethodInfo> methods, HashSet<Type> fixtures)
        {
            foreach (MethodInfo method in methods)
            {
                Type type = method.ReflectedType;
                if (type != null && !type.IsAbstract && type.Assembly.GetName().Name == PlayModeAssemblyName)
                {
                    fixtures.Add(type);
                }
            }
        }
    }
}
