using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WorkCountdown
{
    internal static class Theme
    {
        public static float Scale = 1f;

        public static Color Bg = Color.FromArgb(23, 25, 29);
        public static Color Card = Color.FromArgb(32, 35, 41);
        public static Color CardSoft = Color.FromArgb(39, 44, 51);
        public static Color Border = Color.FromArgb(45, 51, 59);
        public static Color TextPrimary = Color.FromArgb(230, 237, 243);
        public static Color TextSecondary = Color.FromArgb(139, 148, 158);
        public static Color TextMint = Color.FromArgb(213, 244, 224);
        public static Color Green = Color.FromArgb(62, 224, 122);
        public static Color GreenDeep = Color.FromArgb(22, 163, 74);
        public static Color Danger = Color.FromArgb(248, 113, 113);
        public static Color Lunch = Color.FromArgb(232, 163, 61);

        public static bool IsLight;

        /// <summary>按 mode（light / dark / 其他=跟随系统）切换调色板。</summary>
        public static void Apply(string mode)
        {
            bool light;
            if (mode == "light") light = true;
            else if (mode == "dark") light = false;
            else light = SystemPrefersLight();

            IsLight = light;
            if (light)
            {
                Bg = Color.FromArgb(245, 247, 250);
                Card = Color.FromArgb(255, 255, 255);
                CardSoft = Color.FromArgb(232, 237, 243);
                Border = Color.FromArgb(216, 222, 230);
                TextPrimary = Color.FromArgb(31, 41, 55);
                TextSecondary = Color.FromArgb(107, 114, 128);
                TextMint = Color.FromArgb(21, 128, 61);
                Green = Color.FromArgb(22, 163, 74);
                GreenDeep = Color.FromArgb(21, 128, 61);
                Danger = Color.FromArgb(220, 38, 38);
                Lunch = Color.FromArgb(217, 119, 6);
            }
            else
            {
                Bg = Color.FromArgb(23, 25, 29);
                Card = Color.FromArgb(32, 35, 41);
                CardSoft = Color.FromArgb(39, 44, 51);
                Border = Color.FromArgb(45, 51, 59);
                TextPrimary = Color.FromArgb(230, 237, 243);
                TextSecondary = Color.FromArgb(139, 148, 158);
                TextMint = Color.FromArgb(213, 244, 224);
                Green = Color.FromArgb(62, 224, 122);
                GreenDeep = Color.FromArgb(22, 163, 74);
                Danger = Color.FromArgb(248, 113, 113);
                Lunch = Color.FromArgb(232, 163, 61);
            }
        }

        private static bool SystemPrefersLight()
        {
            try
            {
                using (Microsoft.Win32.RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("AppsUseLightTheme");
                        if (value != null) return Convert.ToInt32(value) != 0;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static void Init()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    Scale = g.DpiX / 96f;
                }
            }
            catch
            {
                Scale = 1f;
            }
            if (Scale < 1f) Scale = 1f;
        }

        public static int S(float value)
        {
            return (int)Math.Round(value * Scale);
        }

        public static Font Ui(float pt, FontStyle style)
        {
            string[] names = { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" };
            return FindFont(names, pt, style);
        }

        public static Font Num(float pt, FontStyle style)
        {
            string[] names = { "Bahnschrift SemiBold", "Bahnschrift", "Consolas", "Segoe UI" };
            return FindFont(names, pt, style);
        }

        private static Font FindFont(string[] names, float pt, FontStyle style)
        {
            for (int i = 0; i < names.Length; i++)
            {
                try
                {
                    FontFamily family = new FontFamily(names[i]);
                    if (family.IsStyleAvailable(style))
                    {
                        return new Font(family, pt, style);
                    }
                    if (family.IsStyleAvailable(FontStyle.Regular))
                    {
                        return new Font(family, pt, FontStyle.Regular);
                    }
                }
                catch
                {
                }
            }
            return new Font("Segoe UI", pt, style);
        }

        public static GraphicsPath RoundRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0 || rect.Width <= 0 || rect.Height <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color Mix(Color a, Color b, double t)
        {
            if (t <= 0) return a;
            if (t >= 1) return b;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }
}
