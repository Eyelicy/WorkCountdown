using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Text;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal class MenuSpec
    {
        public string Left = "";
        public string[] Right = new string[0];
        public Color[] RightColors = new Color[0];
        public Color LeftColor = Color.FromArgb(28, 32, 38);
        public bool ShowCheck;
        public bool Bold;
    }

    internal class SpecMenuItem : ToolStripMenuItem
    {
        private static readonly Font NormalFont = Theme.Ui(9.5f, FontStyle.Regular);
        private static readonly Font BoldFont = Theme.Ui(9.5f, FontStyle.Bold);

        public MenuSpec Spec;

        public SpecMenuItem(MenuSpec spec)
        {
            AutoSize = false;
            Width = Theme.S(300);
            Height = Theme.S(38);
            Padding = Padding.Empty;
            SetSpec(spec);
        }

        public void SetSpec(MenuSpec spec)
        {
            Spec = spec;
            Tag = spec;
            Font = spec.Bold ? BoldFont : NormalFont;
            Text = BuildPlainText(spec);
        }

        public override Size GetPreferredSize(Size constrainingSize)
        {
            return new Size(Theme.S(300), Theme.S(38));
        }

        public static string BuildPlainText(MenuSpec spec)
        {
            StringBuilder sb = new StringBuilder(spec.Left);
            if (spec.Right != null && spec.Right.Length > 0)
            {
                sb.Append(' ', 4);
                for (int i = 0; i < spec.Right.Length; i++)
                {
                    sb.Append(spec.Right[i]);
                    if (i < spec.Right.Length - 1) sb.Append(' ', 2);
                }
            }
            return sb.ToString();
        }
    }

    internal class FlatMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground
        {
            get { return Color.White; }
        }

        public override Color MenuItemSelected
        {
            get { return Color.FromArgb(241, 243, 245); }
        }

        public override Color MenuItemBorder
        {
            get { return Color.FromArgb(241, 243, 245); }
        }
    }

    internal class FlatMenuRenderer : ToolStripProfessionalRenderer
    {
        private static readonly Font checkFont = new Font("Segoe UI Symbol", 9.5f);

        public FlatMenuRenderer() : base(new FlatMenuColors())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Color.White);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(Color.FromArgb(219, 223, 228)))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            Rectangle rect = new Rectangle(Theme.S(4), 1, e.Item.Width - Theme.S(8), e.Item.Height - 2);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(6)))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(241, 243, 245)))
            {
                e.Graphics.FillPath(brush, path);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            MenuSpec spec = e.Item.Tag as MenuSpec;
            if (spec == null)
            {
                base.OnRenderItemText(e);
                return;
            }
            e.Text = "";
            DrawSpec(e.Graphics, e.Item, spec, e.TextFont);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            if (y <= 0) y = 1;
            using (Pen pen = new Pen(Color.FromArgb(231, 234, 238)))
            {
                e.Graphics.DrawLine(pen, Theme.S(12), y, e.Item.Width - Theme.S(12), y);
            }
        }

        private static void DrawSpec(Graphics g, ToolStripItem item, MenuSpec spec, Font font)
        {
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            TextFormatFlags baseFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                                        TextFormatFlags.VerticalCenter;

            int padLeft = Theme.S(22);
            int left = spec.ShowCheck ? Theme.S(30) : padLeft;
            int top = 0;
            int height = item.Height;

            if (spec.ShowCheck)
            {
                Rectangle checkRect = new Rectangle(Theme.S(8), top, Theme.S(16), height);
                TextRenderer.DrawText(g, "✓", checkFont, checkRect, Theme.GreenDeep,
                    baseFlags | TextFormatFlags.HorizontalCenter);
            }

            int right = item.Width - padLeft;
            if (spec.Right != null)
            {
                for (int i = spec.Right.Length - 1; i >= 0; i--)
                {
                    string part = spec.Right[i];
                    if (part == null || part.Length == 0) continue;
                    Size size = TextRenderer.MeasureText(g, part, font,
                        new Size(int.MaxValue, int.MaxValue), baseFlags);
                    right -= size.Width;
                    Color color = (spec.RightColors != null && i < spec.RightColors.Length)
                        ? spec.RightColors[i]
                        : spec.LeftColor;
                    TextRenderer.DrawText(g, part, font,
                        new Rectangle(right, top, size.Width + 2, height),
                        color, baseFlags);
                    if (i > 0) right -= Theme.S(14);
                }
            }

            int leftWidth = Math.Max(0, right - left - Theme.S(8));
            TextRenderer.DrawText(g, spec.Left, font,
                new Rectangle(left, top, leftWidth, height),
                spec.LeftColor, baseFlags | TextFormatFlags.EndEllipsis);
        }
    }
}
