# Changelog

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
