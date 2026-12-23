using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal class PanelForm : Form
    {
        private Config cfg;
        private WorkState state;
        private DateTime now;
        private bool positioned;
        private const int WM_EXITSIZEMOVE = 0x0232;

        private readonly Font fontHeader;
        private readonly Font fontDate;
        private readonly Font fontBig;
        private readonly Font fontProgress;
        private readonly Font fontSmall;
        private readonly Font fontName;
        private readonly Font fontValue;
        private readonly Font fontMoney;

        public bool ExitAllowed;
        public event EventHandler SettingsRequested;
        public event EventHandler ExitRequested;

        public PanelForm(Config cfg)
        {
            this.cfg = cfg;
            this.now = DateTime.Now;
            this.state = WorkClock.Compute(cfg, now);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Theme.Bg;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            Text = "下班倒计时";
            Font = Theme.Ui(9f, FontStyle.Regular);

            fontHeader = Theme.Ui(10f, FontStyle.Regular);
            fontDate = Theme.Ui(9f, FontStyle.Regular);
            fontBig = Theme.Num(31f, FontStyle.Bold);
            fontProgress = Theme.Num(17f, FontStyle.Bold);
            fontSmall = Theme.Ui(8.5f, FontStyle.Regular);
            fontName = Theme.Ui(9.5f, FontStyle.Regular);
            fontValue = Theme.Ui(9.5f, FontStyle.Regular);
            fontMoney = Theme.Ui(10.5f, FontStyle.Bold);

            BuildContextMenu();
            Recalc();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        public void SetConfig(Config config)
        {
            cfg = config;
            state = WorkClock.Compute(cfg, now);
            Recalc();
            Invalidate();
        }

        public void ApplyTheme()
        {
            BackColor = Theme.Bg;
            Invalidate();
        }

        public void RefreshState(DateTime time, WorkState workState)
        {
            now = time;
            state = workState;
            Invalidate();
        }

        private void Recalc()
        {
            int accounts = cfg.Accounts.Count;
            bool showSalary = cfg.SalaryEnabled && cfg.SalaryMonthly > 0m;
            int rows = accounts + (showSalary ? 1 : 0);
            int height = Theme.S(148) + rows * Theme.S(42) +
                         Math.Max(0, rows - 1) * Theme.S(10) + Theme.S(16);
            if (showSalary) height += Theme.S(20);
            Size = new Size(Theme.S(372), height);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0, 0, Width, Height), Theme.S(14)))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        public void ShowNearTray()
        {
            if (!positioned)
            {
                if (cfg.HasPanelPosition)
                {
                    Location = ClampToVisibleScreen(new Point(cfg.PanelX, cfg.PanelY), Size);
                }
                else
                {
                    Rectangle area = Screen.PrimaryScreen.WorkingArea;
                    Location = new Point(area.Right - Width - Theme.S(16), area.Bottom - Height - Theme.S(16));
                }
                positioned = true;
            }
            Show();
            BringToFront();
            Activate();
        }

        private static Point ClampToVisibleScreen(Point location, Size size)
        {
            Screen[] screens = Screen.AllScreens;
            if (screens.Length == 0) return location;
            Rectangle current = new Rectangle(location, size);
            for (int i = 0; i < screens.Length; i++)
            {
                Rectangle visible = Rectangle.Intersect(current, screens[i].WorkingArea);
                if (visible.Width >= 20 && visible.Height >= 20) return location;
            }
            Rectangle primary = Screen.PrimaryScreen.WorkingArea;
            int x = Math.Max(primary.Left, Math.Min(location.X, primary.Right - size.Width));
            int y = Math.Max(primary.Top, Math.Min(location.Y, primary.Bottom - size.Height));
            return new Point(x, y);
        }

        private void SavePosition()
        {
            if (!positioned || cfg == null) return;
            if (cfg.HasPanelPosition && cfg.PanelX == Location.X && cfg.PanelY == Location.Y) return;
            cfg.HasPanelPosition = true;
            cfg.PanelX = Location.X;
            cfg.PanelY = Location.Y;
            cfg.Save();
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_EXITSIZEMOVE)
            {
                SavePosition();
            }
        }

        private void BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            menu.Font = Theme.Ui(9.5f, FontStyle.Regular);
            menu.Renderer = new FlatMenuRenderer();
            menu.Items.Add("设置上下班时间 / 倒计时...", null, delegate
            {
                if (SettingsRequested != null) SettingsRequested(this, EventArgs.Empty);
            });
            menu.Items.Add("隐藏面板", null, delegate { Hide(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate
            {
                if (ExitRequested != null) ExitRequested(this, EventArgs.Empty);
                else Application.Exit();
            });
            ContextMenuStrip = menu;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Bg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.S(14)))
            using (Pen pen = new Pen(Theme.Border))
            {
                g.DrawPath(pen, path);
            }

            int padX = Theme.S(20);
            int right = Width - padX;

            using (SolidBrush brush = new SolidBrush(Theme.Green))
            {
                g.FillEllipse(brush, padX, Theme.S(23), Theme.S(7), Theme.S(7));
            }

            string header;
            if (state.OffWork) header = "今日已下班";
            else if (state.NotStarted) header = "距上班";
            else header = "距下班";

            TextRenderer.DrawText(g, header, fontHeader,
                new Rectangle(padX + Theme.S(14), Theme.S(17), Theme.S(160), Theme.S(19)),
                Theme.TextPrimary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(g, WorkClock.DateLabel(now), fontDate,
                new Rectangle(right - Theme.S(180), Theme.S(17), Theme.S(180), Theme.S(19)),
                Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Right);

            string big = state.OffWork ? "已下班" : WorkClock.FormatCountdown(state.Remaining);
            TextRenderer.DrawText(g, big, fontBig,
                new Rectangle(padX, Theme.S(38), right - padX - Theme.S(120), Theme.S(58)),
                Theme.Green,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Left);

            // 今日进度：大倒计时右侧
            TextRenderer.DrawText(g, "今日进度", fontSmall,
                new Rectangle(right - Theme.S(120), Theme.S(46), Theme.S(120), Theme.S(16)),
                Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Right);

            TextRenderer.DrawText(g, WorkClock.Percent(state.Progress), fontProgress,
                new Rectangle(right - Theme.S(120), Theme.S(62), Theme.S(120), Theme.S(32)),
                Theme.Green,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Right);

            Rectangle track = new Rectangle(padX, Theme.S(104), right - padX, Theme.S(8));
            double span = (state.End - state.Start).TotalSeconds;
            double timeRatio = span > 0 ? (now - state.Start).TotalSeconds / span : 0;
            if (timeRatio < 0) timeRatio = 0;
            if (timeRatio > 1) timeRatio = 1;
            int nowX = track.X + (int)Math.Round(track.Width * timeRatio);

            int lunchX1 = track.X;
            int lunchX2 = track.X;
            if (state.HasLunch && span > 0)
            {
                lunchX1 = track.X + (int)Math.Round(
                    track.Width * (state.LunchStart - state.Start).TotalSeconds / span);
                lunchX2 = track.X + (int)Math.Round(
                    track.Width * (state.LunchEnd - state.Start).TotalSeconds / span);
                if (lunchX1 < track.Left) lunchX1 = track.Left;
                if (lunchX2 > track.Right) lunchX2 = track.Right;
                if (lunchX2 < lunchX1) lunchX2 = lunchX1;
            }

            using (GraphicsPath trackPath = Theme.RoundRect(track, Theme.S(4)))
            {
                using (SolidBrush brush = new SolidBrush(Theme.CardSoft))
                {
                    g.FillPath(brush, trackPath);
                }

                // 在整条进度条内平铺填色，只有两端保留圆角，午休段与已工作段连成一体
                GraphicsState gs = g.Save();
                g.SetClip(trackPath, CombineMode.Intersect);

                if (state.HasLunch && lunchX2 > lunchX1)
                {
                    using (SolidBrush brush = new SolidBrush(Theme.Lunch))
                    {
                        g.FillRectangle(brush, lunchX1, track.Y, lunchX2 - lunchX1, track.Height);
                    }
                }

                using (SolidBrush brush = new SolidBrush(Theme.Green))
                {
                    int firstEnd = nowX;
                    if (state.HasLunch && firstEnd > lunchX1) firstEnd = lunchX1;
                    if (firstEnd > track.X)
                    {
                        g.FillRectangle(brush, track.X, track.Y, firstEnd - track.X, track.Height);
                    }
                    if (state.HasLunch && nowX > lunchX2 && lunchX2 < track.Right)
                    {
                        int secondEnd = Math.Min(nowX, track.Right);
                        g.FillRectangle(brush, lunchX2, track.Y, secondEnd - lunchX2, track.Height);
                    }
                }

                g.Restore(gs);
            }

            TextRenderer.DrawText(g, Config.FormatTime(cfg.Start), fontSmall,
                new Rectangle(padX, Theme.S(117), Theme.S(60), Theme.S(16)),
                Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(g, Config.FormatTime(cfg.End), fontSmall,
                new Rectangle(right - Theme.S(60), Theme.S(117), Theme.S(60), Theme.S(16)),
                Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Right);

            if (state.HasLunch)
            {
                string lunchText;
                Color lunchColor;
                if (now < state.LunchStart)
                {
                    lunchText = "距午休 " + WorkClock.FormatCountdown(state.LunchStart - now);
                    lunchColor = Theme.Lunch;
                }
                else if (now < state.LunchEnd)
                {
                    lunchText = "午休中 " + WorkClock.FormatCountdown(state.LunchEnd - now);
                    lunchColor = Theme.Lunch;
                }
                else
                {
                    lunchText = "午休 " + Config.FormatTime(state.LunchStart.TimeOfDay) +
                                "–" + Config.FormatTime(state.LunchEnd.TimeOfDay);
                    lunchColor = Theme.TextSecondary;
                }
                TextRenderer.DrawText(g, lunchText, fontSmall,
                    new Rectangle(padX, Theme.S(117), right - padX, Theme.S(16)),
                    lunchColor,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.HorizontalCenter);
            }

            int y = Theme.S(148);
            for (int i = 0; i < cfg.Accounts.Count; i++)
            {
                Account account = cfg.Accounts[i];
                Rectangle card = new Rectangle(padX, y, right - padX, Theme.S(42));
                using (GraphicsPath path = Theme.RoundRect(card, Theme.S(9)))
                using (SolidBrush brush = new SolidBrush(Theme.Card))
                {
                    g.FillPath(brush, path);
                }

                TextRenderer.DrawText(g, account.Name, fontName,
                    new Rectangle(card.X + Theme.S(14), card.Y,
                        card.Width - Theme.S(28) - Theme.S(190), card.Height),
                    Theme.TextPrimary,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis);

                bool expired = account.Expiry <= now;
                TextRenderer.DrawText(g, WorkClock.FormatAccount(account.Expiry, now), fontValue,
                    new Rectangle(card.Right - Theme.S(14) - Theme.S(190), card.Y, Theme.S(190), card.Height),
                    expired ? Theme.Danger : Theme.TextMint,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.Right);

                y += Theme.S(42) + Theme.S(10);
            }

            if (cfg.SalaryEnabled && cfg.SalaryMonthly > 0m)
            {
                SalaryEarnings earnings = SalaryCalculator.Compute(cfg, now, state);
                Rectangle card = new Rectangle(padX, y, right - padX, Theme.S(62));
                using (GraphicsPath path = Theme.RoundRect(card, Theme.S(9)))
                using (SolidBrush brush = new SolidBrush(Theme.Card))
                {
                    g.FillPath(brush, path);
                }

                int leftX = card.X + Theme.S(14);
                int rightEdge = card.Right - Theme.S(14);
                Rectangle labelToday = new Rectangle(leftX, card.Y + Theme.S(5), Theme.S(120), Theme.S(24));
                Rectangle labelMonth = new Rectangle(leftX, card.Y + Theme.S(31), Theme.S(120), Theme.S(24));
                Rectangle valueToday = new Rectangle(rightEdge - Theme.S(190), labelToday.Y, Theme.S(190), Theme.S(24));
                Rectangle valueMonth = new Rectangle(rightEdge - Theme.S(190), labelMonth.Y, Theme.S(190), Theme.S(24));

                TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                                        TextFormatFlags.VerticalCenter;
                TextRenderer.DrawText(g, "今日已赚", fontValue, labelToday, Theme.TextSecondary, flags | TextFormatFlags.Left);
                TextRenderer.DrawText(g, "¥" + earnings.Today.ToString("N2", CultureInfo.InvariantCulture),
                    fontMoney, valueToday, Theme.Green, flags | TextFormatFlags.Right);
                TextRenderer.DrawText(g, "本月已赚", fontValue, labelMonth, Theme.TextSecondary, flags | TextFormatFlags.Left);
                TextRenderer.DrawText(g, "¥" + earnings.Month.ToString("N2", CultureInfo.InvariantCulture),
                    fontMoney, valueMonth, Theme.TextMint, flags | TextFormatFlags.Right);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Native.DragWindow(this);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Hide();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!ExitAllowed && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
