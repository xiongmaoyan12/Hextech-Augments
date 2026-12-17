using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// LOL 海克斯科技（Hextech）蓝金美学视觉资源生成器：
    /// 柔和深蓝渐变卡牌底图、精细双层鎏金细边、六边形发光符文徽章、菱形分割星芒与六边形「海」字核心图标。
    /// </summary>
    internal static class HextechPixelArt
    {
        private static Sprite panelFrameSprite;
        private static Sprite cardBgSprite;
        private static Sprite buttonSprite;
        private static Sprite hexEmblemSprite;
        private static Sprite hexOutlineSprite;
        private static Sprite diamondSprite;
        private static Sprite haiBadgeSprite;
        private static Sprite radialGlowSprite;
        private static readonly Dictionary<string, Sprite> categoryIcons = new Dictionary<string, Sprite>();

        public static Sprite PanelFrame => panelFrameSprite ?? (panelFrameSprite = BuildHextechPanel(64));
        public static Sprite CardFrame => cardBgSprite ?? (cardBgSprite = BuildHextechCardBg(64, 128));
        public static Sprite ButtonFrame => buttonSprite ?? (buttonSprite = BuildHextechButton(48, 24));
        public static Sprite HexEmblem => hexEmblemSprite ?? (hexEmblemSprite = BuildHexagon(96, true));
        public static Sprite HexOutline => hexOutlineSprite ?? (hexOutlineSprite = BuildHexagon(96, false));
        public static Sprite Diamond => diamondSprite ?? (diamondSprite = BuildDiamond(16));
        public static Sprite HaiBadge => haiBadgeSprite ?? (haiBadgeSprite = BuildHextechHaiBadge());
        public static Sprite RadialGlow => radialGlowSprite ?? (radialGlowSprite = BuildRadialGlow(96));

        public static Sprite GetCategoryIcon(string category)
        {
            string key = ResolveCategoryKey(category);
            if (categoryIcons.TryGetValue(key, out Sprite existing) && existing != null) return existing;
            // v2.2.0 优先从官方 ModLoader 加载精绘 16-bit 六边形流派徽章（零权限）
            Sprite modArt = HextechEvents.GetEventSprite("emblem_" + key);
            if (modArt != null)
            {
                categoryIcons[key] = modArt;
                return modArt;
            }
            Sprite sp = BuildCleanGlyph("Icon_" + key, GetMatrix(key), 3);
            categoryIcons[key] = sp;
            return sp;
        }

        public static bool HasCustomEmblem(string category)
        {
            return HextechEvents.GetEventSprite("emblem_" + ResolveCategoryKey(category)) != null;
        }

        private static Sprite BuildRadialGlow(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - dist);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static string ResolveCategoryKey(string category)
        {
            if (string.IsNullOrEmpty(category)) return "econ";
            if (category.Contains("鉴宝") || category.Contains("柜台")) return "appraisal";
            if (category.Contains("黑市") || category.Contains("走私")) return "blackmarket";
            if (category.Contains("工业") || category.Contains("产线") || category.Contains("枪匠") || category.Contains("育种")) return "industry";
            if (category.Contains("派系") || category.Contains("生存")) return "faction";
            if (category.Contains("拾荒") || category.Contains("废料")) return "scavenge";
            return "econ";
        }

        /// <summary>
        /// LOL 客户端风格深蓝渐变面板底图（9-slice），干净无扫描线噪点。
        /// </summary>
        private static Sprite BuildHextechPanel(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color top = new Color(0.065f, 0.115f, 0.195f, 0.97f);
            Color bot = new Color(0.030f, 0.055f, 0.105f, 0.985f);
            for (int y = 0; y < size; y++)
            {
                float t = y / (float)(size - 1);
                Color c = Color.Lerp(bot, top, t);
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
        }

        /// <summary>
        /// LOL 海克斯竖卡底图：顶部微亮光晕、中部深邃午夜蓝、底部沉稳暗蓝，配合外框优雅无比。
        /// </summary>
        private static Sprite BuildHextechCardBg(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color top = new Color(0.110f, 0.185f, 0.285f, 0.98f);
            Color mid = new Color(0.055f, 0.098f, 0.172f, 0.985f);
            Color bot = new Color(0.032f, 0.058f, 0.110f, 0.99f);
            for (int y = 0; y < h; y++)
            {
                float ty = y / (float)(h - 1);
                Color baseCol = ty > 0.55f ? Color.Lerp(mid, top, (ty - 0.55f) / 0.45f) : Color.Lerp(bot, mid, ty / 0.55f);
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - w * 0.5f) / (w * 0.5f);
                    float dy = (y - h * 0.78f) / (h * 0.35f);
                    float radial = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    Color c = Color.Lerp(baseCol, new Color(0.22f, 0.34f, 0.48f, 0.99f), radial * radial * 0.32f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// LOL 风格精致暗金属按钮底图（微渐变，干净高级）。
        /// </summary>
        private static Sprite BuildHextechButton(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color top = new Color(0.145f, 0.205f, 0.295f, 0.96f);
            Color bot = new Color(0.075f, 0.115f, 0.185f, 0.98f);
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bot, top, y / (float)(h - 1));
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
        }

        /// <summary>
        /// 经典 LOL 尖顶正六边形（Hexagon）符文徽章底/描边，带平滑抗锯齿。
        /// </summary>
        private static Sprite BuildHexagon(int size, bool filled)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float radius = size * 0.44f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    // 尖顶正六边形距离场：max(px, px*0.5 + py*0.8660254)
                    float d = Mathf.Max(px, px * 0.5f + py * 0.8660254f) - radius;
                    if (filled)
                    {
                        float alpha = Mathf.Clamp01(0.5f - d);
                        float glow = Mathf.Clamp01(1f - Mathf.Sqrt(px * px + py * py) / radius);
                        Color c = Color.Lerp(new Color(0.06f, 0.11f, 0.19f, alpha), new Color(0.16f, 0.27f, 0.40f, alpha), glow * 0.7f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        // 细环描边（宽约 2.6px）+ 外层柔光
                        float ring = Mathf.Clamp01(1.6f - Mathf.Abs(d));
                        float halo = Mathf.Clamp01(1f - Mathf.Abs(d) / 6f) * 0.35f;
                        float a = Mathf.Clamp01(Mathf.Max(ring, halo));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildDiamond(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float r = size * 0.42f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - half) + Mathf.Abs(y + 0.5f - half) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// LOL 风格金色六边形海克斯核心悬浮徽章（中心清晰象牙白「海」字）。
        /// </summary>
        private static Sprite BuildHextechHaiBadge()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float radius = size * 0.43f;
            Color gold = new Color(0.84f, 0.70f, 0.42f, 1f);
            Color goldHi = new Color(0.96f, 0.89f, 0.68f, 1f);
            Color bgTop = new Color(0.11f, 0.21f, 0.34f, 1f);
            Color bgBot = new Color(0.04f, 0.08f, 0.15f, 1f);
            Color ink = new Color(0.96f, 0.93f, 0.85f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float d = Mathf.Max(px, px * 0.5f + py * 0.8660254f) - radius;
                    if (d > 1.5f) { tex.SetPixel(x, y, new Color(0, 0, 0, 0)); continue; }
                    if (d > -2.6f)
                    {
                        float a = Mathf.Clamp01(1.2f - d);
                        Color rim = Color.Lerp(gold, goldHi, y / (float)size);
                        tex.SetPixel(x, y, new Color(rim.r, rim.g, rim.b, a));
                    }
                    else
                    {
                        Color bg = Color.Lerp(bgBot, bgTop, y / (float)size);
                        tex.SetPixel(x, y, bg);
                    }
                }
            }

            string[] glyph =
            {
                "0000000001000000",
                "0100000010000000",
                "0010000011111110",
                "0000000100000000",
                "0000000111111100",
                "1100000100100100",
                "0010000100010100",
                "0000000100000100",
                "0000011111111110",
                "0001000100000100",
                "0010000100100100",
                "0100000100010100",
                "0100000111111110",
                "1000000000000100",
                "0000000000011000",
                "0000000000000000"
            };
            for (int r = 0; r < 16; r++)
                for (int c = 0; c < 16; c++)
                    if (glyph[r][c] == '1')
                        for (int yy = 0; yy < 2; yy++)
                            for (int xx = 0; xx < 2; xx++)
                                tex.SetPixel(16 + c * 2 + xx, 16 + (15 - r) * 2 + yy, ink);

            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 1f);
        }

        private static Sprite BuildCleanGlyph(string name, string[] matrix, int scale)
        {
            int h = matrix.Length;
            int w = matrix[0].Length;
            Texture2D tex = new Texture2D(w * scale, h * scale, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < h * scale; y++)
                for (int x = 0; x < w * scale; x++)
                    tex.SetPixel(x, y, clear);

            for (int r = 0; r < h; r++)
                for (int c = 0; c < w; c++)
                    if (matrix[r][c] == '1')
                        for (int yy = 0; yy < scale; yy++)
                            for (int xx = 0; xx < scale; xx++)
                                tex.SetPixel(c * scale + xx, (h - 1 - r) * scale + yy, Color.white);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w * scale, h * scale), new Vector2(0.5f, 0.5f), 1f);
        }

        private static string[] GetMatrix(string key)
        {
            if (key == "appraisal")
                return new[]
                {
                    "000111111000",
                    "001101101100",
                    "011001100110",
                    "111111111111",
                    "110110011011",
                    "011010010110",
                    "001101101100",
                    "000110011000",
                    "000011110000",
                    "000001100000",
                    "000000000000",
                    "000000000000"
                };
            if (key == "blackmarket")
                return new[]
                {
                    "000111111000",
                    "001111111100",
                    "011111111110",
                    "011001100110",
                    "011001100110",
                    "011111111110",
                    "001110011100",
                    "000111111000",
                    "000101101000",
                    "000101101000",
                    "000000000000",
                    "000000000000"
                };
            if (key == "industry")
                return new[]
                {
                    "000011110000",
                    "001011110100",
                    "011111111110",
                    "001110011100",
                    "111100001111",
                    "111100001111",
                    "111100001111",
                    "001110011100",
                    "011111111110",
                    "001011110100",
                    "000011110000",
                    "000000000000"
                };
            if (key == "faction")
                return new[]
                {
                    "000000000000",
                    "010001100010",
                    "011001100110",
                    "011101101110",
                    "011111111110",
                    "011011110110",
                    "011111111110",
                    "011111111110",
                    "001111111100",
                    "001111111100",
                    "000000000000",
                    "000000000000"
                };
            if (key == "scavenge")
                return new[]
                {
                    "001110011100",
                    "001110011100",
                    "001010010100",
                    "001110011100",
                    "001110011100",
                    "001110011100",
                    "001110011100",
                    "001111111100",
                    "000111111000",
                    "000011110000",
                    "000000000000",
                    "000000000000"
                };
            return new[]
            {
                "001111111100",
                "011111111110",
                "011001100110",
                "011001100110",
                "011111111110",
                "011110011110",
                "011110011110",
                "011111111110",
                "011001100110",
                "011001100110",
                "011111111110",
                "001111111100"
            };
        }
    }
}
