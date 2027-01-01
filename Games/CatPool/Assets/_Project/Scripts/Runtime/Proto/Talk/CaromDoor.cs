#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using CatGames.CatPool.Core;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.CatPool.View;
using CatGames.Core;
using CatGames.Core.Scenes;

namespace CatGames.CatPool.Proto
{
    /// <summary>
    /// 맥 앱을 `-carom` 으로 띄우면 타이틀을 지나 바로 옆 당구대로 간다 (M2 S3). 타이틀로 나왔으면 C 로 다시 들어간다. 인자가 없으면 이것은 없다.
    /// 구슬판이 없는 동안 사람이 다 쳐 볼 수 있게 글쇠가 길을 연다: 4 는 사구의 연습부터, 3 은 삼구의 연습부터, M N K 는 치던 놀이로 모찌, 나비, 까미의 첫 칸.
    /// S4 가 타이틀에 진짜 길을 놓으면 지운다.
    /// </summary>
    internal sealed class CaromDoor : MonoBehaviour
    {
        private static readonly Key[] s_rivals = { Key.M, Key.N, Key.K };

        private ISceneFlow _flow;
        private bool _hasEntered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Open()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            bool isAsked = Array.IndexOf(arguments, CaromDesk.Argument) >= 0 && Array.IndexOf(arguments, CaromDesk.FolderArgument) < 0;
            if (Application.isEditor || !isAsked) return;
            DontDestroyOnLoad(new GameObject(nameof(CaromDoor)).AddComponent<CaromDoor>().gameObject);
        }

        /// <summary>옆 당구대의 씬으로 간다.</summary>
        internal static async void Enter(ISceneFlow flow)
        {
            try
            {
                await flow.LoadAsync(SceneNames.Carom);
            }
            catch (Exception exception)
            {
                CatLog.Exception(exception);
            }
        }

        private IEnumerator Start()
        {
            yield return null;
            _flow = Services.Get<ISceneFlow>();
        }

        private void Update()
        {
            if (_flow == null || _flow.IsLoading || _flow.CurrentScene == SceneNames.Boot) return;
            if (_flow.CurrentScene == SceneNames.Carom)
            {
                Choose();
                return;
            }

            bool isAsked = IsPressed(Key.C) && _flow.CurrentScene == SceneNames.Title;
            if (_hasEntered && !isAsked) return;
            _hasEntered = true;
            Enter(_flow);
        }

        private static void Choose()
        {
            if (Keyboard.current == null || !Keyboard.current.anyKey.wasPressedThisFrame) return;
            CaromScreen screen = FindAnyObjectByType<CaromScreen>();
            CaromScene table = FindAnyObjectByType<CaromScene>();
            if (screen == null || table == null || table.Play == null) return;
            if (IsPressed(Key.Digit4)) screen.Teach(CaromGame.Four);
            if (IsPressed(Key.Digit3)) screen.Teach(CaromGame.Three);
            for (int i = 0; i < s_rivals.Length; i++)
            {
                if (IsPressed(s_rivals[i])) screen.Open(i, table.Play.Setup.Game, 0, (ulong)DateTime.UtcNow.Ticks, CaromPlay.Me);
            }
        }

        private static bool IsPressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    }
}
#endif
