# Changelog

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
