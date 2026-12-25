# com.catgames.services

진동, 다른 앱의 소리 알림. 예정: 광고 / IAP / 분석 / 알림 SDK 래퍼

사용 규칙은 루트 CLAUDE.md를 따릅니다.

## 진동 (`IHaptics`)

`HapticsFactory.Create()` 가 지금 플랫폼의 구현을 줍니다. iOS 는 `UIFeedbackGenerator`, 그 밖과 에디터는 `NullHaptics` 입니다. 진동 설정(`DeviceSettings.IsVibrationOn`)은 부르는 쪽이 지킵니다.

## 다른 앱의 소리 (`IOtherAudio`)

`OtherAudioFactory.Create()` 가 지금 플랫폼의 구현을 줍니다. iOS 는 `AVAudioSession` 의 secondary audio hint 를 듣고, 그 밖과 에디터는 늘 나지 않는다고 답하는 `NullOtherAudio` 입니다. 만든 뒤 `IsPlaying` 을 한 번 읽고, 그 다음부터는 매 프레임 `Refresh()` 가 true 일 때만 다시 읽습니다. 앱이 돌아왔을 때도 이것으로 압니다. 나고 있으면 `SoundPlayer.SetBackdropScale(0, 1)` 로 곡과 환경음만 비켜 줍니다. 테스트는 `FixedOtherAudio` 를 끼웁니다.

## 공유 창 (`IShareSheet`)

`ShareSheetFactory.Create()` 가 지금 플랫폼의 구현을 줍니다. iOS 는 `UIActivityViewController`, 그 밖과 에디터는 `NullShareSheet` (`IsSupported` 가 false) 입니다. 없는 곳에서는 화면이 공유 단추를 내지 않습니다. `Share(text, anchor)` 의 `anchor` 는 누른 단추의 자리입니다 (`ShareAnchor.FromScreen` 에 화면 픽셀의 네모를 줍니다): iPad 에서는 공유 시트가 그 자리에서 말풍선으로 뜨고, 자리가 없으면 화면 가운데에 뜹니다. 떠 있는 동안 다시 부르면 받지 않고, 화면을 떠날 때 `Dismiss()` 로 닫습니다. 테스트는 `RecordingShareSheet` 를 끼웁니다.

## 네임스페이스

이 패키지의 타입은 `CatGames.Services` 네임스페이스에 두지 않습니다. 그 네임스페이스가 생기면 게임 코드(`CatGames.<Game>.*`)에서 `Services.Get<T>()` 의 `Services` 가 `core` 의 클래스가 아니라 네임스페이스로 읽혀 컴파일되지 않습니다. 기능의 이름(`CatGames.Haptics`, `CatGames.OtherAudio`, `CatGames.Sharing`)을 씁니다.
