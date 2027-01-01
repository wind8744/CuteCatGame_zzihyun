using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// UI 키트의 모양 값 한 곳 (M10b S5). 틀 그림(UiKit)과 씬 빌더(PlaceholderScenes), 영어 글꼴(PlaceholderStrings)이 이 표만 읽는다.
    /// 길이는 캔버스 단위(1920 × 1080 기준)이고 틀 그림의 1 px 이다. 시안 세 갈래가 A, B, C 이고 Current 가 지금 쓰는 것이다.
    /// 바꾸려면 Current 의 한 줄을 고치고 월드 빌더를 다시 돌린다 (영어 글꼴을 바꾸면 테스트의 영어 글꼴 이름도 함께 고친다).
    /// </summary>
    internal sealed class UiStyle
    {
        private UiStyle()
        {
        }

        /// <summary>지금 쓰는 시안. 사용자 결정 전의 추천안 B (2026-12-13).</summary>
        internal static UiStyle Current => B();

        /// <summary>이 시안의 이름 (보고와 로그용).</summary>
        internal string Name { get; private set; }

        /// <summary>영어의 글꼴 에셋 경로. 한국어는 늘 Jua 다.</summary>
        internal string EnglishFontAssetPath { get; private set; }

        // ---- 글자
        internal Color32 Text { get; private set; }
        internal Color32 TitleText { get; private set; }

        /// <summary>창 위의 곁말 (닫는 법). 본문보다 옅지만 WindowFill 위에서 대비 4.5:1 이상이다 (M10h S8. Line 은 4.3:1 이라 글자로 쓰지 않는다).</summary>
        internal Color32 HintText { get; private set; }
        internal Color32 Background { get; private set; }
        internal Color32 Blocker { get; private set; }

        // ---- 창
        internal Color32 WindowFill { get; private set; }
        internal Color32 Line { get; private set; }
        internal int WindowLine { get; private set; }
        internal int WindowRadius { get; private set; }

        /// <summary>창의 그림자가 아래로 내려가는 거리. 0 이면 그림자가 없다.</summary>
        internal int ShadowOffset { get; private set; }
        internal int ShadowBlur { get; private set; }
        internal Color32 Shadow { get; private set; }

        // ---- 창 안의 판 (줄, 칸)
        internal Color32 PlateFill { get; private set; }
        internal Color32 PlateLine { get; private set; }
        internal int PlateLineWidth { get; private set; }
        internal int SmallRadius { get; private set; }

        // ---- 버튼
        internal int ButtonLine { get; private set; }

        /// <summary>버튼 아래의 입술 높이. 누르면 몸이 이만큼 내려가고 입술이 사라진다.</summary>
        internal int ButtonLip { get; private set; }
        internal Color32 Accent { get; private set; }
        internal Color32 AccentPressed { get; private set; }
        internal Color32 AccentLip { get; private set; }
        internal Color32 AccentText { get; private set; }
        internal Color32 SecondaryFill { get; private set; }
        internal Color32 SecondaryPressed { get; private set; }
        internal Color32 SecondaryLip { get; private set; }
        internal Color32 DisabledFill { get; private set; }
        internal Color32 DisabledLip { get; private set; }
        internal Color32 DisabledLine { get; private set; }
        internal Color32 DisabledText { get; private set; }

        // ---- HUD 와 핫바
        internal Color32 HudFill { get; private set; }
        internal int HudLine { get; private set; }
        internal Color32 BarFill { get; private set; }
        internal Color32 SlotFill { get; private set; }
        internal Color32 SlotLine { get; private set; }
        internal int SlotLineWidth { get; private set; }
        internal Color32 SelectedLine { get; private set; }
        internal int SelectedLineWidth { get; private set; }

        /// <summary>창의 강조 (도감 탭, 고른 언어, 맡은 주민, 고른 출품 칸): 판에 곱하는 색. 판의 바탕이 강조색에 가까워진다.</summary>
        internal Color SelectedTint => Divide(Accent, SecondaryFill);

        /// <summary>축제 결과에서 플레이어의 줄: 판에 곱하는 따뜻한 노랑. 강조색(누르는 것)과 헷갈리지 않게 다르다.</summary>
        internal Color HighlightTint { get; private set; }

        /// <summary>A: 크림 바탕, 갈색 둥근 틀, 부드러운 그림자, 민트 강조 하나. 영어는 LiberationSans 그대로.</summary>
        internal static UiStyle A()
        {
            var brown = new Color32(150, 108, 78, 255);
            return new UiStyle
            {
                Name = "A",
                EnglishFontAssetPath = PlaceholderFonts.EnglishAssetPath,
                Text = new Color32(96, 70, 52, 255),
                TitleText = new Color32(110, 74, 50, 255),
                HintText = new Color32(132, 94, 68, 255),
                Background = new Color32(255, 236, 210, 255),
                Blocker = new Color32(40, 28, 20, 115),
                WindowFill = new Color32(255, 246, 228, 255),
                Line = brown,
                WindowLine = 6,
                WindowRadius = 36,
                ShadowOffset = 9,
                ShadowBlur = 9,
                Shadow = new Color32(60, 40, 20, 80),
                PlateFill = new Color32(255, 251, 240, 255),
                PlateLine = new Color32(232, 214, 190, 255),
                PlateLineWidth = 3,
                SmallRadius = 20,
                ButtonLine = 4,
                ButtonLip = 7,
                Accent = new Color32(150, 214, 186, 255),
                AccentPressed = new Color32(120, 190, 160, 255),
                AccentLip = new Color32(104, 170, 142, 255),
                AccentText = new Color32(52, 92, 74, 255),
                SecondaryFill = new Color32(255, 252, 244, 255),
                SecondaryPressed = new Color32(240, 228, 208, 255),
                SecondaryLip = new Color32(222, 202, 176, 255),
                DisabledFill = new Color32(230, 224, 214, 255),
                DisabledLip = new Color32(204, 196, 184, 255),
                DisabledLine = new Color32(186, 172, 156, 255),
                DisabledText = new Color32(160, 150, 140, 255),
                HudFill = new Color32(255, 246, 228, 235),
                HudLine = 4,
                BarFill = new Color32(255, 246, 228, 220),
                SlotFill = new Color32(255, 252, 244, 255),
                SlotLine = new Color32(222, 202, 176, 255),
                SlotLineWidth = 3,
                SelectedLine = new Color32(92, 170, 136, 255),
                SelectedLineWidth = 7,
                HighlightTint = new Color(1f, 0.92f, 0.66f, 1f),
            };
        }

        /// <summary>B (추천): A 와 같고 영어도 Jua 로 쓴다 (두 언어가 한 글꼴).</summary>
        internal static UiStyle B()
        {
            UiStyle style = A();
            style.Name = "B";
            style.EnglishFontAssetPath = PlaceholderFonts.JuaAssetPath;
            return style;
        }

        /// <summary>C (스티커): 흰 바탕, 굵은 검은 선, 분홍 강조, 그림자 없음. 고양이·소품 그림의 선과 같다. 영어는 LiberationSans.</summary>
        internal static UiStyle C()
        {
            var black = new Color32(30, 30, 30, 255);
            UiStyle style = A();
            style.Name = "C";
            style.Text = new Color32(40, 40, 40, 255);
            style.TitleText = black;
            style.HintText = style.Text;
            style.WindowFill = new Color32(255, 255, 255, 255);
            style.Line = black;
            style.WindowLine = 9;
            style.WindowRadius = 43;
            style.ShadowOffset = 0;
            style.PlateFill = new Color32(255, 248, 250, 255);
            style.PlateLine = black;
            style.PlateLineWidth = 4;
            style.ButtonLine = 6;
            style.Accent = new Color32(255, 182, 200, 255);
            style.AccentPressed = new Color32(240, 150, 175, 255);
            style.AccentLip = black;
            style.AccentText = new Color32(60, 30, 40, 255);
            style.SecondaryFill = new Color32(255, 255, 255, 255);
            style.SecondaryLip = black;
            style.DisabledLip = black;
            style.DisabledLine = new Color32(120, 120, 120, 255);
            style.HudFill = new Color32(255, 255, 255, 240);
            style.HudLine = 6;
            style.BarFill = new Color32(255, 255, 255, 230);
            style.SlotFill = new Color32(255, 255, 255, 255);
            style.SlotLine = black;
            style.SlotLineWidth = 4;
            style.SelectedLine = black;
            style.SelectedLineWidth = 9;
            return style;
        }

        // 곱해서 to 가 되는 색 (from 의 성분이 0 이면 1). 판의 그림이 from 으로 구워져 있어 강조는 색을 곱한다.
        private static Color Divide(Color32 to, Color32 from)
        {
            return new Color(Ratio(to.r, from.r), Ratio(to.g, from.g), Ratio(to.b, from.b), 1f);
        }

        private static float Ratio(byte to, byte from)
        {
            return from == 0 ? 1f : Mathf.Clamp01(to / (float)from);
        }
    }
}
