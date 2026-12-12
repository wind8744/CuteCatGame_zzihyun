using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.Cats;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 플레이어 고양이의 털 색 (CatVillage 문서 §8.15). 게임 저장의 "fur" 섹션의 주인이고, 털을 바꾸면 플레이어의 자세 그림이 그 자리에서 바뀐다.
    /// 새 게임과 털 색이 없는 옛 저장은 기본 털(치즈 태비)이다. 고르는 화면(S5)은 SetFur 를 부른다. 저장은 다른 섹션과 함께 다음 저장 때 된다.
    /// </summary>
    public sealed class PlayerFurController : MonoBehaviour, ISaveable
    {
        private const string SaveSectionId = "fur";
        private const int SaveSectionVersion = 1;

        [SerializeField] private PlayerFurSettings _settings;
        [SerializeField] private CatAnimator _player;

        private SaveSystem _saves;
        private string _furId;

        /// <summary>지금 털의 id.</summary>
        public string FurId => _furId;

        /// <summary>털의 후보.</summary>
        public PlayerFurSettings Settings => _settings;

        public string SaveId => SaveSectionId;

        public int SaveVersion => SaveSectionVersion;

        private void Awake()
        {
            _saves = Services.Get<SaveSystem>();
            _furId = _settings.DefaultFurId;
            Apply();

            // 등록하는 이 호출 안에서 RestoreState 가 불린다. 섹션이 없으면(새 게임, 옛 저장) 기본 털로 남는다.
            _saves.Register(this);
        }

        private void OnDestroy()
        {
            _saves?.Unregister(this);
        }

        /// <summary>털을 바꾸고 플레이어의 그림을 바로 바꾼다. 후보에 없는 id 면 아무것도 바꾸지 않고 false.</summary>
        public bool SetFur(string furId)
        {
            if (!_settings.Contains(furId))
            {
                return false;
            }

            _furId = furId;
            Apply();
            return true;
        }

        public string CaptureState()
        {
            return JsonUtility.ToJson(PlayerFurSaveCodec.Capture(_furId));
        }

        public void RestoreState(int version, string json)
        {
            // 여기서 던지면 SaveSystem.Register 가 기록하고, 기본 털로 남고, 원본 파일은 덮어쓰기 전에 보존된다.
            // 잘못된 JSON 이면 FromJson 이 던진다. 버전은 1 하나라 version 을 보지 않는다.
            PlayerFurSaveData data = JsonUtility.FromJson<PlayerFurSaveData>(json);
            _furId = PlayerFurSaveCodec.Restore(data, _settings.Contains, _settings.DefaultFurId, out bool adjusted);
            if (adjusted)
            {
                CatLog.Warn("[PlayerFurController] UnknownFur: 저장된 털이 후보에 없어 기본 털로 읽었다: " + data.FurId, this);
            }

            Apply();
        }

        private void Apply()
        {
            _player.SetPoses(_settings.GetPoses(_settings.IndexOf(_furId)));
        }
    }
}
