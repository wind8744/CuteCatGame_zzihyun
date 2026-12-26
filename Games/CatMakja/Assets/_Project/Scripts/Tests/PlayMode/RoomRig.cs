using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Net;
using CatGames.Net.TestSupport;
using CatGames.Sharing;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 방 화면 시험의 차림 (M2 S6b): 가짜 방 서비스, 가상의 시계를 쥔 방의 주인, 가짜 복사한 글, 그리고 화면 없는 상대 기기들.
    /// 시계는 걸음마다 1/60 초씩 간다: 서비스와 모든 기기가 같은 걸음을 본다 (상대 기기의 시계는 다른 데서 시작한다).
    /// 시험은 타이틀을 열기 전에 이것을 만든다 (타이틀이 방 서비스를 보고 문을 연다).
    /// </summary>
    internal sealed class RoomRig
    {
        public const float StepDelta = 1f / 60f;

        private const double StepSeconds = 1.0 / 60.0;
        private const double PeerClockOffset = 1000.25;
        private const string KitPath = "Assets/_Project/Data/SO_OnlineKit_Main.asset";

        private readonly List<RoomPeer> _peers = new List<RoomPeer>();
        private RoomIdentity _identity;
        private bool _hasIdentity;
        private long _frames;

        public RoomRig(uint seed)
        {
            Service = new FakeRoomService(seed);
            Clipboard = new FakeClipboard();
            Desk = new RoomDesk(() => Now);
            Services.Unregister<IClipboard>();
            Services.Register<IClipboard>(Clipboard);

            // 공유 창이 있는 기기 (iOS) 로 본다: 코드 줄에 단추가 둘 다 선 모양이 배치의 가장 빡빡한 쪽이다. 없는 기기는 ShareLess 로 바꾼다.
            Share = new RecordingShareSheet();
            Services.Unregister<IShareSheet>();
            Services.Register<IShareSheet>(Share);
            Services.Register<IRoomService>(Service);
            Services.Register(Desk);
        }

        public FakeRoomService Service { get; }
        public FakeClipboard Clipboard { get; }
        public RecordingShareSheet Share { get; private set; }
        public RoomDesk Desk { get; }
        public double Now => _frames * StepSeconds;

        /// <summary>온라인 경기의 데이터. 타이틀이 열렸으면 그 씬이 쥔 것이고, 아직이면 (친구의 기기를 먼저 차리는 시험) 에셋에서 읽는다: 같은 에셋이다.</summary>
        public static OnlineKitAsset Kit
        {
            get
            {
                OnlineKitAsset[] loaded = Resources.FindObjectsOfTypeAll<OnlineKitAsset>();
                return loaded.Length > 0 ? loaded[0] : UnityEditor.AssetDatabase.LoadAssetAtPath<OnlineKitAsset>(KitPath);
            }
        }

        /// <summary>이 빌드의 지문: 방의 주인이 재는 것과 같은 재료, 같은 길이다.</summary>
        public RoomIdentity Identity
        {
            get
            {
                if (_hasIdentity) return _identity;
                var feel = new FeelTuning();
                Kit.Feel.CopyTo(feel);
                _identity = RoomIdentity.Measure(Kit.BuildConfig(), feel, RoomDesk.BuildNumber);
                _hasIdentity = true;
                return _identity;
            }
        }

        /// <summary>같은 빌드의 상대 기기.</summary>
        public RoomPeer AddPeer()
        {
            return AddPeer(Identity, null);
        }

        /// <summary>지문이 다르거나 (다른 버전, 다른 부류) 방의 규칙을 달리 쥔 상대 기기.</summary>
        public RoomPeer AddPeer(RoomIdentity identity, Action<RoomSetup> adjust)
        {
            OnlineKitAsset kit = Kit;
            // 방의 규칙은 게임의 문과 같다 (M2 S7b: 넷까지, 한 편에 둘까지)
            var setup = new RoomSetup(RoomPlans.LimitsOf(kit.Menu, kit.Furs, ItemKind.Yarn), identity)
            {
                Seed = 20261225u + (uint)_peers.Count,
                Rules = RoomPlans.OpenRules(),
            };
            adjust?.Invoke(setup);
            var peer = new RoomPeer(setup, kit.BuildConfig, kit.Feel);
            _peers.Add(peer);
            return peer;
        }

        /// <summary>
        /// 한 걸음: 시계가 가고, 서비스가 나르고, 상대 기기들이 돌고, 내 기기의 경기 (mine. 감독이 링크를 돌린다) 와 방의 주인이 돈다.
        /// </summary>
        public void Step(Action mine = null)
        {
            _frames++;
            Service.AdvanceTo(Now);
            foreach (RoomPeer peer in _peers) peer.Step(StepDelta, Now + PeerClockOffset);
            mine?.Invoke();
            Desk.Update();
        }

        /// <summary>내 기기가 멎은 채 시간이 간다 (앱이 뒤로 갔다, 씬을 여는 데 멎었다): 서비스와 상대 기기들만 돈다.</summary>
        public void StepWithoutMe(double seconds)
        {
            long steps = (long)Math.Ceiling(seconds / StepSeconds);
            for (long i = 0; i < steps; i++)
            {
                _frames++;
                Service.AdvanceTo(Now);
                foreach (RoomPeer peer in _peers) peer.Step(StepDelta, Now + PeerClockOffset);
            }
        }

        /// <summary>공유 창이 없는 기기로 바꾼다 (에디터, 맥). 방 화면이 열리기 전에 부른다.</summary>
        public void ShareLess()
        {
            Share = new RecordingShareSheet(false);
            Services.Unregister<IShareSheet>();
            Services.Register<IShareSheet>(Share);
        }

        public void Release()
        {
            foreach (RoomPeer peer in _peers) peer.Release();
            _peers.Clear();
        }
    }
}
