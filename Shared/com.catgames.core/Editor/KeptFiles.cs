using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace CatGames.Core.Editor
{
    /// <summary>
    /// 플레이어 빌드가 바꾸는 설정 파일을 빌드 앞의 내용으로 되돌린다. `using (new KeptFiles(경로…))` 로 빌드를 감싼다.
    /// URP 는 빌드할 때 쓰지 않을 셰이더의 표시를 파이프라인 에셋에 적고, 빌드한 뒤의 에디터는 UnityConnectSettings 를 다시 쓴다 (실측). 커밋할 것이 아니다.
    /// </summary>
    public sealed class KeptFiles : IDisposable
    {
        /// <summary>플레이어를 빌드하면 에디터가 다시 쓰는 서비스 설정.</summary>
        public const string UnityConnectSettings = "ProjectSettings/UnityConnectSettings.asset";

        private const string AssetsRoot = "Assets/";

        private readonly Dictionary<string, byte[]> _contents = new Dictionary<string, byte[]>();

        /// <summary>파일들의 지금 내용을 기억한다 (프로젝트 폴더 기준). 없는 파일이면 FileNotFoundException.</summary>
        public KeptFiles(params string[] paths)
        {
            foreach (string path in paths) _contents[path] = File.ReadAllBytes(path);
        }

        /// <summary>바뀐 파일만 기억한 내용으로 다시 쓰고, 에셋이면 다시 들여와 메모리의 것도 되돌린다.</summary>
        public void Dispose()
        {
            // 바뀐 것이 아직 메모리에만 있으면 되돌린 뒤에 저장된다. 먼저 내려쓴다.
            AssetDatabase.SaveAssets();
            foreach (KeyValuePair<string, byte[]> kept in _contents)
            {
                if (File.Exists(kept.Key) && File.ReadAllBytes(kept.Key).SequenceEqual(kept.Value)) continue;
                File.WriteAllBytes(kept.Key, kept.Value);
                if (kept.Key.StartsWith(AssetsRoot, StringComparison.Ordinal)) AssetDatabase.ImportAsset(kept.Key, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
