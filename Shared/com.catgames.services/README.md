# com.catgames.services

진동. 예정: 광고 / IAP / 분석 / 알림 SDK 래퍼

사용 규칙은 루트 CLAUDE.md를 따릅니다.

## 진동 (`IHaptics`)

`HapticsFactory.Create()` 가 지금 플랫폼의 구현을 줍니다. iOS 는 `UIFeedbackGenerator`, 그 밖과 에디터는 `NullHaptics` 입니다. 진동 설정(`DeviceSettings.IsVibrationOn`)은 부르는 쪽이 지킵니다.

## 네임스페이스

이 패키지의 타입은 `CatGames.Services` 네임스페이스에 두지 않습니다. 그 네임스페이스가 생기면 게임 코드(`CatGames.<Game>.*`)에서 `Services.Get<T>()` 의 `Services` 가 `core` 의 클래스가 아니라 네임스페이스로 읽혀 컴파일되지 않습니다. 기능의 이름(`CatGames.Haptics`)을 씁니다.
