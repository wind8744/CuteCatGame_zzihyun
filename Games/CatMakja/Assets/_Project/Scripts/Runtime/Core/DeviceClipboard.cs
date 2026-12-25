using UnityEngine;

namespace CatGames.CatMakja.Core
{
    /// <summary>기기의 복사한 글 그대로다.</summary>
    public sealed class DeviceClipboard : IClipboard
    {
        public string Text
        {
            get => GUIUtility.systemCopyBuffer ?? string.Empty;
            set => GUIUtility.systemCopyBuffer = value ?? string.Empty;
        }
    }
}
