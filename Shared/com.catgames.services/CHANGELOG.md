# Changelog

## [0.11.0] - 2026-12-26
- **깨지는 변경**: `INetChannel.Disconnect(int peer)` (인터페이스에 멤버가 늘었다. 구현하는 곳은 모두 더해야 컴파일된다). 방장이 한 상대와의 연결을 끊는다: 돌아온 때부터 그 번호로의 `Send` 는 `NotConnected` 이고 그 번호의 `Data` 는 더 나오지 않으며 (줄에 옮겨 둔 것도 버린다), 채널이 방장의 줄에 `PeerLeft` (`Closed`) 를 스스로 넣는다. 번호는 그 `PeerLeft` 뒤에야 새 기기에 간다: 꽉 찬 방에서 죽은 손님의 번호가 전송의 시간 초과 (30 초) 를 기다리지 않고 빈다. 끊긴 쪽은 `PeerLeft` (방장, `Closed`) 를 받고 닫힌다. 손님이 부르거나 이어지지 않은 번호면 아무 일도 없다. `Close` 처럼 기다리지 않는다: 쓰는 쪽은 거절의 까닭을 보내고 `Flush` 한 뒤 1 초쯤 기다렸다가 부른다 (계약 `Documentation~/net-channel.md` 의 약속 8)
- `TransportChannel.Disconnect`: 끊는다는 말은 방장의 다음 `Pump` 에 나간다 (전송이 갱신에서만 만든다). 꾸준한 상태의 할당 0 은 그대로
- 가짜 채널 `FakeNetChannel.Disconnect` (진짜보다 엄하다): 방장이 `Flush` 하지 않은 것과 끊는다는 알림보다 늦게 닿을 것은 사라지고, 알림은 링크의 지연만큼 뒤에 닿고, 끊긴 쪽은 그 알림을 `Poll` 한 때부터 닫힌 자리다. 끊긴 쪽이 보낸 것은 방장에게 올라오지 않는다
- iOS 공유 창 (`Plugins/iOS/CatGamesShare.mm`): 뜨는 사이에 온 `Dismiss` 가 사라지던 것을 고쳤다 (다 뜬 직후에 닫는다. 그때까지 `IsOpen` 은 true). 띄우지 못했을 때 "띄우는 중" 이 참으로 남아 다시는 열리지 않던 길을 막았다 (창에 붙지 않은 뷰 위에는 띄우지 않고, 띄우기가 받아들여지지 않았으면 내리고 false, 시트가 사라졌으면 `IsOpen` 이 스스로 내린다). 닫힌 시트의 뒤늦은 알림이 다음 시트의 상태를 지우지 않는다
- 시험: `Tests/Editor/FakeNetTests` 의 `Disconnect_…` 11, `Tests/Transport/TransportChannelTests` 의 끊기 5 (나감과 닫힘, 아무 일 없는 부름, 줄에 옮겨 둔 것 버리기, 꽉 찬 방의 번호 다시 쓰기, 거절의 까닭이 먼저 닿는가), `Tests/Editor/ShareSheetTests` 의 소스 검사 2

## [0.10.0] - 2026-12-26
- 공유 창 `IShareSheet`·`ShareSheetFactory` (네임스페이스 `CatGames.Sharing`, 진동·다른 앱의 소리와 같은 모양): 글 하나를 시스템의 공유 창에 건넨다. iOS 는 `UIActivityViewController` (`Plugins/iOS/CatGamesShare.mm`), 그 밖의 곳 (에디터 포함) 은 `NullShareSheet` (`IsSupported` 가 false: 화면이 단추를 내지 않는다). 떠 있는 동안의 `Share` 는 받지 않고 (두 번 눌러도 창은 하나), `IsOpen` 은 진짜 창을 보고 답하고, `Dismiss` 는 화면이 떠날 때 닫는다. 무엇을 골랐는지·보냈는지는 내놓지 않는다
- 가리킬 자리 `ShareAnchor` (화면을 1 로 본 네모, 왼쪽 위가 원점. `FromScreen` 이 Unity 의 화면 픽셀에서 바꾼다): iPad 의 공유 시트는 말풍선이라 자리가 없으면 UIKit 이 던진다. 네이티브 쪽은 자리를 늘 준다 (받은 자리가 없으면 화면 가운데, 화살 없이)
- 테스트용 `RecordingShareSheet` (건넨 글과 자리를 적어 둔다)
- `RoomCodeShape.Find`: 복사해 온 글 (초대 문장 통째) 에서 그 모양의 코드를 찾는다. 글 전체가 코드거나, 영문자·숫자의 토막 가운데 모양에 맞는 것이 꼭 하나일 때만 돌려준다 (영문자가 섞이는 코드는 소문자 없는 토막만). 없거나 여럿이면 null
- 시험: `Tests/Editor/ShareSheetTests` (공장, 자리의 환산, 가짜, 네이티브 함수의 이름과 인자가 다리와 같은가, 말풍선에 늘 자리를 주는가), `Tests/Editor/RoomCodeShapeTests`

## [0.9.0] - 2026-12-25
- `LoopbackRoomService.HostPort`: 방장이 묶을 포트 (곧 코드) 를 정한다. 0 이면 전처럼 운영체제가 고른다. 따로 뜬 프로세스 둘이 미리 정한 코드로 만나는 데 쓴다 (CatMakja 의 자동 대전). 그 포트를 누가 쓰고 있으면 `NoConnection` 으로 닫힌 입장이 나온다. 시험 둘 (`LoopbackRoomServiceTests`)

## [0.8.0] - 2026-12-25
- 방 서비스의 계약 `IRoomService`·`IRoomEntry` (`CatGames.Net`, 엔진 참조 없음): 코드로 방을 만들고 코드로 들어가 `INetChannel` 을 얻는다. 곧바로 돌려주고 답은 뒤에 온다 (주인이 프레임마다 `Update(now)` 를 부른다. 스레드도 비동기 작업 객체도 내놓지 않는다), 기한은 청한 쪽의 시계로 재고, 들어가는 중에 `Close` 하면 취소다. 닫힌 까닭 `RoomFailure` (코드 틀림, 방이 참, 연결 없음, 시간 넘음, 서비스의 거절, 취소, 규약이 다름, 열린 뒤에 잃음), 상태 `RoomEntryState`, 조건 `RoomRequest`, 코드의 모양 `RoomCodeShape`. 계약과 UGS 세션·릴레이에 대 본 것: `Documentation~/room-service.md`
- 가짜 방 서비스 `FakeRoomService` (`CatGames.Net.TestSupport`): 느린 응답, 답 없는 서비스, 끊긴 기기, 거절, 틀린 코드, 찬 방, 규약이 다른 방, 취소, 방장이 닫은 방, 자리를 비운 사이 죽은 방 (`KillRoom`)
- 개발용 루프백 방 `LoopbackRoomService` (`CatGames.Net.Transport`): 코드 = 포트, 127.0.0.1 만. **배포 빌드에는 없다**: `IsAvailable` 이 거짓이고, `TransportChannel.HostLoopback`·`JoinLoopback` 의 정의와 부르는 곳이 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 안에만 있다 (**깨지는 변경**: 그 밖의 빌드에서 두 입구가 컴파일되지 않는다. `LoopbackRoomServiceTests` 가 소스에서 지킨다)
- 시험: `Tests/Editor/FakeRoomServiceTests` (21), `Tests/Transport/LoopbackRoomServiceTests` (17, 전송 패키지가 있는 프로젝트에서만)

## [0.7.0] - 2026-12-25
- `INetChannel` 의 Unity Transport 구현 `TransportChannel` (어셈블리 `CatGames.Net.Transport`, `Runtime/Net/Transport`): 직접 UDP, 지금은 개발용이라 127.0.0.1 에만 묶고 맺는다 (입구 `HostLoopback`·`JoinLoopback`). 번호는 채널 안의 첫 인사로 주고 (규약이 다르거나 방이 차면 까닭을 답하고 끊는다), `Pump` 가 드라이버의 사건을 채널의 줄로 옮기고, 최대 크기는 두 길 모두 1100 바이트로 정해 두었다. 차림 `TransportSettings`, 흉내 지연·손실 `TransportLinkSim` (전송의 시뮬레이터 단계), 세는 것 `TransportStats`. 살아 있는 채널은 플레이 모드를 드나들 때와 스크립트를 다시 읽기 직전에 닫힌다. 꾸준한 상태의 할당 0
- 그 어셈블리는 `com.unity.transport` (6.6.0 이상) 를 매니페스트에 넣은 프로젝트에서만 컴파일된다 (versionDefines `CATGAMES_HAS_TRANSPORT`, `autoReferenced` 꺼짐). 패키지의 의존에는 넣지 않았다: 온라인을 쓰지 않는 게임에 전송이 딸려 가지 않는다 (`TransportOptInTests` 가 본다)
- 열리지 못한 까닭 `NetOpenFailure` (`CatGames.Net`: 닿지 않음, 거절, 방이 참, 버전이 다름, 이 기기의 문제). 인터페이스 `INetChannel` 의 멤버는 그대로다
- 계약 문서 `Documentation~/net-channel.md` 의 틀린 두 곳을 진짜 전송에 대 보고 고쳤다: 최대 크기는 맺기 전에도 아는 고정 값이다 (경로의 MTU 찾기는 기본이 꺼짐), `Flush` 하지 않은 것은 진짜 전송에서 다음 `Pump` 때 나간다 (가짜 채널은 내보내지 않는다. 더 엄한 쪽으로 그대로 둔다). 신뢰 창과 홉의 잰 값, 전송 구현의 구조를 더했다
- 시험 `Tests/Transport` (그 패키지가 있는 프로젝트에서만): 첫 인사와 번호, 두 길, 최대 크기, 신뢰 창이 찬 때 (받는 앱이 멈춘 동안 포함), 닫음과 시간 초과의 까닭, 쓰레기와 다른 규약, 같은 포트를 다시 열기, 플레이 모드와 스크립트 다시 읽기, 실제 60 Hz 에서 방장을 거치는 홉이 프레임을 더하지 않음, 할당 0

## [0.6.0] - 2026-12-25
- `INetChannel` 의 계약을 적고 그만큼 인터페이스에 넣었다 (CatMakja S3a 리뷰). 바뀐 것: `State` (`NetChannelState`: 번호와 최대 크기는 `Open` 일 때만 뜻이 있다), `Pump()` 와 `Flush()` (주인 하나가 프레임마다 Pump → Poll → Send → Flush. 받은 프레임의 답이 그 프레임에 나간다), `PeerLeft` 의 까닭 `NetEvent.Reason` (`NetLeaveReason`: 닫음, 시간 초과, 실패), 번호의 한도 `NetLimits.MaxPeers` (16, 한 곳의 상수). `Close` 는 끊는다는 말을 한 번 보내고 기다리지 않는다 (확인받지 못한 신뢰 메시지는 보장이 없다). **깨지는 변경**: 구현은 새 멤버 셋을 가져야 하고, 쓰는 쪽은 `Pump` 와 `Flush` 를 불러야 받고 보낸다
- 계약과 Unity Transport 6.6.0 에서 확인한 사실 (출처와 함께): `Documentation~/net-channel.md`
- 가짜 채널 `FakeNet` 이 새 계약을 엄하게 지킨다: `Pump` 전에 닿은 것만 `Poll` 로 나오고, `Flush` 하지 않은 것은 나가지 않고, 늦게 `Flush` 한 만큼 늦게 닿는다 (신뢰 길의 차례는 그대로). `Close` 는 `Flush` 하지 않은 것을 버리고 까닭 `Closed` 를, `Kill` 은 `TimedOut` 을 알린다. 한도는 `NetLimits.MaxPeers` 다 (8 → 16). `Pumps`·`Flushes` 로 부른 수를 센다

## [0.5.0] - 2026-12-24
- 네트워크 채널의 인터페이스 `CatGames.Net` (엔진 참조 없음, 소켓 없음): `INetChannel` (별 모양: 손님은 방장에게만. 신뢰·비신뢰 보내기와 그 결과 `NetSendResult`, 채널별 최대 크기, 끌어오는 받기 `NetEvent`), 메시지 바이트 `NetWriter`·`NetReader` (리틀 엔디언, 할당 없음, 모자란 메시지는 던지지 않고 `IsBroken`). 왕복 시간과 시계는 인터페이스에 없다 (쓰는 쪽이 자기 묶음에 실어 잰다). 전송 구현 (Unity Transport, UGS) 은 아직 없다
- 시험 지원 어셈블리 `CatGames.Net.TestSupport` (`Tests/Support`, `UNITY_INCLUDE_TESTS` 일 때만 컴파일): 가짜 채널 `FakeNet`·`FakeNetChannel` (가상 시계, 링크마다 지연·방향별 추가 지연·흔들림·손실·중복·순서 바뀜, 방향별 끊김, 신뢰 창의 거절, 알려진 죽음과 조용한 죽음), 가짜 기기 시계 `FakeDeviceClock` (기기마다 다른 영점, 렌더 주기와 그 흔들림, 걸림, 자리 비움, 잠든 동안 선 시계), 씨앗 난수 `FakeRandom`. CatMakja 의 롤백 세션 시험이 쓴다

## [0.4.0] - 2026-12-22
- 설정과 틈을 지키는 진동 `PacedHaptics` (`CatGames.Haptics`): `DeviceSettings.IsVibrationOn` 을 따르고, 정한 틈 안에 잇달아 오면 앞의 것보다 센 것만 낸다. CatMakja 의 `MatchHaptics` 에서 옮겼고 두 게임이 쓴다

## [0.3.0] - 2026-12-22
- 다른 앱의 소리 `IOtherAudio`·`OtherAudioFactory` (네임스페이스 `CatGames.OtherAudio`): iOS 는 `AVAudioSession` 의 secondary audio hint 와 그 알림 (`Plugins/iOS/CatGamesOtherAudio.mm`), 그 밖에는 늘 나지 않는다고 답하는 `NullOtherAudio`. 테스트는 `FixedOtherAudio` 를 끼운다. Unity 의 `AudioSettings.Mobile` 은 기기의 음량이 0 인지만 알려 주어 쓰지 못한다

## [0.2.0] - 2026-12-15
- 진동 `IHaptics`·`HapticKind`·`HapticsFactory` (네임스페이스 `CatGames.Haptics`): iOS 는 UIKit 의 `UIFeedbackGenerator` (`Plugins/iOS/CatGamesHaptics.mm`), 그 밖에는 아무것도 하지 않는 `NullHaptics`

## [0.1.1] - 2026-11-24
- 테스트 asmdef를 현재 형식으로 교체 (폐기된 optionalUnityReferences 제거)

## [0.1.0] - 2026-11-24
- 패키지 골격 생성
