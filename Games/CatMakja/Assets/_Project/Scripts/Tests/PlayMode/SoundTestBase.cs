using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Core.Audio;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>실제 씬이 무엇을 트는지 듣는 테스트의 바탕. 변형의 번호를 뗀 이름으로 센다.</summary>
    public abstract class SoundTestBase : GameSceneTestBase
    {
        protected const int MaxFrames = 60 * 150;

        /// <summary>Listen 을 부른 뒤로 난 효과음.</summary>
        protected List<string> Heard { get; } = new List<string>();

        protected SoundPlayer Player { get; private set; }

        protected void Listen()
        {
            Heard.Clear();
            Player = Services.Get<SoundPlayer>();
            Player.Played -= OnPlayed;
            Player.Played += OnPlayed;
        }

        /// <summary>골목의 경기를 열고 손으로 한 프레임씩 돌린다.</summary>
        protected IEnumerator OpenSoundMatch()
        {
            yield return BootToTitle();
            yield return TouchStart();
            Match.enabled = false;
            Match.Restart();
            Listen();
        }

        protected static SimEvent Make(SimEventType type, int actor, float value = 0f, int flags = 0)
        {
            return new SimEvent { Type = type, Actor = actor, Target = 1, Value = value, Flags = flags };
        }

        /// <summary>시뮬레이션이 낸 것처럼 사건 하나를 흘린다. 혼자 하는 경기가 하듯 느낌을 먼저, 기록을 다음에 낸다.</summary>
        protected static void Raise(SimEvent e)
        {
            Send(nameof(MatchFeed.FeelRaised), e);
            Send(nameof(MatchFeed.RecordRaised), e);
        }

        private static void Send(string eventName, SimEvent e)
        {
            FieldInfo field = typeof(MatchFeed).GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action<SimEvent>)field.GetValue(Match))?.Invoke(e);
        }

        protected int CountHeard(string name)
        {
            return Heard.FindAll(heard => heard == name).Count;
        }

        private void OnPlayed(SoundCue cue, AudioClip clip, float volume, float pitch)
        {
            string name = clip.name;
            int cut = name.LastIndexOf('_');
            Heard.Add(int.TryParse(name.Substring(cut + 1), out _) ? name.Substring(0, cut) : name);
        }
    }
}
