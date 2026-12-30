using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 씬을 다시 만들면 Unity 가 fileID 를 새로 매겨, 내용이 같아도 파일이 통째로 달라진다. 번호만 달라졌으면 앞의 파일을 되살려 git 에 흔적을 남기지 않는다.
    /// </summary>
    internal static class StableScene
    {
        // 참조를 따라 이만큼 떨어진 곳의 차이까지 번호표에 번진다. 씬의 계층보다 깊으면 된다.
        private const int Rounds = 12;

        private static readonly Regex BlockHeader = new Regex(@"^--- !u!(\d+) &(-?\d+)(.*)$", RegexOptions.Multiline);
        private static readonly Regex LocalReference = new Regex(@"\{fileID: (-?\d+)\}");

        /// <summary>build 로 path 의 씬을 다시 만들어 저장하게 하고, 내용이 그대로면 앞의 파일로 돌려놓는다.</summary>
        public static void Rebuild(string path, Action build)
        {
            string before = File.Exists(path) ? File.ReadAllText(path) : null;
            build();
            if (before == null) return;
            string after = File.ReadAllText(path);
            if (after == before || !IsSame(before, after)) return;
            File.WriteAllText(path, before);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        /// <summary>두 씬의 글이 fileID 의 번호와 블록의 차례만 빼고 같은가.</summary>
        public static bool IsSame(string first, string second)
        {
            return LabelsOf(first).SequenceEqual(LabelsOf(second));
        }

        // 블록마다 내용의 지문을 매기고, 참조를 가리키는 블록의 지문으로 바꿔 가며 되풀이한다
        private static List<string> LabelsOf(string scene)
        {
            var blocks = new Dictionary<string, string>();
            MatchCollection headers = BlockHeader.Matches(scene);
            for (int i = 0; i < headers.Count; i++)
            {
                Match header = headers[i];
                int start = header.Index + header.Length;
                int end = i + 1 < headers.Count ? headers[i + 1].Index : scene.Length;
                blocks.Add(header.Groups[2].Value, header.Groups[1].Value + header.Groups[3].Value + scene.Substring(start, end - start));
            }

            Dictionary<string, string> labels = blocks.Keys.ToDictionary(id => id, id => string.Empty);
            for (int round = 0; round < Rounds; round++)
            {
                Dictionary<string, string> known = labels;
                labels = blocks.ToDictionary(block => block.Key, block => Fingerprint(block.Value, known));
            }

            List<string> sorted = labels.Values.ToList();
            sorted.Sort(StringComparer.Ordinal);
            return sorted;
        }

        private static string Fingerprint(string block, Dictionary<string, string> labels)
        {
            string text = LocalReference.Replace(block, match => labels.TryGetValue(match.Groups[1].Value, out string label) ? "{" + label + "}" : match.Value);
            return Hash128.Compute(text).ToString();
        }
    }
}
