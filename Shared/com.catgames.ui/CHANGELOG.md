# Changelog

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
