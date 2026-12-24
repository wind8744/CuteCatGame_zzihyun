using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using CatGames.CatVillage.Audio;
using CatGames.Core;
using CatGames.Core.Audio;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>소리를 보는 PlayMode 테스트의 바탕. 재생기가 튼 것을 순서대로 모은다 (배치 모드는 소리가 들리지 않아도 Played 는 온다).</summary>
    public abstract class SoundTestBase : SceneTestBase
    {
        /// <summary>한 소리의 틈(0.05초)과 단추가 기다리는 한 프레임보다 넉넉한 시간 (초).</summary>
        protected const float SettleSeconds = 0.08f;

        private const string AudioRootName = "Audio";

        private readonly List<string> _played = new List<string>();
        private readonly List<float> _volumes = new List<float>();

        /// <summary>튼 소리의 파일 이름. 튼 순서대로다.</summary>
        protected IReadOnlyList<string> PlayedClips => _played;

        /// <summary>튼 소리의 실제 크기 (설정의 음량까지 곱한 값).</summary>
        protected IReadOnlyList<float> PlayedVolumes => _volumes;

        protected SoundPlayer Sounds { get; private set; }

        protected SoundBoard Board { get; private set; }

        /// <summary>지금 씬의 재생기를 듣기 시작한다. 모은 것을 비운다.</summary>
        protected void ListenToSounds()
        {
            StopListening();
            Board = Object.FindAnyObjectByType<SoundBoard>();
            Sounds = Services.Get<SoundPlayer>();
            Sounds.Played += OnPlayed;
            ClearPlayed();
        }

        protected void StopListening()
        {
            if (Sounds != null)
            {
                Sounds.Played -= OnPlayed;
                Sounds = null;
            }
        }

        protected void ClearPlayed()
        {
            _played.Clear();
            _volumes.Clear();
        }

        /// <summary>이 프레임까지의 청이 소리가 되고 틈이 지날 때까지 기다린다.</summary>
        protected static IEnumerator Settle()
        {
            yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);
            yield return null;
            yield return null;
        }

        /// <summary>
        /// 실제 Game 씬을 열고 (사건 → 소리의 배선이 그 씬의 것이다) 소리의 뿌리만 남긴다: 다른 주인이 사건을 듣고 하는 일이 소리에 섞이지 않는다.
        /// </summary>
        protected IEnumerator OpenAudioRoot()
        {
            yield return LoadGameFrozen();
            GameObject audio = GameObject.Find(AudioRootName);
            Assert.IsNotNull(audio, "Game 씬에 소리의 뿌리가 없다");
            Object.DontDestroyOnLoad(audio);
            yield return PlayModeTestHelpers.DestroySceneObjects(keepsSoundPlayer: true);
            SceneManager.MoveGameObjectToScene(audio, SceneManager.GetActiveScene());

            // 듣는 귀는 카메라와 함께 사라졌다
            audio.AddComponent<AudioListener>();
            ListenToSounds();
            yield return Settle();
            ClearPlayed();
        }

        private void OnPlayed(SoundCue cue, AudioClip clip, float volume, float pitch)
        {
            _played.Add(clip.name);
            _volumes.Add(volume);
        }
    }
}
