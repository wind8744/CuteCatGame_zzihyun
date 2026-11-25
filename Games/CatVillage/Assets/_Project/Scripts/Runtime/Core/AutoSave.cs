using System;
using UnityEngine;
using CatGames.CatVillage.Data;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Core
{
    /// <summary>앱이 뒤로 가거나 끝날 때, 그리고 실제 시간으로 일정한 간격마다 저장한다. Game 씬에만 둔다.</summary>
    public sealed class AutoSave : MonoBehaviour
    {
        // 한 프레임이 주기에 보탤 수 있는 최대 실제 시간 (초).
        // 긴 프레임 하나(씬 로드, 뒤에 있다 돌아옴)가 주기를 한 번에 채우지 않게 한다.
        private const float MaxFrameSeconds = 1f;

        [SerializeField] private GameSettings _settings;

        private SaveSystem _saves;
        private float _sinceAutoSave;

        private void Awake()
        {
            _saves = Services.Get<SaveSystem>();
        }

        private void Update()
        {
            // 배속과 정지에 상관없이 실제 시간으로 잰다.
            Advance(Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds));
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            NotifyFocus(hasFocus);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            NotifyPause(pauseStatus);
        }

        private void OnApplicationQuit()
        {
            NotifyQuit();
        }

        /// <summary>
        /// 실제 시간을 흘린다. 쌓인 시간이 GameSettings.AutoSaveSeconds 에 닿으면 0 으로 되돌리고 SaveNow() 를 부른다. 그때 파일을 새로 썼으면 true.
        /// 0, 음수, NaN 은 무시한다. Update 와 같은 경로이고 테스트가 시간을 넘길 때도 쓴다.
        /// </summary>
        public bool Advance(float realSeconds)
        {
            // NaN 은 어떤 비교에도 false 라서 이 모양이어야 함께 걸러진다.
            if (!(realSeconds > 0f))
            {
                return false;
            }

            _sinceAutoSave += realSeconds;
            if (_sinceAutoSave < _settings.AutoSaveSeconds)
            {
                return false;
            }

            // 다른 저장(취침, 지역 전환, 일시정지)은 이 타이머를 건드리지 않는다.
            _sinceAutoSave = 0f;
            return SaveNow();
        }

        /// <summary>일시정지 알림. 일시정지에 들어갈 때만 저장한다.</summary>
        public void NotifyPause(bool isPaused)
        {
            if (isPaused)
            {
                SaveNow();
            }
        }

        /// <summary>포커스 알림. 포커스를 잃을 때만 저장한다.</summary>
        public void NotifyFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveNow();
            }
        }

        /// <summary>종료 알림. iOS 에서는 오지 않을 수 있으므로 덤이다.</summary>
        public void NotifyQuit()
        {
            SaveNow();
        }

        /// <summary>지금 저장한다. 파일을 새로 썼으면 true. 던지지 않는다.</summary>
        public bool SaveNow()
        {
            if (_saves == null)
            {
                return false;
            }

            try
            {
                return _saves.Save();
            }
            catch (Exception exception)
            {
                // 일시정지 콜백 밖으로 새는 예외는 기기에서 진단할 방법이 없다. 여기서 기록하고 끝낸다.
                CatLog.Exception(exception, this);
                return false;
            }
        }
    }
}
