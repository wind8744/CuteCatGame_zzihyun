# com.catgames.ui

Safe Area 맞춤과 공통 한글 글꼴. 예정: 팝업, 토스트, 버튼, 떠 있는 스틱

사용 규칙은 루트 CLAUDE.md를 따릅니다.

## Safe Area (`SafeAreaFitter`)

루트 캔버스에 붙이고 따를 요소를 `_targets` (빌더) 나 `SetTargets` (코드) 로 줍니다. 화면 전체를 덮는 것과 화면 끝까지 받아야 하는 누르는 판은 넣지 않습니다. 배치를 바꿀 때는 `Rebase` 를 지나 여백이 쌓이지 않게 합니다.

## 글꼴 Jua (`Runtime/Fonts`)

`FNT_Jua.ttf` (SIL Open Font License 1.1, 글은 `FNT_Jua_OFL.txt`, 글꼴과 함께 배포합니다)와 TMP 동적 다중 아틀라스 에셋 `FNT_Jua_SDF`. 에셋은 `JuaFontBuilder.Ensure` 가 없을 때만 만듭니다. 화면 문구에 글꼴에 없는 글자가 있는지는 `JuaFontBuilder.FindMissingGlyphs` (TTF cmap) 로 봅니다. 게임은 이 에셋을 언어별 글꼴 표에 넣어 씁니다.
