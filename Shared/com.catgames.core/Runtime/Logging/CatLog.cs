using System;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace CatGames.Core
{
    /// <summary>
    /// 로그 래퍼. Info 와 Warn 은 에디터와 개발 빌드에서만 컴파일되어 릴리스 빌드에는 호출 자체가 남지 않는다.
    /// </summary>
    public static class CatLog
    {
        private const string EditorSymbol = "UNITY_EDITOR";
        private const string DevelopmentBuildSymbol = "DEVELOPMENT_BUILD";

        [Conditional(EditorSymbol), Conditional(DevelopmentBuildSymbol)]
        public static void Info(string message, Object context = null)
        {
            Debug.Log(message, context);
        }

        [Conditional(EditorSymbol), Conditional(DevelopmentBuildSymbol)]
        public static void Warn(string message, Object context = null)
        {
            Debug.LogWarning(message, context);
        }

        /// <summary>오류는 릴리스 빌드에서도 남긴다.</summary>
        public static void Error(string message, Object context = null)
        {
            Debug.LogError(message, context);
        }

        /// <summary>예외는 릴리스 빌드에서도 남긴다.</summary>
        public static void Exception(Exception exception, Object context = null)
        {
            Debug.LogException(exception, context);
        }
    }
}
