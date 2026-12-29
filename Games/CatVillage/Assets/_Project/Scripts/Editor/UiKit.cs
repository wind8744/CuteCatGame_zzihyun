using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using static CatGames.CatVillage.Editor.EditorAssetUtil;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// UI 키트의 틀 그림 (M10b S5). 창·판·버튼(켜짐·눌림·꺼짐)·HUD 알약·핫바 칸을 코드로 그린 둥근 사각형으로 만들어
    /// 한 장(ATL_UI.png)에 붙이고 9-slice 스프라이트로 자른다. 손으로 그린 그림이 없고 값은 전부 UiStyle 에서 온다.
    /// 한 장이라 UI 가 한 텍스처로 묶여 그려진다. 같은 스타일이면 같은 바이트다 (두 번 돌려도 같다).
    /// </summary>
    internal static partial class UiKit
    {
        internal const string Folder = PlaceholderWorldBuilder.ProjectRoot + "/Art/UI";
        internal const string SheetPath = Folder + "/ATL_UI.png";

        internal const string Window = "SPR_UI_Window";
        internal const string WindowShadow = "SPR_UI_WindowShadow";
        internal const string Plate = "SPR_UI_Plate";
        internal const string Pill = "SPR_UI_Pill";
        internal const string Bar = "SPR_UI_Bar";
        internal const string Slot = "SPR_UI_Slot";
        internal const string SlotSelected = "SPR_UI_SlotSelected";
        internal const string PrimaryNormal = "SPR_UI_ButtonPrimary_Normal";
        internal const string PrimaryPressed = "SPR_UI_ButtonPrimary_Pressed";
        internal const string SecondaryNormal = "SPR_UI_ButtonSecondary_Normal";
        internal const string SecondaryPressed = "SPR_UI_ButtonSecondary_Pressed";
        internal const string Disabled = "SPR_UI_Button_Disabled";

        /// <summary>접는 핫바의 꺾쇠 (위를 가리킨다. 아래는 돌려서 쓴다).</summary>
        internal const string Chevron = "SPR_UI_Chevron";

        /// <summary>흰 동그라미 (얼굴 틀의 마스크와 바탕, 색을 곱해 쓴다).</summary>
        internal const string Disc = "SPR_UI_Disc";

        /// <summary>동그라미의 테두리 (얼굴 틀의 선).</summary>
        internal const string Ring = "SPR_UI_Ring";

        /// <summary>가는 동그라미 테 (동작 버튼의 눌림 고리, 조이스틱 원판의 테, M10d R2).</summary>
        internal const string ThinRing = "SPR_UI_RingThin";

        /// <summary>동작 버튼의 눌림 고리 (M10d R3: 눌려 줄어든 버튼 테의 약 1.5 배 굵기).</summary>
        internal const string PressRing = "SPR_UI_RingPress";

        /// <summary>조이스틱 원판의 두 겹 테: 바깥 크림, 안쪽 갈색 (M10d R3: 어두운 바닥에서도 같은 색으로 읽힌다).</summary>
        internal const string StickRim = "SPR_UI_StickRim";

        /// <summary>할 일이 없을 때의 동작 버튼 원판: 불투명한 베이지 바탕에 옅은 테 (M10d R3: 비치는 원판은 배경 선이 비쳐 얼룩졌다).</summary>
        internal const string HudDiscIdle = "SPR_UI_HudDiscIdle";

        /// <summary>자물쇠 (지도의 잠긴 지역).</summary>
        internal const string Lock = "SPR_UI_Lock";

        /// <summary>접힌 지도 (HUD 의 지도 버튼).</summary>
        internal const string MapIcon = "SPR_UI_MapIcon";

        /// <summary>HUD 의 칸과 지도 카드의 바탕: 크림 바탕에 버튼과 같은 갈색 테 (9-slice, M10c R2).</summary>
        internal const string HudSlot = "SPR_UI_HudSlot";

        /// <summary>바탕 없이 갈색 테만 (지도 카드의 그림 위에 다시 긋는 테, 9-slice).</summary>
        internal const string HudSlotLine = "SPR_UI_HudSlotLine";

        /// <summary>접힌 핫바 칸의 윗변에 붙는 귀 (아래가 열린 크림색 탭, 갈색 테).</summary>
        internal const string HudTab = "SPR_UI_HudTab";

        /// <summary>HUD 버튼 아래의 크림 원판 (갈색 테).</summary>
        internal const string HudDisc = "SPR_UI_HudDisc";

        /// <summary>가방 (고른 것이 없는 접힌 핫바 칸).</summary>
        internal const string Bag = "SPR_UI_Bag";

        /// <summary>안내의 가리킴: 오른쪽을 가리키는 물방울 핀. 끝에 꺾쇠가 있고 둥근 쪽의 가운데가 그림의 가운데다 (거기를 축으로 돌린다).</summary>
        internal const string GuidePin = "SPR_UI_GuidePin";

        /// <summary>동그라미와 테두리 그림의 지름 (캔버스 단위 = 그림의 px). 이보다 작게 줄여 쓴다.</summary>
        internal const int DiscSize = 128;

        /// <summary>자물쇠 그림의 크기.</summary>
        internal const int LockWidth = 64;
        internal const int LockHeight = 80;

        /// <summary>지도 버튼 그림의 크기 (톱니와 같은 HUD 의 판 높이).</summary>
        internal const int MapIconSize = 84;

        /// <summary>꺾쇠 그림의 크기 (캔버스 단위 = 그림의 px).</summary>
        internal const int ChevronWidth = 44;
        internal const int ChevronHeight = 26;

        /// <summary>핫바 칸의 귀 그림의 크기. 아랫단은 칸의 윗변 뒤로 들어가 칸의 테를 덮는다.</summary>
        internal const int TabWidth = 84;
        internal const int TabHeight = 44;

        /// <summary>HUD 원판의 지름 (핫바 칸과 같은 높이).</summary>
        internal const int HudDiscSize = 120;

        /// <summary>가방 그림의 한 변.</summary>
        internal const int BagSize = 64;

        /// <summary>핀 그림의 크기와, 둥근 쪽의 지름, 그 가운데에서 끝까지의 거리.</summary>
        internal const int GuidePinWidth = 140;
        internal const int GuidePinHeight = 92;
        internal const int GuidePinDisc = 88;
        internal const float GuidePinReach = 68f;

        // 시트의 칸 사이 여백. Bilinear 가 이웃 그림을 섞지 않게 한다.
        private const int Gap = 4;

        // 9-slice 의 가운데(늘어나는 곳)의 한 변.
        private const int Center = 4;

        // 모서리를 재는 여유 (반지름 바깥의 픽셀).
        private const int EdgeSlack = 2;

        // 안티에일리어싱의 한 축 표본 수 (4 × 4).
        private const int Samples = 4;
        private const int SheetWidth = 512;
        private const int PixelsPerUnit = 100;

        /// <summary>스타일대로 시트를 그려 들여온다. 씬보다 먼저 부른다.</summary>
        internal static void Build(UiStyle style)
        {
            EnsureFolder(Folder);
            BuildSheet(SheetPath, CreatePieces(style));
        }

        // 조각들을 한 장에 줄 채우기로 놓고 쓰고 들여온다. 같은 조각이면 같은 바이트다.
        private static void BuildSheet(string path, List<Piece> pieces)
        {
            // 줄 채우기: 왼쪽부터 놓고 넘치면 다음 줄. 텍스처의 아래(y=0)부터 쌓는다.
            int x = Gap;
            int y = Gap;
            int rowHeight = 0;
            var rects = new RectInt[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                if (x + pieces[i].Width + Gap > SheetWidth)
                {
                    x = Gap;
                    y += rowHeight + Gap;
                    rowHeight = 0;
                }

                rects[i] = new RectInt(x, y, pieces[i].Width, pieces[i].Height);
                x += pieces[i].Width + Gap;
                rowHeight = Math.Max(rowHeight, pieces[i].Height);
            }

            int height = Mathf.NextPowerOfTwo(y + rowHeight + Gap);
            var sheet = new Color32[SheetWidth * height];
            for (int i = 0; i < pieces.Count; i++)
            {
                for (int py = 0; py < pieces[i].Height; py++)
                {
                    for (int px = 0; px < pieces[i].Width; px++)
                    {
                        sheet[(rects[i].y + py) * SheetWidth + rects[i].x + px] = pieces[i].Pixels[py * pieces[i].Width + px];
                    }
                }
            }

            WritePngIfChanged(path, sheet, SheetWidth, height);
            Import(path, pieces, rects);
        }

        /// <summary>시트의 스프라이트 하나. 없으면 던진다 (Build 를 먼저 부른다).</summary>
        internal static Sprite Load(string name)
        {
            return LoadFrom(SheetPath, name);
        }

        private static Sprite LoadFrom(string path, string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset is Sprite sprite && sprite.name == name)
                {
                    return sprite;
                }
            }

            throw new InvalidOperationException("[UiKit] 틀 그림이 없다: " + name + " (" + path + ")");
        }

        // ------------------------------------------------------------------ 조각

        private static List<Piece> CreatePieces(UiStyle style)
        {
            var transparent = new Color32(0, 0, 0, 0);
            return new List<Piece>
            {
                Frame(Window, style.WindowFill, style.Line, style.WindowLine, style.WindowRadius),
                ShadowPiece(style),
                Frame(Plate, style.PlateFill, style.PlateLine, style.PlateLineWidth, style.SmallRadius),
                Frame(Pill, style.HudFill, style.Line, style.HudLine, style.SmallRadius),
                Frame(Bar, style.BarFill, style.Line, style.HudLine, style.WindowRadius),
                Frame(Slot, style.SlotFill, style.SlotLine, style.SlotLineWidth, style.SmallRadius),
                Frame(SlotSelected, transparent, style.SelectedLine, style.SelectedLineWidth, style.SmallRadius),
                Button(PrimaryNormal, style, style.Accent, style.AccentLip, style.Line, false),
                Button(PrimaryPressed, style, style.AccentPressed, style.AccentLip, style.Line, true),
                Button(SecondaryNormal, style, style.SecondaryFill, style.SecondaryLip, style.Line, false),
                Button(SecondaryPressed, style, style.SecondaryPressed, style.SecondaryLip, style.Line, true),
                Button(Disabled, style, style.DisabledFill, style.DisabledLip, style.DisabledLine, false),
                ChevronPiece(style),
                DiscPiece(),
                RingPiece(style),
                ThinRingPiece(style),
                PressRingPiece(style),
                StickRimPiece(style),
                LockPiece(style),
                MapIconPiece(style),
                Frame(HudSlot, style.SecondaryFill, style.Line, style.ButtonLine, style.SmallRadius),
                Frame(HudSlotLine, transparent, style.Line, style.ButtonLine, style.SmallRadius),
                TabPiece(style),
                HudDiscPiece(style),
                HudDiscIdlePiece(style),
                BagPiece(style),
                GuidePinPiece(style),
            };
        }

        // 바탕과 선이 있는 둥근 사각형. 가운데가 늘어난다.
        private static Piece Frame(string name, Color32 fill, Color32 line, int lineWidth, int radius)
        {
            int border = radius + EdgeSlack;
            int size = border * 2 + Center;
            Color32[] pixels = RoundedRect(size, size, 0, 0, size, size, radius, lineWidth, fill, line);
            return new Piece(name, size, size, pixels, new Vector4(border, border, border, border));
        }

        // 입술이 있는 버튼. 켜짐: 몸이 위, 아래에 입술. 눌림: 몸이 입술만큼 내려가고 입술이 없다 (위쪽이 빈다).
        private static Piece Button(string name, UiStyle style, Color32 fill, Color32 lip, Color32 line, bool pressed)
        {
            int radius = style.SmallRadius;
            int side = radius + EdgeSlack;
            int vertical = radius + style.ButtonLip + EdgeSlack;
            int width = side * 2 + Center;
            int height = vertical * 2 + Center;
            int bodyHeight = height - style.ButtonLip;

            Color32[] pixels;
            if (pressed)
            {
                pixels = RoundedRect(width, height, 0, 0, width, bodyHeight, radius, style.ButtonLine, fill, line);
            }
            else
            {
                pixels = RoundedRect(width, height, 0, 0, width, bodyHeight, radius, style.ButtonLine, lip, line);
                Color32[] body = RoundedRect(
                    width, height, 0, style.ButtonLip, width, bodyHeight, radius, style.ButtonLine, fill, line);
                Over(body, pixels);
            }

            return new Piece(name, width, height, pixels, new Vector4(side, vertical, side, vertical));
        }

        // 위를 가리키는 꺾쇠 (^). 두 획은 끝이 둥글고 굵기는 핫바의 고른 테와 같다. 늘리지 않는다 (9-slice 없음).
        private static Piece ChevronPiece(UiStyle style)
        {
            int width = ChevronWidth;
            int height = ChevronHeight;
            float half = style.SelectedLineWidth * 0.5f;
            var left = new Vector2(half, half);
            var apex = new Vector2(width * 0.5f, height - half);
            var right = new Vector2(width - half, half);
            Color32 color = style.Line;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < Samples; sy++)
                    {
                        for (int sx = 0; sx < Samples; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / Samples, y + (sy + 0.5f) / Samples);
                            if (SegmentDistance(p, left, apex) <= half || SegmentDistance(p, apex, right) <= half)
                            {
                                hits++;
                            }
                        }
                    }

                    if (hits > 0)
                    {
                        float coverage = hits / (float)(Samples * Samples);
                        pixels[y * width + x] = new Color32(color.r, color.g, color.b, (byte)Mathf.RoundToInt(color.a * coverage));
                    }
                }
            }

            return new Piece(Chevron, width, height, pixels, Vector4.zero);
        }

        // ---- 지도 (M10c S6)

        // 자물쇠의 몸통(아래)과 고리(위). 길이는 그림의 px 이다.
        private const float LockBodyInset = 4f;
        private const float LockBodyHeight = 46f;
        private const float LockBodyRadius = 10f;
        private const float LockShackleOuter = 21f;
        private const float LockShackleInner = 12f;
        private const float LockHoleY = 26f;
        private const float LockHoleRadius = 6f;
        private const float LockHoleHalfWidth = 3f;
        private const float LockHoleBottom = 12f;

        // 자물쇠와 얼굴 테의 선 굵기 (그림의 px). 잠긴 카드 위에서, 작게 줄인 얼굴 둘레에서도 진하게 보이는 굵기다 (M10c R2).
        private const float LockLineWidth = 6f;
        private const float RingLineWidth = 12f;
        private const float ThinRingLineWidth = 5f;

        // 눌림 고리의 굵기 (지름 DiscSize 그림의 px). 고리는 버튼 그림(208)보다 사방 16 큰 240 으로 놓인다 (M10d R3 측정, SE 가로 화면의 가로 가운데 줄):
        // 눌려 0.9 로 줄어든 버튼 테가 약 4 px 일 때 R2 의 고리(5 px 그림)는 약 7 px 로 1.75 배였다. 4.3 px 그림이면 약 6 px, 테의 약 1.5 배다.
        private const float PressRingLineWidth = 4.3f;

        // 조이스틱 원판의 두 겹 테 (지름 DiscSize 그림의 px): 바깥 크림 띠와 그 안의 갈색 띠.
        private const float StickRimCreamWidth = 3f;
        private const float StickRimLineWidth = 3.5f;

        // 할 일이 없을 때의 원판: 크림보다 한 톤 짙은 베이지 바탕과 옅은 갈색 테.
        private static readonly Color32 s_idleFill = new Color32(246, 238, 224, 255);
        private static readonly Color32 s_idleLine = new Color32(206, 182, 156, 255);

        // 접힌 지도: 세로 접힌 판 셋. 접힌 선(x)마다 아랫변과 윗변의 높이가 번갈아 내려간다. 핀은 가운데 판 위다.
        private static readonly float[] s_mapFoldX = { 6f, 30f, 54f, 78f };
        private static readonly float[] s_mapFoldBottom = { 16f, 8f, 16f, 8f };
        private static readonly float[] s_mapFoldTop = { 74f, 66f, 74f, 66f };
        private const float MapPinX = 42f;
        private const float MapPinY = 46f;
        private const float MapPinRadius = 11f;
        private const float MapPinDotRadius = 4f;
        private const float IconLineWidth = 4f;
        private static readonly Color32 s_mapPanelLight = new Color32(255, 248, 232, 255);
        private static readonly Color32 s_mapPin = new Color32(238, 112, 112, 255);
        private static readonly Color32 s_white = new Color32(255, 255, 255, 255);

        private static Piece DiscPiece()
        {
            float r = DiscSize * 0.5f;
            var center = new Vector2(r, r);
            Color32[] pixels = Paint(DiscSize, DiscSize, p => Vector2.Distance(p, center) <= r ? s_white : default);
            return new Piece(Disc, DiscSize, DiscSize, pixels, Vector4.zero);
        }

        private static Piece RingPiece(UiStyle style)
        {
            float r = DiscSize * 0.5f;
            var center = new Vector2(r, r);
            Color32 line = style.Line;
            Color32[] pixels = Paint(DiscSize, DiscSize, p =>
            {
                float d = Vector2.Distance(p, center);
                return d <= r && d >= r - RingLineWidth ? line : default;
            });
            return new Piece(Ring, DiscSize, DiscSize, pixels, Vector4.zero);
        }

        private static Piece ThinRingPiece(UiStyle style)
        {
            float r = DiscSize * 0.5f;
            var center = new Vector2(r, r);
            Color32 line = style.Line;
            Color32[] pixels = Paint(DiscSize, DiscSize, p =>
            {
                float d = Vector2.Distance(p, center);
                return d <= r && d >= r - ThinRingLineWidth ? line : default;
            });
            return new Piece(ThinRing, DiscSize, DiscSize, pixels, Vector4.zero);
        }

        private static Piece PressRingPiece(UiStyle style)
        {
            return RingWithWidth(PressRing, style.Line, PressRingLineWidth);
        }

        // 바깥 크림 띠, 안쪽 갈색 띠. 가운데는 비어 원판 그림(Disc)이 비친다.
        private static Piece StickRimPiece(UiStyle style)
        {
            float r = DiscSize * 0.5f;
            var center = new Vector2(r, r);
            Color32 cream = style.SecondaryFill;
            Color32 line = style.Line;
            Color32[] pixels = Paint(DiscSize, DiscSize, p =>
            {
                float d = Vector2.Distance(p, center);
                if (d > r || d < r - StickRimCreamWidth - StickRimLineWidth)
                {
                    return default;
                }

                return d >= r - StickRimCreamWidth ? cream : line;
            });
            return new Piece(StickRim, DiscSize, DiscSize, pixels, Vector4.zero);
        }

        private static Piece RingWithWidth(string name, Color32 line, float width)
        {
            float r = DiscSize * 0.5f;
            var center = new Vector2(r, r);
            Color32[] pixels = Paint(DiscSize, DiscSize, p =>
            {
                float d = Vector2.Distance(p, center);
                return d <= r && d >= r - width ? line : default;
            });
            return new Piece(name, DiscSize, DiscSize, pixels, Vector4.zero);
        }

        // 크림색 몸통과 고리, 갈색 선과 열쇠 구멍. 회색으로 덮인 카드 위에서 또렷하다.
        private static Piece LockPiece(UiStyle style)
        {
            Color32 line = style.Line;
            Color32 fill = style.SecondaryFill;
            float lineWidth = LockLineWidth;
            var bodyCenter = new Vector2(LockWidth * 0.5f, LockBodyHeight * 0.5f);
            var bodyHalf = new Vector2(LockWidth * 0.5f - LockBodyInset, LockBodyHeight * 0.5f);
            var shackleCenter = new Vector2(LockWidth * 0.5f, LockBodyHeight);
            Color32[] pixels = Paint(LockWidth, LockHeight, p =>
            {
                float body = RoundedBoxDistance(p - bodyCenter, bodyHalf, LockBodyRadius);
                if (body <= 0f)
                {
                    bool hole = Vector2.Distance(p, new Vector2(bodyCenter.x, LockHoleY)) <= LockHoleRadius
                        || (Mathf.Abs(p.x - bodyCenter.x) <= LockHoleHalfWidth && p.y >= LockHoleBottom && p.y <= LockHoleY);
                    return body > -lineWidth || hole ? line : fill;
                }

                // 고리: 몸통 위의 반원 띠. 아래쪽 다리는 몸통 속으로 들어간다.
                float d = Vector2.Distance(p, shackleCenter);
                bool above = p.y >= shackleCenter.y;
                bool leg = !above && Mathf.Abs(Mathf.Abs(p.x - shackleCenter.x) - (LockShackleOuter + LockShackleInner) * 0.5f)
                    <= (LockShackleOuter - LockShackleInner) * 0.5f;
                if ((above && d <= LockShackleOuter && d >= LockShackleInner) || leg)
                {
                    float edge = above
                        ? Mathf.Min(LockShackleOuter - d, d - LockShackleInner)
                        : (LockShackleOuter - LockShackleInner) * 0.5f
                            - Mathf.Abs(Mathf.Abs(p.x - shackleCenter.x) - (LockShackleOuter + LockShackleInner) * 0.5f);
                    return edge < lineWidth ? line : fill;
                }

                return default;
            });
            return new Piece(Lock, LockWidth, LockHeight, pixels, Vector4.zero);
        }

        // 세 판으로 접힌 지도와 가운데의 핀. 겉선은 HUD 테와 같은 갈색이다.
        private static Piece MapIconPiece(UiStyle style)
        {
            Color32 accent = style.Accent;

            // 겉선은 HUD 의 갈색 테와 같다 (M10d R2: 짙은 선이 크림 원판 위에서 혼자 튀었다).
            Color32 iconLine = style.Line;
            var pin = new Vector2(MapPinX, MapPinY);
            Color32[] pixels = Paint(MapIconSize, MapIconSize, p =>
            {
                float pinDistance = Vector2.Distance(p, pin);
                if (pinDistance <= MapPinRadius)
                {
                    if (pinDistance <= MapPinDotRadius)
                    {
                        return s_white;
                    }

                    return pinDistance > MapPinRadius - IconLineWidth ? iconLine : s_mapPin;
                }

                for (int i = 0; i < s_mapFoldX.Length - 1; i++)
                {
                    float inside = PanelDistance(p, i);
                    if (inside >= 0f)
                    {
                        if (inside < IconLineWidth)
                        {
                            return iconLine;
                        }

                        return i % 2 == 0 ? accent : s_mapPanelLight;
                    }
                }

                return default;
            });
            return new Piece(MapIcon, MapIconSize, MapIconSize, pixels, Vector4.zero);
        }

        // ---- HUD 의 칸, 귀, 원판, 가방 (M10c R2)

        // 귀의 위 모서리 반지름 (그림의 px).
        private const int TabRadius = 16;

        // 가방: 몸통(둥근 사각형), 덮개의 아랫선, 손잡이(반원 띠), 여밈 단추. 길이는 그림의 px 이고 원점은 왼쪽 아래다.
        private const float BagBodyLeft = 8f;
        private const float BagBodyBottom = 4f;
        private const float BagBodyRight = 56f;
        private const float BagBodyTop = 46f;
        private const float BagBodyRadius = 12f;
        private const float BagFlapY = 30f;
        private const float BagHandleY = 46f;
        private const float BagHandleOuter = 15f;
        private const float BagHandleInner = 9f;
        private const float BagButtonY = 30f;
        private const float BagButtonRadius = 5f;
        private static readonly Color32 s_bagBody = new Color32(246, 206, 150, 255);
        private static readonly Color32 s_bagFlap = new Color32(232, 178, 118, 255);

        // 아래가 열린 탭: 위 두 모서리만 둥글고, 왼·위·오른변에만 테가 있다. 아래로 반지름만큼 넘친 둥근 사각형을 그림의 아랫변이 자른다.
        private static Piece TabPiece(UiStyle style)
        {
            int below = TabRadius * 2;
            Color32[] pixels = RoundedRect(
                TabWidth, TabHeight, 0, -below, TabWidth, TabHeight + below, TabRadius, style.ButtonLine, style.SecondaryFill, style.Line);
            return new Piece(HudTab, TabWidth, TabHeight, pixels, Vector4.zero);
        }

        // 핀의 바탕 (M10f 고침 6, 추천안. 답 기다림): 옅은 민트. 노란 바탕에서는 달이 묻히고 풀밭에서 동전으로 보였고, 크림은 누르는 버튼과 같다.
        // 되돌리려면 이 값을 (255, 222, 133) 으로 바꾸고 빌더를 돌린다.
        private static readonly Color32 s_guidePinFill = new Color32(196, 240, 224, 255);
        private const float GuidePinTipRadius = 19f;
        private const float GuidePinChevronWidth = 6f;

        // 크고 작은 두 원을 접선으로 이은 물방울. 꺾쇠는 작은 원 안이다: 원판에 잘리지 않는다.
        private static Piece GuidePinPiece(UiStyle style)
        {
            const float Radius = GuidePinDisc * 0.5f;
            const float TipAt = GuidePinReach - GuidePinTipRadius;
            const float Slope = (Radius - GuidePinTipRadius) / TipAt;
            float run = Mathf.Sqrt(1f - Slope * Slope);
            var center = new Vector2(GuidePinWidth * 0.5f, GuidePinHeight * 0.5f);
            var apex = new Vector2(56f, 0f);
            var foot = new Vector2(46f, 10f);
            Color32 line = style.Line;
            float lineWidth = style.ButtonLine;
            Color32[] pixels = Paint(GuidePinWidth, GuidePinHeight, p =>
            {
                // 위아래가 같은 모양이라 위쪽만 잰다.
                var q = new Vector2(p.x - center.x, Mathf.Abs(p.y - center.y));
                float along = q.x * run - q.y * Slope;
                float d = along < 0f ? q.magnitude - Radius
                    : along > run * TipAt ? Vector2.Distance(q, new Vector2(TipAt, 0f)) - GuidePinTipRadius
                    : q.x * Slope + q.y * run - Radius;
                if (d > 0f)
                {
                    return default;
                }

                return d > -lineWidth || SegmentDistance(q, foot, apex) <= GuidePinChevronWidth * 0.5f ? line : s_guidePinFill;
            });
            return new Piece(GuidePin, GuidePinWidth, GuidePinHeight, pixels, Vector4.zero);
        }

        // 크림 원판과 갈색 테. 늘리지 않는다 (HudDiscSize 그대로 놓는다).
        private static Piece HudDiscPiece(UiStyle style)
        {
            float r = HudDiscSize * 0.5f;
            var center = new Vector2(r, r);
            Color32 fill = style.SecondaryFill;
            Color32 line = style.Line;
            float lineWidth = style.ButtonLine;
            Color32[] pixels = Paint(HudDiscSize, HudDiscSize, p =>
            {
                float d = Vector2.Distance(p, center);
                if (d > r)
                {
                    return default;
                }

                return d >= r - lineWidth ? line : fill;
            });
            return new Piece(HudDisc, HudDiscSize, HudDiscSize, pixels, Vector4.zero);
        }

        // 할 일이 없을 때의 원판: HudDisc 와 같은 크기·테 굵기, 불투명한 베이지 바탕과 옅은 테.
        private static Piece HudDiscIdlePiece(UiStyle style)
        {
            float r = HudDiscSize * 0.5f;
            var center = new Vector2(r, r);
            float lineWidth = style.ButtonLine;
            Color32[] pixels = Paint(HudDiscSize, HudDiscSize, p =>
            {
                float d = Vector2.Distance(p, center);
                if (d > r)
                {
                    return default;
                }

                return d >= r - lineWidth ? s_idleLine : s_idleFill;
            });
            return new Piece(HudDiscIdle, HudDiscSize, HudDiscSize, pixels, Vector4.zero);
        }

        // 손잡이가 달린 가방. 몸통은 살구색, 덮개는 조금 짙고, 선은 버튼의 갈색 테와 같다.
        private static Piece BagPiece(UiStyle style)
        {
            Color32 line = style.Line;
            float lineWidth = style.ButtonLine;
            var bodyCenter = new Vector2((BagBodyLeft + BagBodyRight) * 0.5f, (BagBodyBottom + BagBodyTop) * 0.5f);
            var bodyHalf = new Vector2((BagBodyRight - BagBodyLeft) * 0.5f, (BagBodyTop - BagBodyBottom) * 0.5f);
            var handleCenter = new Vector2(BagSize * 0.5f, BagHandleY);
            var buttonCenter = new Vector2(BagSize * 0.5f, BagButtonY);
            Color32[] pixels = Paint(BagSize, BagSize, p =>
            {
                float body = RoundedBoxDistance(p - bodyCenter, bodyHalf, BagBodyRadius);
                if (body <= 0f)
                {
                    if (body > -lineWidth || Vector2.Distance(p, buttonCenter) <= BagButtonRadius)
                    {
                        return line;
                    }

                    if (Mathf.Abs(p.y - BagFlapY) <= lineWidth * 0.5f)
                    {
                        return line;
                    }

                    return p.y > BagFlapY ? s_bagFlap : s_bagBody;
                }

                // 손잡이: 몸통 위의 반원 띠. 선만으로 그린다 (속이 빈 고리).
                float d = Vector2.Distance(p, handleCenter);
                if (p.y >= handleCenter.y && d <= BagHandleOuter && d >= BagHandleInner)
                {
                    return line;
                }

                return default;
            });
            return new Piece(Bag, BagSize, BagSize, pixels, Vector4.zero);
        }

        // 판 i 안쪽으로의 거리 (밖이면 음수). 판은 볼록한 사각형이라 네 변까지의 거리 가운데 가장 작은 것이다.
        private static float PanelDistance(Vector2 p, int i)
        {
            var a = new Vector2(s_mapFoldX[i], s_mapFoldBottom[i]);
            var b = new Vector2(s_mapFoldX[i + 1], s_mapFoldBottom[i + 1]);
            var c = new Vector2(s_mapFoldX[i + 1], s_mapFoldTop[i + 1]);
            var d = new Vector2(s_mapFoldX[i], s_mapFoldTop[i]);
            return Mathf.Min(Mathf.Min(EdgeDistance(p, a, b), EdgeDistance(p, b, c)), Mathf.Min(EdgeDistance(p, c, d), EdgeDistance(p, d, a)));
        }

        // 반시계 방향 변 ab 의 왼쪽(안쪽)으로의 거리.
        private static float EdgeDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 edge = (b - a).normalized;
            Vector2 offset = p - a;
            return edge.x * offset.y - edge.y * offset.x;
        }

        // 가운데가 원점인 둥근 사각형까지의 부호 있는 거리 (안이 음수).
        private static float RoundedBoxDistance(Vector2 p, Vector2 half, float radius)
        {
            float qx = Mathf.Abs(p.x) - (half.x - radius);
            float qy = Mathf.Abs(p.y) - (half.y - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        // 픽셀마다 Samples × Samples 점의 색을 평균한다 (알파를 곱한 채로). 점의 좌표는 그림의 px, 원점은 왼쪽 아래다.
        internal static Color32[] Paint(int width, int height, Func<Vector2, Color32> sample)
        {
            var pixels = new Color32[width * height];
            int count = Samples * Samples;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float r = 0f;
                    float g = 0f;
                    float b = 0f;
                    float a = 0f;
                    for (int sy = 0; sy < Samples; sy++)
                    {
                        for (int sx = 0; sx < Samples; sx++)
                        {
                            Color32 c = sample(new Vector2(x + (sx + 0.5f) / Samples, y + (sy + 0.5f) / Samples));
                            float weight = c.a / 255f;
                            r += c.r * weight;
                            g += c.g * weight;
                            b += c.b * weight;
                            a += weight;
                        }
                    }

                    if (a <= 0f)
                    {
                        continue;
                    }

                    pixels[y * width + x] = new Color32(
                        (byte)Mathf.RoundToInt(r / a),
                        (byte)Mathf.RoundToInt(g / a),
                        (byte)Mathf.RoundToInt(b / a),
                        (byte)Mathf.RoundToInt(a / count * 255f));
                }
            }

            return pixels;
        }

        // 점 p 에서 선분 ab 까지의 거리.
        internal static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // 창 뒤에 까는 흐린 그림자. 창과 같은 모양을 흐리게 한 것이고 사방에 흐림만큼의 여백이 있다 (창보다 그만큼 크게 놓는다).
        private static Piece ShadowPiece(UiStyle style)
        {
            int margin = ShadowMargin(style);
            int radius = style.WindowRadius;
            int border = margin + radius + EdgeSlack;
            int size = border * 2 + Center;
            var mask = new float[size * size];
            float half = (size - margin * 2) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    mask[y * size + x] = Coverage(x, y, size * 0.5f, size * 0.5f, half, half, radius, 0f);
                }
            }

            if (style.ShadowBlur > 0)
            {
                mask = Blur(mask, size, size, style.ShadowBlur * 0.5f);
            }

            var pixels = new Color32[size * size];
            Color32 color = style.Shadow;
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(color.r, color.g, color.b, (byte)Mathf.RoundToInt(color.a * mask[i]));
            }

            return new Piece(WindowShadow, size, size, pixels, new Vector4(border, border, border, border));
        }

        /// <summary>그림자 그림이 창보다 사방으로 큰 정도 (캔버스 단위).</summary>
        internal static int ShadowMargin(UiStyle style)
        {
            return style.ShadowBlur * 2;
        }

        // ------------------------------------------------------------------ 그리기

        // (left, bottom) 에서 w × h 인 둥근 사각형을 그린 캔버스. 선은 안쪽으로 lineWidth.
        private static Color32[] RoundedRect(
            int canvasWidth, int canvasHeight, int left, int bottom, int w, int h, int radius, int lineWidth,
            Color32 fill, Color32 line)
        {
            var pixels = new Color32[canvasWidth * canvasHeight];
            float cx = left + w * 0.5f;
            float cy = bottom + h * 0.5f;
            float hx = w * 0.5f;
            float hy = h * 0.5f;
            for (int y = 0; y < canvasHeight; y++)
            {
                for (int x = 0; x < canvasWidth; x++)
                {
                    float outer = Coverage(x, y, cx, cy, hx, hy, radius, 0f);
                    if (outer <= 0f)
                    {
                        continue;
                    }

                    float inner = Coverage(x, y, cx, cy, hx, hy, radius, lineWidth);
                    float fillAlpha = fill.a / 255f * inner;
                    float lineAlpha = line.a / 255f * (outer - inner);
                    float alpha = fillAlpha + lineAlpha;
                    if (alpha <= 0f)
                    {
                        continue;
                    }

                    pixels[y * canvasWidth + x] = new Color32(
                        Mix(fill.r, fillAlpha, line.r, lineAlpha, alpha),
                        Mix(fill.g, fillAlpha, line.g, lineAlpha, alpha),
                        Mix(fill.b, fillAlpha, line.b, lineAlpha, alpha),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            return pixels;
        }

        private static byte Mix(byte a, float aWeight, byte b, float bWeight, float total)
        {
            return (byte)Mathf.RoundToInt((a * aWeight + b * bWeight) / total);
        }

        // 픽셀 (x, y) 가 둥근 사각형(가운데 cx, cy / 반 크기 hx, hy / 반지름 r)을 안쪽으로 inset 만큼 줄인 것에 덮이는 비율.
        private static float Coverage(int x, int y, float cx, float cy, float hx, float hy, float r, float inset)
        {
            float ihx = hx - inset;
            float ihy = hy - inset;
            float ir = Mathf.Max(0f, r - inset);
            if (ihx <= 0f || ihy <= 0f)
            {
                return 0f;
            }

            int hits = 0;
            for (int sy = 0; sy < Samples; sy++)
            {
                for (int sx = 0; sx < Samples; sx++)
                {
                    float px = x + (sx + 0.5f) / Samples - cx;
                    float py = y + (sy + 0.5f) / Samples - cy;
                    float qx = Mathf.Abs(px) - (ihx - ir);
                    float qy = Mathf.Abs(py) - (ihy - ir);
                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - ir;
                    if (distance <= 0f)
                    {
                        hits++;
                    }
                }
            }

            return hits / (float)(Samples * Samples);
        }

        // 위(top)를 아래(bottom) 위에 얹는다 (알파 합성). bottom 을 고친다.
        private static void Over(Color32[] top, Color32[] bottom)
        {
            for (int i = 0; i < top.Length; i++)
            {
                float ta = top[i].a / 255f;
                if (ta <= 0f)
                {
                    continue;
                }

                float ba = bottom[i].a / 255f * (1f - ta);
                float alpha = ta + ba;
                bottom[i] = new Color32(
                    Mix(top[i].r, ta, bottom[i].r, ba, alpha),
                    Mix(top[i].g, ta, bottom[i].g, ba, alpha),
                    Mix(top[i].b, ta, bottom[i].b, ba, alpha),
                    (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        // 가우스 흐림 (가로, 세로 따로). 가장자리 밖은 0 이다.
        private static float[] Blur(float[] source, int width, int height, float sigma)
        {
            int radius = Mathf.CeilToInt(sigma * 3f);
            var kernel = new float[radius * 2 + 1];
            float sum = 0f;
            for (int i = -radius; i <= radius; i++)
            {
                kernel[i + radius] = Mathf.Exp(-(i * i) / (2f * sigma * sigma));
                sum += kernel[i + radius];
            }

            for (int i = 0; i < kernel.Length; i++)
            {
                kernel[i] /= sum;
            }

            var horizontal = new float[source.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float value = 0f;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int sx = x + k;
                        if (sx >= 0 && sx < width)
                        {
                            value += source[y * width + sx] * kernel[k + radius];
                        }
                    }

                    horizontal[y * width + x] = value;
                }
            }

            var result = new float[source.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float value = 0f;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int sy = y + k;
                        if (sy >= 0 && sy < height)
                        {
                            value += horizontal[sy * width + x] * kernel[k + radius];
                        }
                    }

                    result[y * width + x] = value;
                }
            }

            return result;
        }

        // ------------------------------------------------------------------ 파일과 들여오기

        private static void WritePngIfChanged(string path, Color32[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                byte[] bytes = texture.EncodeToPNG();
                if (File.Exists(path) && SameBytes(File.ReadAllBytes(path), bytes))
                {
                    return;
                }

                File.WriteAllBytes(path, bytes);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static void Import(string path, List<Piece> pieces, RectInt[] rects)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);

            // 틀은 작은 한 장이라 압축하지 않는다 (선과 둥근 모서리가 블록 압축에 번진다).
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            var spriteRects = new SpriteRect[pieces.Count];
            var pairs = new List<SpriteNameFileIdPair>();
            for (int i = 0; i < pieces.Count; i++)
            {
                // 스프라이트의 id 를 이름에서 정한다. 다시 만들어도 같은 id 라 씬의 참조가 그대로다.
                GUID id = StableId(pieces[i].Name);
                spriteRects[i] = new SpriteRect
                {
                    name = pieces[i].Name,
                    spriteID = id,
                    rect = new Rect(rects[i].x, rects[i].y, rects[i].width, rects[i].height),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = pieces[i].Border,
                };
                pairs.Add(new SpriteNameFileIdPair(pieces[i].Name, id));
            }

            provider.SetSpriteRects(spriteRects);
            var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
        }

        private static GUID StableId(string name)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(name));
                var hex = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                {
                    hex.Append(value.ToString("x2"));
                }

                return new GUID(hex.ToString());
            }
        }

        private readonly struct Piece
        {
            internal Piece(string name, int width, int height, Color32[] pixels, Vector4 border)
            {
                Name = name;
                Width = width;
                Height = height;
                Pixels = pixels;
                Border = border;
            }

            internal string Name { get; }
            internal int Width { get; }
            internal int Height { get; }
            internal Color32[] Pixels { get; }

            // 9-slice 의 왼, 아래, 오른, 위 (Unity 의 순서).
            internal Vector4 Border { get; }
        }
    }
}
