using UnityEngine;
using System.IO;

namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// Bộ sinh Sprite và Texture Sci-Fi độ nét cao mô phỏng phong cách Marvel's Spider-Man Circuit Minigame:
    /// - Khối bát giác (Octagon Plates) viền kim loại vát cạnh, có ốc vít 4 góc và vân vi mạch PCB.
    /// - Ổ cắm mờ (Ghost Blueprint Sockets) dạng lưới hologram.
    /// - Rãnh mạch điện (Dual-rail PCB Traces) theo bitmask 16 cổng: Đảm bảo 100% hướng dây dẫn chuẩn xác tuyệt đối!
    /// - Mũi tên định hướng dòng chảy >> (Flow Chevrons).
    /// - Huy hiệu biến áp tròn (Modifier Dial Badge) với vòng kim loại và LED halo.
    /// - Mô-đun nguồn pin [ ⚡ ] có tia sét đặc rực sáng và chip vi xử lý đích.
    /// </summary>
    public static class CircuitProceduralTextures
    {
        private static Sprite _octagonPlate;
        private static Sprite _ghostSocket;
        private static readonly Sprite[] _wireSpritesByPorts = new Sprite[16];
        private static Sprite _flowArrow;
        private static Sprite _modifierDial;
        private static Sprite _batterySource;
        private static Sprite _microchipTarget;
        private static Sprite _bracketBox;
        private static Sprite _ledSegment;

        public static Sprite GetOctagonPlate() => _octagonPlate ??= CreateOctagonPlateSprite();
        public static Sprite GetGhostSocket() => _ghostSocket ??= CreateGhostSocketSprite();
        public static Sprite GetFlowArrow() => _flowArrow ??= CreateFlowArrowSprite();
        public static Sprite GetModifierDial() => _modifierDial ??= CreateModifierDialSprite();
        public static Sprite GetBatterySource() => _batterySource ??= CreateBatterySourceSprite();
        public static Sprite GetMicrochipTarget() => _microchipTarget ??= CreateMicrochipTargetSprite();
        public static Sprite GetBracketBox() => _bracketBox ??= CreateBracketBoxSprite();
        public static Sprite GetLedSegment() => _ledSegment ??= CreateLedSegmentSprite();

        /// <summary>
        /// Lấy hình ảnh rãnh mạch điện chuẩn xác tuyệt đối theo Bitmask cổng kết nối (0..15).
        /// Khắc phục 100% lỗi sai hướng do góc xoay hoặc custom ports gây ra!
        /// </summary>
        public static Sprite GetWireSpriteForPorts(byte ports)
        {
            byte key = (byte)(ports & 0x0F);
            return _wireSpritesByPorts[key] ??= CreateWireSpriteForPorts(key);
        }

        // Tương thích ngược với các lệnh gọi cũ
        public static Sprite GetWireStraight() => GetWireSpriteForPorts((byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_DOWN));
        public static Sprite GetWireCorner() => GetWireSpriteForPorts((byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT));
        public static Sprite GetWireTJunction() => GetWireSpriteForPorts((byte)(CircuitBitmask.PORT_UP | CircuitBitmask.PORT_RIGHT | CircuitBitmask.PORT_DOWN));
        public static Sprite GetWireCross() => GetWireSpriteForPorts(CircuitBitmask.PORT_ALL);

        // ──────────────────────────────────────────────────────────────────────────
        // 1. OCTAGON PLATE (Tấm Mạch Bát Giác Phong Cách Spider-Man)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateOctagonPlateSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color baseColor = new Color(0.05f, 0.09f, 0.13f, 0.98f);    // Nền kim loại xanh đen
            Color innerColor = new Color(0.08f, 0.13f, 0.19f, 1f);
            Color borderColor = new Color(0.18f, 0.36f, 0.48f, 1f);   // Viền xanh xám kỹ thuật
            Color screwColor = new Color(0.35f, 0.65f, 0.85f, 1f);    // Ốc vít màu thép sáng
            Color pcbTraceColor = new Color(0.12f, 0.22f, 0.30f, 0.7f); // Vân vi mạch

            int cut = 22;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (x < cut && y >= size - cut && (cut - x) + (y - (size - 1 - cut)) > cut) { tex.SetPixel(x, y, clear); continue; }
                    if (x >= size - cut && y >= size - cut && (x - (size - 1 - cut)) + (y - (size - 1 - cut)) > cut) { tex.SetPixel(x, y, clear); continue; }
                    if (x < cut && y < cut && (cut - x) + (cut - y) > cut) { tex.SetPixel(x, y, clear); continue; }
                    if (x >= size - cut && y < cut && (x - (size - 1 - cut)) + (cut - y) > cut) { tex.SetPixel(x, y, clear); continue; }

                    bool isBorder = x <= 2 || x >= size - 3 || y <= 2 || y >= size - 3
                        || (x < cut && y >= size - cut && (cut - x) + (y - (size - 1 - cut)) >= cut - 2)
                        || (x >= size - cut && y >= size - cut && (x - (size - 1 - cut)) + (y - (size - 1 - cut)) >= cut - 2)
                        || (x < cut && y < cut && (cut - x) + (cut - y) >= cut - 2)
                        || (x >= size - cut && y < cut && (x - (size - 1 - cut)) + (cut - y) >= cut - 2);

                    if (isBorder)
                    {
                        tex.SetPixel(x, y, borderColor);
                    }
                    else
                    {
                        float distCenter = Vector2.Distance(new Vector2(x, y), new Vector2(size * 0.5f, size * 0.5f));
                        Color c = Color.Lerp(innerColor, baseColor, distCenter / (size * 0.7f));

                        if ((x == 32 || x == 96) && y > 24 && y < 104) c = pcbTraceColor;
                        if ((y == 32 || y == 96) && x > 24 && x < 104) c = pcbTraceColor;

                        tex.SetPixel(x, y, c);
                    }
                }
            }

            DrawScrew(tex, 20, 20, screwColor);
            DrawScrew(tex, size - 21, 20, screwColor);
            DrawScrew(tex, 20, size - 21, screwColor);
            DrawScrew(tex, size - 21, size - 21, screwColor);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 2. GHOST SOCKET (Ổ Cắm Trống Dạng Hologram Blueprint)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateGhostSocketSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color ghostBg = new Color(0.04f, 0.07f, 0.10f, 0.40f);
            Color ghostBorder = new Color(0.12f, 0.28f, 0.38f, 0.65f);
            Color crosshairColor = new Color(0.15f, 0.35f, 0.45f, 0.45f);

            int cut = 22;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (x < cut && y >= size - cut && (cut - x) + (y - (size - 1 - cut)) > cut) { tex.SetPixel(x, y, clear); continue; }
                    if (x >= size - cut && y >= size - cut && (x - (size - 1 - cut)) + (y - (size - 1 - cut)) > cut) { tex.SetPixel(x, y, clear); continue; }
                    if (x < cut && y < cut && (cut - x) + (cut - y) > cut) { tex.SetPixel(x, y, clear); continue; }
                    if (x >= size - cut && y < cut && (x - (size - 1 - cut)) + (cut - y) > cut) { tex.SetPixel(x, y, clear); continue; }

                    bool isBorder = x <= 1 || x >= size - 2 || y <= 1 || y >= size - 2
                        || (x < cut && y >= size - cut && (cut - x) + (y - (size - 1 - cut)) >= cut - 1)
                        || (x >= size - cut && y >= size - cut && (x - (size - 1 - cut)) + (y - (size - 1 - cut)) >= cut - 1)
                        || (x < cut && y < cut && (cut - x) + (cut - y) >= cut - 1)
                        || (x >= size - cut && y < cut && (x - (size - 1 - cut)) + (cut - y) >= cut - 1);

                    if (isBorder)
                    {
                        tex.SetPixel(x, y, ghostBorder);
                    }
                    else
                    {
                        bool isCross = (Mathf.Abs(x - size / 2) <= 1 && Mathf.Abs(y - size / 2) <= 12)
                                    || (Mathf.Abs(y - size / 2) <= 1 && Mathf.Abs(x - size / 2) <= 12);
                        tex.SetPixel(x, y, isCross ? crosshairColor : ghostBg);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 3. WIRE SPRITE FOR EXACT PORTS BITMASK (0..15)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateWireSpriteForPorts(byte ports)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color railBorder = new Color(0.20f, 0.45f, 0.60f, 1f);     // Đường ray kim loại viền ngoài
            Color channelBed = new Color(0.04f, 0.08f, 0.12f, 0.95f);  // Lòng rãnh dẫn
            Color coreGlow = Color.white;                             // Lõi sáng trắng để tint màu neon

            bool hasUp = (ports & CircuitBitmask.PORT_UP) != 0;
            bool hasRight = (ports & CircuitBitmask.PORT_RIGHT) != 0;
            bool hasDown = (ports & CircuitBitmask.PORT_DOWN) != 0;
            bool hasLeft = (ports & CircuitBitmask.PORT_LEFT) != 0;
            int portCount = (hasUp ? 1 : 0) + (hasRight ? 1 : 0) + (hasDown ? 1 : 0) + (hasLeft ? 1 : 0);

            if (portCount == 0)
            {
                // Không có cổng nào -> trong suốt
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        tex.SetPixel(x, y, clear);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Abs(x - 64);
                    int dy = Mathf.Abs(y - 64);

                    bool inUp = hasUp && dx <= 18 && y >= 64;
                    bool inRight = hasRight && dy <= 18 && x >= 64;
                    bool inDown = hasDown && dx <= 18 && y <= 64;
                    bool inLeft = hasLeft && dy <= 18 && x <= 64;
                    bool inCenter = portCount >= 2 && (dx <= 18 && dy <= 18);

                    if (!inUp && !inRight && !inDown && !inLeft && !inCenter)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    // 1. Kiểm tra Lõi Dẫn Điện Sáng (Core Glow)
                    bool isCore = false;
                    if (inUp && dx <= 4) isCore = true;
                    if (inRight && dy <= 4) isCore = true;
                    if (inDown && dx <= 4) isCore = true;
                    if (inLeft && dy <= 4) isCore = true;
                    if (inCenter && (dx <= 4 || dy <= 4)) isCore = true;

                    // 2. Kiểm tra Đường Ray Kim Loại Viền Ngoài (Rail Border)
                    bool isBorder = false;
                    if (inUp && !inCenter && dx >= 15) isBorder = true;
                    if (inDown && !inCenter && dx >= 15) isBorder = true;
                    if (inRight && !inCenter && dy >= 15) isBorder = true;
                    if (inLeft && !inCenter && dy >= 15) isBorder = true;

                    // 3. Xử lý các góc không mở ở khối trung tâm
                    if (inCenter)
                    {
                        bool cornerTopRight = x > 64 && y > 64;
                        bool cornerTopLeft = x < 64 && y > 64;
                        bool cornerBotRight = x > 64 && y < 64;
                        bool cornerBotLeft = x < 64 && y < 64;

                        if (cornerTopRight && !hasUp && !hasRight) { tex.SetPixel(x, y, clear); continue; }
                        if (cornerTopLeft && !hasUp && !hasLeft) { tex.SetPixel(x, y, clear); continue; }
                        if (cornerBotRight && !hasDown && !hasRight) { tex.SetPixel(x, y, clear); continue; }
                        if (cornerBotLeft && !hasDown && !hasLeft) { tex.SetPixel(x, y, clear); continue; }

                        if (!hasUp && y >= 64 + 15) isBorder = true;
                        if (!hasDown && y <= 64 - 15) isBorder = true;
                        if (!hasRight && x >= 64 + 15) isBorder = true;
                        if (!hasLeft && x <= 64 - 15) isBorder = true;
                    }

                    if (isCore) tex.SetPixel(x, y, coreGlow);
                    else if (isBorder) tex.SetPixel(x, y, railBorder);
                    else tex.SetPixel(x, y, channelBed);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 4. FLOW ARROW (Mũi Tên Chevron Định Hướng >>)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateFlowArrowSprite()
        {
            const int w = 48;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color arrowColor = Color.white;

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            DrawChevron(tex, 16, 16, arrowColor);
            DrawChevron(tex, 32, 16, arrowColor);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DrawChevron(Texture2D tex, int cx, int cy, Color color)
        {
            for (int i = 0; i <= 8; i++)
            {
                int x = cx + i;
                int yTop = cy + (8 - i);
                int yBot = cy - (8 - i);

                for (int t = -1; t <= 1; t++)
                {
                    if (x + t >= 0 && x + t < tex.width && yTop >= 0 && yTop < tex.height)
                        tex.SetPixel(x + t, yTop, color);
                    if (x + t >= 0 && x + t < tex.width && yBot >= 0 && yBot < tex.height)
                        tex.SetPixel(x + t, yBot, color);
                }
            }
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 5. MODIFIER DIAL (Huy Hiệu Tròn Chứa Điện Áp +3, -4 Chuẩn Spider-Man)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateModifierDialSprite()
        {
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color metalBezel = new Color(0.25f, 0.50f, 0.65f, 1f);
            Color innerDisk = new Color(0.06f, 0.12f, 0.17f, 0.98f);
            Color glowRing = new Color(0.0f, 0.95f, 0.55f, 1f); // Neon

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);

                    if (dist > 44) { tex.SetPixel(x, y, clear); }
                    else if (dist >= 40) { tex.SetPixel(x, y, metalBezel); }
                    else if (dist >= 36) { tex.SetPixel(x, y, glowRing); }
                    else { tex.SetPixel(x, y, innerDisk); }
                }
            }

            DrawScrew(tex, (int)center.x, 6, Color.white);
            DrawScrew(tex, (int)center.x, size - 7, Color.white);
            DrawScrew(tex, 6, (int)center.y, Color.white);
            DrawScrew(tex, size - 7, (int)center.y, Color.white);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 6. BATTERY SOURCE (Mô Đun Nguồn Điện Pin Chuẩn [ ⚡ ])
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateBatterySourceSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color frameColor = new Color(0.0f, 1.0f, 0.60f, 1f); // Xanh neon rực sáng
            Color bg = new Color(0.03f, 0.12f, 0.08f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Thân pin nằm ngang: x từ 22 đến 98, y từ 34 đến 94
                    bool inBox = (x >= 22 && x <= 98 && y >= 34 && y <= 94);
                    bool inBorder = inBox && (x <= 26 || x >= 94 || y <= 38 || y >= 90);
                    // Cực dương thò sang PHẢI (Right port): x từ 98 đến 108, y từ 48 đến 80
                    bool inTerminal = (x >= 98 && x <= 108 && y >= 50 && y <= 78);

                    if (inTerminal || inBorder) tex.SetPixel(x, y, frameColor);
                    else if (inBox) tex.SetPixel(x, y, bg);
                    else tex.SetPixel(x, y, clear);
                }
            }

            // Vẽ biểu tượng tia chớp sắc nét đặc ruột ở giữa
            DrawCrispLightningBolt(tex, 58, 64, Color.white);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 7. MICROCHIP TARGET (Mô Đun Chip Đích / Cánh Tay Robot)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateMicrochipTargetSprite()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color pinColor = new Color(1.0f, 0.75f, 0.15f, 1f); // Vàng hổ phách
            Color chipBody = new Color(0.18f, 0.14f, 0.05f, 0.98f);
            Color coreColor = new Color(0.35f, 0.25f, 0.08f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inBody = (x >= 32 && x <= 96 && y >= 32 && y <= 96);
                    bool inBorder = inBody && (x <= 35 || x >= 93 || y <= 35 || y >= 93);
                    bool inCore = (x >= 48 && x <= 80 && y >= 48 && y <= 80);

                    bool isPin = (x < 32 && x >= 16 && (y == 44 || y == 56 || y == 68 || y == 80))
                              || (x > 96 && x <= 112 && (y == 44 || y == 56 || y == 68 || y == 80));

                    if (isPin || inBorder) tex.SetPixel(x, y, pinColor);
                    else if (inCore) tex.SetPixel(x, y, coreColor);
                    else if (inBody) tex.SetPixel(x, y, chipBody);
                    else tex.SetPixel(x, y, clear);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 8. BRACKET BOX (Khung Góc Kỹ Thuật [ ] Cho VOLTAGE & TARGET)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateBracketBoxSprite()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color bg = new Color(0.05f, 0.09f, 0.14f, 0.85f);
            Color bracket = new Color(0.25f, 0.55f, 0.75f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBracket = (x <= 4 && (y <= 16 || y >= size - 17))
                                  || (x >= size - 5 && (y <= 16 || y >= size - 17))
                                  || (y <= 4 && (x <= 16 || x >= size - 17))
                                  || (y >= size - 5 && (x <= 16 || x >= size - 17));

                    if (isBracket) tex.SetPixel(x, y, bracket);
                    else tex.SetPixel(x, y, bg);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
        }

        // ──────────────────────────────────────────────────────────────────────────
        // 9. LED SEGMENT PILL (Vạch Đèn Trạng Thái Bo Tròn)
        // ──────────────────────────────────────────────────────────────────────────
        private static Sprite CreateLedSegmentSprite()
        {
            const int w = 24;
            const int h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0, 0, 0, 0);
            Color white = Color.white;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float distTop = Vector2.Distance(new Vector2(x, y), new Vector2(w * 0.5f, h - w * 0.5f));
                    float distBot = Vector2.Distance(new Vector2(x, y), new Vector2(w * 0.5f, w * 0.5f));

                    if (y >= h - w * 0.5f && distTop > w * 0.5f) tex.SetPixel(x, y, clear);
                    else if (y <= w * 0.5f && distBot > w * 0.5f) tex.SetPixel(x, y, clear);
                    else tex.SetPixel(x, y, white);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        // ──────────────────────────────────────────────────────────────────────────
        // HELPERS VẼ
        // ──────────────────────────────────────────────────────────────────────────
        private static void DrawScrew(Texture2D tex, int cx, int cy, Color color)
        {
            for (int dy = -3; dy <= 3; dy++)
            {
                for (int dx = -3; dx <= 3; dx++)
                {
                    if (dx * dx + dy * dy <= 9)
                    {
                        int px = cx + dx;
                        int py = cy + dy;
                        if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                        {
                            tex.SetPixel(px, py, color);
                        }
                    }
                }
            }
        }

        private static void DrawCrispLightningBolt(Texture2D tex, int cx, int cy, Color color)
        {
            // Vẽ tia chớp ⚡ sắc nét đặc ruột tại tâm (cx, cy)
            // Nửa trên: từ (cx+4, cy+18) chéo xuống (cx-7, cy+1)
            for (int y = 1; y <= 18; y++)
            {
                float t = (float)(y - 1) / 17f;
                int midX = (int)Mathf.Lerp(cx - 5, cx + 4, t);
                for (int dx = -3; dx <= 3; dx++)
                {
                    tex.SetPixel(midX + dx, cy + y, color);
                }
            }

            // Bậc ngang ở giữa: từ cx-6 đến cx+6 tại y = cy..cy+2
            for (int y = -1; y <= 2; y++)
            {
                for (int x = -6; x <= 6; x++)
                {
                    tex.SetPixel(cx + x, cy + y, color);
                }
            }

            // Nửa dưới: từ (cx+6, cy-1) chéo xuống nhọn tại (cx-4, cy-18)
            for (int y = -18; y <= -1; y++)
            {
                float t = (float)(y + 18) / 17f;
                int midX = (int)Mathf.Lerp(cx - 4, cx + 5, t);
                int halfW = (int)Mathf.Lerp(1, 4, t);
                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    tex.SetPixel(midX + dx, cy + y, color);
                }
            }
        }
    }
}
