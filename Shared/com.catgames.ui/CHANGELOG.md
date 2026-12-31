# Changelog

## [0.10.0] - 2027-01-01
- `ButtonCue`: 단추를 누르면 `SoundCueAsset` 하나를 낸다 (core 0.17.0 이 필요하다). 이름이 `ButtonSound` 가 아닌 까닭: CatMakja 와 CatVillage 에 `CatGames.UI` 와 제 `ButtonSound` 를 함께 쓰는 파일이 있어 같은 이름이면 컴파일되지 않는다

## [0.9.0] - 2026-12-24
- 영어 글꼴 Fredoka One (`Runtime/Fonts/FNT_FredokaOne*`, TTF·TMP 정적 에셋·OFL)과 `FredokaFontBuilder`. CatMakja 안의 같은 글꼴은 그대로 두었다 (GUID 가 다르다)
- 에디터 `TmpEssentials`: TextMeshPro 의 필수 리소스를 창 없이 들여오고 (배치 모드는 `ImportFromCommandLine`, `-quit` 없이) 한글을 띄어쓰기에서 끊게 한다
- 에디터 어셈블리 `CatGames.UI.SceneBuilding` (Localization 이 있을 때만): 씬 빌더의 도우미 `UiSceneKit` (빈 씬 열기, 이벤트 시스템, 캔버스, 단추, 세이프에어리어)·`LabelKit` (표의 글과 언어별 글꼴을 단 라벨, 숫자 라벨)·`SceneFields` (직렬화 필드 채우기)

## [0.8.1] - 2026-12-22
- `SettingVolume`: 첫 칸을 누르다 손가락이 조금 밀려도 0 이 되지 않고 (반 칸 넘게 나가야 0), 칸의 경계에서 단계가 떨지 않는다. 앱이 포커스를 잃으면 쥔 손가락을 놓는다

## [0.8.0] - 2026-12-22
- `SettingVolume`: 칸을 직접 누르거나 끌어 고른다. 누른 칸까지 켜지고, 첫 칸을 눌러도 0 이 되지 않는다 (0 은 칸들의 왼쪽 밖으로 끌거나 작게 단추). 누르는 자리는 실행 중에 만들어 씬을 다시 만들지 않아도 된다
- `SettingVolume`: 끝에 닿은 쪽의 단추가 꺼지고 (`interactable`) 그 그림이 옅어진다

## [0.7.0] - 2026-12-22
- 설정 창의 줄 `SettingVolume` (단추와 칸으로 음량 한 단계씩)·`SettingToggle` (줄 전체를 눌러 켜고 끔). CatMakja 에서 GUID 그대로 옮김

## [0.6.1] - 2026-12-18
- `TouchStick`: 받침을 배율로 줄여 그릴 때 줄어든 크기로 세이프에어리어 안에 둔다. 전에는 원래 크기로 재서 가장자리에서 쥔 자리보다 안쪽에 그려졌다

## [0.6.0] - 2026-12-17
- `TouchStick.Radius`·`SetRadius`: 끝까지 기울이는 거리를 실행 중에 바꾼다. 화면이 큰 기기에서 게임이 엄지의 길이에 맞춰 줄일 때 쓴다. 부르지 않으면 씬에 적힌 값 그대로다

## [0.5.0] - 2026-12-16
- `TouchStick`: 씬을 읽는 동안부터 쥐고 있던 손가락은 지금 자리가 아니라 화면에 처음 닿은 자리를 중심으로 잡고 곧바로 기운다. 전에는 끌고 있던 자리가 중심이 되어 손을 뗐다 다시 대야 움직였다

## [0.4.0] - 2026-12-15
- `TouchStick.Tapped`: 쥔 손가락을 한 번도 기울이지 않고 떼었다. 스틱의 구역이 화면 전체의 누름(카드 넘기기)을 가릴 때 그 누름을 돌려준다

## [0.3.0] - 2026-12-15
- `TouchStick`: 떠 있는 스틱. 구역 어디든 댄 자리가 중심이 되고 가상 게임패드의 스틱에 쓴다 (첫 게임의 조이스틱에서 게임을 아는 부분을 뺀 것)
- `TouchButton`: 누르고 있을 수 있는 화면 단추. 가상 게임패드의 단추에 쓰고, 닿은 프레임에 `Pressed` 를 알린다
- 의존성 `com.unity.inputsystem`

## [0.2.1] - 2026-12-15
- `SafeAreaFitter.SetTargets`: 겹치는 목록으로 다시 불러도 여백이 쌓이지 않는다. 받은 배열을 복사한다
- 런타임 어셈블리에 static 정리 분석기 설정 (`CatGames.UI.globalconfig`)

## [0.2.0] - 2026-12-15
- `SafeAreaFitter` (첫 게임에서 옮김): 루트 캔버스의 정해진 요소를 앵커마다 Safe Area 여백만큼 옮긴다. `SetTargets` 를 더해 코드로 만드는 UI 도 쓴다
- 한글 글꼴 Jua (`Runtime/Fonts`: TTF, TMP 동적 다중 아틀라스 에셋, OFL 글. 첫 게임에서 GUID 그대로 옮김)와 `JuaFontBuilder` (에셋 만들기, TTF cmap 으로 없는 글자 찾기)
- 의존성 `com.unity.ugui` 명시 (TMP 글꼴 에셋)

## [0.1.1] - 2026-11-24
- 테스트 asmdef를 현재 형식으로 교체 (폐기된 optionalUnityReferences 제거)

## [0.1.0] - 2026-11-24
- 패키지 골격 생성
