using System;
using UnityEngine;
using CatGames.Core;
using CatGames.Core.Save;

namespace CatGames.CatVillage.Core
{
    /// <summary>앱이 뒤로 가거나 끝날 때 저장한다. Game 씬에만 둔다.</summary>
    public sealed class AutoSave : MonoBehaviour
    {
        private SaveSystem _saves;

        private void Awake()
        {
            _saves = Services.Get<SaveSystem>();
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
