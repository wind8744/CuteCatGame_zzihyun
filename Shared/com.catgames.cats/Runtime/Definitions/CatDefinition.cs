using System;
using UnityEngine;

namespace CatGames.Cats
{
    /// <summary>
    /// 고양이 한 마리의, 게임과 무관한 정의. Docs/cat-roster.md 에 등록된 고양이마다 에셋 하나(SO_Cat_&lt;Id&gt;)가 있다.
    /// 게임 고유의 값(능력치, 선물 취향, 대사)은 게임의 ScriptableObject 가 이 에셋을 참조해 갖는다.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Cat_New", menuName = "CatGames/Cats/Cat Definition")]
    public sealed class CatDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [Tooltip("Main coat colour.")]
        [SerializeField] private Color _coatColor = Color.white;
        [Tooltip("Colours of the coat markings, most visible first. Empty for a solid coat.")]
        [SerializeField] private Color[] _patchColors = new Color[0];
        [Tooltip("Personality words exactly as written in Docs/cat-roster.md.")]
        [SerializeField] private string[] _personalityTags = new string[0];

        /// <summary>코드 이름 (영어 PascalCase). 로스터의 "이름 (코드)"이고 저장 파일과 에셋 이름에 들어가므로 바꾸지 않는다.</summary>
        public string Id => _id;

        /// <summary>표기 (한국어). 한글 글리프가 있는 폰트에서만 화면에 쓴다.</summary>
        public string DisplayName => _displayName;

        /// <summary>털의 바탕색.</summary>
        public Color CoatColor => _coatColor;

        /// <summary>무늬 색의 수. 단색 털이면 0.</summary>
        public int PatchColorCount => _patchColors == null ? 0 : _patchColors.Length;

        /// <summary>성격 태그의 수.</summary>
        public int PersonalityTagCount => _personalityTags == null ? 0 : _personalityTags.Length;

        /// <summary>index 번째 무늬 색. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public Color GetPatchColor(int index)
        {
            if (index < 0 || index >= PatchColorCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "무늬 색의 번호가 범위 밖이다");
            }

            return _patchColors[index];
        }

        /// <summary>index 번째 성격 태그. 범위 밖이면 ArgumentOutOfRangeException.</summary>
        public string GetPersonalityTag(int index)
        {
            if (index < 0 || index >= PersonalityTagCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "성격 태그의 번호가 범위 밖이다");
            }

            return _personalityTags[index];
        }

        /// <summary>그 태그를 가졌으면 true (서수 비교). null 이나 빈 글자는 false.</summary>
        public bool HasPersonalityTag(string tag)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return false;
            }

            int count = PersonalityTagCount;
            for (int i = 0; i < count; i++)
            {
                if (string.Equals(_personalityTags[i], tag, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
