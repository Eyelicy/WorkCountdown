using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WorkCountdown
{
    /// <summary>深色圆角输入框：Panel 负责画卡片和聚焦边框，内部是无边框 TextBox。</summary>
    internal class DarkField : Panel
    {
        public TextBox Box;
        private readonly int padX;

        public DarkField(string text, Font font, int height, int padX)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            this.padX = padX;

            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = Theme.Card;
            Box.ForeColor = Theme.TextPrimary;
            Box.Font = font;
            Box.Text = text == null ? "" : text;
            Box.ShortcutsEnabled = true;
            Controls.Add(Box);
            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            Box.TextChanged += delegate { Invalidate(); };

            Height = height;
        }

        public string Value
        {
            get { return Box.Text; }
            set { Box.Text = value; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutBox();
        }

        private void LayoutBox()
        {
            if (Box == null) return;
            int pad = Theme.S(padX);
            int boxHeight = Math.Max(Box.PreferredHeight, Theme.S(18));
            Box.SetBounds(pad, Math.Max(0, (Height - boxHeight) / 2), Math.Max(10, Width - pad * 2), boxHeight);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
            using (SolidBrush brush = new SolidBrush(Theme.Card))
            {
                g.FillPath(brush, path);
            }
            bool focused = Box.Focused;
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
            using (Pen pen = new Pen(focused ? Theme.Green : Theme.Border, focused ? 1.6f : 1f))
            {
                g.DrawPath(pen, path);
            }
        }
    }

    /// <summary>时间选择卡片：上方小标题，下方显示时间，点击弹出时 / 分选择器。</summary>
    internal class TimeCard : Panel
    {
        private readonly string caption;
        private readonly Font captionFont;
        private readonly Font valueFont;
        private int hour;
        private int minute;
        private bool hover;
        private TimeDropDown popup;

        public TimeCard(string caption, string value, Font valueFont)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            this.caption = caption;
            this.valueFont = valueFont;
            captionFont = Theme.Ui(8.5f, FontStyle.Regular);
            Cursor = Cursors.Hand;
            SetValue(value);
        }

        public string Value
        {
            get { return hour.ToString("00") + ":" + minute.ToString("00"); }
            set { SetValue(value); }
        }

        private void SetValue(string text)
        {
            TimeSpan ts;
            if (!Config.TryParseTime(text, out ts)) ts = TimeSpan.Zero;
            hour = ts.Hours;
            minute = ts.Minutes;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            TogglePopup();
        }

        private void TogglePopup()
        {
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
                popup = null;
                return;
            }
            TimeDropDown dropdown = new TimeDropDown(hour, minute, delegate(int h, int m)
            {
                hour = h;
                minute = m;
                Invalidate();
            });
            dropdown.FormClosed += delegate
            {
                if (popup == dropdown) popup = null;
                Invalidate();
            };
            popup = dropdown;
            dropdown.ShowAt(this, FindForm());
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(10)))
            using (SolidBrush brush = new SolidBrush(Theme.Card))
            {
                g.FillPath(brush, path);
            }

            bool active = popup != null && !popup.IsDisposed;
            Color border = active ? Theme.Green : (hover ? Theme.Mix(Theme.Border, Theme.Green, 0.5) : Theme.Border);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(10)))
            using (Pen pen = new Pen(border, active || hover ? 1.6f : 1f))
            {
                g.DrawPath(pen, path);
            }

            int pad = Theme.S(14);
            TextRenderer.DrawText(g, caption, captionFont,
                new Rectangle(pad, 0, Width - pad * 2, Theme.S(28)),
                Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);

            TextRenderer.DrawText(g, Value, valueFont,
                new Rectangle(pad, Theme.S(28), Width - pad * 2 - Theme.S(18), Height - Theme.S(28)),
                Theme.TextPrimary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Left);

            TextRenderer.DrawText(g, "▾", Theme.Ui(8.5f, FontStyle.Regular),
                new Rectangle(Width - pad - Theme.S(14), Theme.S(28), Theme.S(14), Height - Theme.S(28)),
                Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.HorizontalCenter);
        }
    }

    /// <summary>时 / 分选择弹层中的单列列表，自带滚轮与细滚动条。</summary>
    internal class TimeColumn : Control
    {
        private string[] items;
        private readonly int rowHeight = Theme.S(22);
        private int selected;
        private int top;
        private int hover = -1;

        public event EventHandler SelectionChanged;

        public TimeColumn(int count, int selected)
        {
            Init(BuildNumbers(count), selected);
        }

        public TimeColumn(string[] labels, int selected)
        {
            Init(labels, selected);
        }

        private void Init(string[] labels, int selected)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Theme.Card;
            Font = Theme.Num(10f, FontStyle.Regular);
            items = labels;
            this.selected = Math.Max(0, Math.Min(labels.Length - 1, selected));
        }

        private static string[] BuildNumbers(int count)
        {
            string[] labels = new string[count];
            for (int i = 0; i < count; i++) labels[i] = i.ToString("00");
            return labels;
        }

        public void SetItems(string[] labels, int selected)
        {
            items = labels;
            this.selected = Math.Max(0, Math.Min(labels.Length - 1, selected));
            if (top > MaxTop) top = MaxTop;
            EnsureVisible();
            Invalidate();
        }

        public int SelectedIndex
        {
            get { return selected; }
        }

        private int VisibleRows
        {
            get { return Math.Max(1, Height / rowHeight); }
        }

        private int MaxTop
        {
            get { return Math.Max(0, items.Length - VisibleRows); }
        }

        private void EnsureVisible()
        {
            int rows = VisibleRows;
            if (selected < top) top = selected;
            if (selected >= top + rows) top = selected - rows + 1;
            if (top > MaxTop) top = MaxTop;
            if (top < 0) top = 0;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            EnsureVisible();
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Card);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int rows = VisibleRows;
            bool scrollable = items.Length > rows;
            int barWidth = scrollable ? Theme.S(3) : 0;
            int textWidth = Width - (scrollable ? barWidth + Theme.S(4) : 0);

            for (int r = 0; r < rows; r++)
            {
                int index = top + r;
                if (index >= items.Length) break;
                Rectangle cell = new Rectangle(0, r * rowHeight, textWidth, rowHeight);
                Color back = index == selected ? Theme.Green : (index == hover ? Theme.CardSoft : Theme.Card);
                using (SolidBrush brush = new SolidBrush(back))
                {
                    g.FillRectangle(brush, cell);
                }
                Color fore = index == selected
                    ? (Theme.IsLight ? Color.White : Color.FromArgb(8, 20, 12))
                    : Theme.TextPrimary;
                TextRenderer.DrawText(g, items[index], Font,
                    new Rectangle(cell.X, cell.Y, cell.Width, rowHeight), fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }

            if (scrollable)
            {
                int thumbHeight = Math.Max(Theme.S(18), Height * rows / items.Length);
                int maxTop = MaxTop;
                int thumbY = maxTop <= 0 ? 0 : (Height - thumbHeight) * top / maxTop;
                Rectangle track = new Rectangle(Width - barWidth, 0, barWidth, Height);
                using (SolidBrush brush = new SolidBrush(Theme.CardSoft))
                {
                    g.FillRectangle(brush, track);
                }
                using (SolidBrush brush = new SolidBrush(Theme.Border))
                {
                    g.FillRectangle(brush, new Rectangle(Width - barWidth, thumbY, barWidth, thumbHeight));
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            int index = top + e.Y / rowHeight;
            if (index < 0 || index >= items.Length) return;
            if (index == selected) return;
            selected = index;
            EnsureVisible();
            Invalidate();
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = top + e.Y / rowHeight;
            if (index >= items.Length) index = -1;
            if (index != hover)
            {
                hover = index;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1)
            {
                hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ScrollBy(e.Delta);
        }

        public void ScrollBy(int delta)
        {
            top -= delta / 120;
            if (top > MaxTop) top = MaxTop;
            if (top < 0) top = 0;
            Invalidate();
        }
    }

    /// <summary>时 / 分选择弹层。</summary>
    internal class TimeDropDown : Form
    {
        private readonly TimeColumn hourColumn;
        private readonly TimeColumn minuteColumn;
        private readonly Action<int, int> onChanged;

        public TimeDropDown(int hour, int minute, Action<int, int> onChanged)
        {
            this.onChanged = onChanged;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Card;
            DoubleBuffered = true;
            KeyPreview = true;
            ClientSize = new Size(Theme.S(154), Theme.S(254));

            hourColumn = new TimeColumn(24, hour);
            hourColumn.SetBounds(Theme.S(8), Theme.S(26), Theme.S(62), Theme.S(220));
            minuteColumn = new TimeColumn(60, minute);
            minuteColumn.SetBounds(Theme.S(84), Theme.S(26), Theme.S(62), Theme.S(220));
            Controls.Add(hourColumn);
            Controls.Add(minuteColumn);

            hourColumn.SelectionChanged += delegate { NotifyChanged(); };
            minuteColumn.SelectionChanged += delegate { NotifyChanged(); };

            Deactivate += delegate { Close(); };
            UpdateRegion();
        }

        private void NotifyChanged()
        {
            if (onChanged != null) onChanged(hourColumn.SelectedIndex, minuteColumn.SelectedIndex);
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Point p = PointToClient(MousePosition);
            if (hourColumn.Bounds.Contains(p)) hourColumn.ScrollBy(e.Delta);
            else if (minuteColumn.Bounds.Contains(p)) minuteColumn.ScrollBy(e.Delta);
        }

        public void ShowAt(Control anchor, Form owner)
        {
            Rectangle area = Screen.FromControl(anchor).WorkingArea;
            Point origin = anchor.PointToScreen(Point.Empty);
            int x = origin.X;
            int y = origin.Y + anchor.Height + Theme.S(4);
            if (y + Height > area.Bottom) y = origin.Y - Height - Theme.S(4);
            if (x + Width > area.Right) x = area.Right - Width;
            if (x < area.Left) x = area.Left;
            if (y < area.Top) y = area.Top;
            Location = new Point(x, y);
            if (owner != null) Show(owner);
            else Show();
            Activate();
        }

        private void UpdateRegion()
        {
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0, 0, Width, Height), Theme.S(10)))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Card);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Font captionFont = Theme.Ui(8.5f, FontStyle.Regular);
            try
            {
                TextRenderer.DrawText(g, "时", captionFont,
                    new Rectangle(Theme.S(8), Theme.S(6), Theme.S(62), Theme.S(18)), Theme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "分", captionFont,
                    new Rectangle(Theme.S(84), Theme.S(6), Theme.S(62), Theme.S(18)), Theme.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
            finally
            {
                captionFont.Dispose();
            }
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
                Theme.S(10)))
            using (Pen pen = new Pen(Theme.Border))
            {
                g.DrawPath(pen, path);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                return;
            }
            base.OnKeyDown(e);
        }
    }

    /// <summary>目标时间卡片：点击弹出 年 / 月 / 日 / 时 / 分 选择器。</summary>
    internal class DateCard : Panel
    {
        private readonly Font valueFont;
        private DateTime value;
        private bool hasValue;
        private bool hover;
        private DateTimeDropDown popup;

        public DateCard(string text, Font valueFont)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            this.valueFont = valueFont;
            Cursor = Cursors.Hand;

            DateTime parsed;
            if (Config.TryParseWhen(text, out parsed))
            {
                value = parsed;
                hasValue = true;
            }
            else
            {
                value = DateTime.Today.AddHours(20);
                hasValue = false;
            }
        }

        public DateTime Value
        {
            get { return value; }
        }

        public bool HasValue
        {
            get { return hasValue; }
        }

        public string ValueText
        {
            get { return hasValue ? value.ToString("yyyy-MM-dd HH:mm") : ""; }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            TogglePopup();
        }

        private void TogglePopup()
        {
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
                popup = null;
                return;
            }
            DateTimeDropDown dropdown = new DateTimeDropDown(hasValue ? value : DateTime.Today.AddHours(20),
                delegate(DateTime picked)
                {
                    value = picked;
                    hasValue = true;
                    Invalidate();
                });
            dropdown.FormClosed += delegate
            {
                if (popup == dropdown) popup = null;
                Invalidate();
            };
            popup = dropdown;
            dropdown.ShowAt(this, FindForm());
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
            using (SolidBrush brush = new SolidBrush(Theme.Card))
            {
                g.FillPath(brush, path);
            }

            bool active = popup != null && !popup.IsDisposed;
            Color border = active ? Theme.Green : (hover ? Theme.Mix(Theme.Border, Theme.Green, 0.5) : Theme.Border);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
            using (Pen pen = new Pen(border, active || hover ? 1.6f : 1f))
            {
                g.DrawPath(pen, path);
            }

            int pad = Theme.S(12);
            string text = hasValue ? value.ToString("yyyy-MM-dd HH:mm") : "选择目标时间";
            TextRenderer.DrawText(g, text, valueFont,
                new Rectangle(pad, 0, Width - pad * 2 - Theme.S(16), Height),
                hasValue ? Theme.TextPrimary : Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(g, "▾", Theme.Ui(8.5f, FontStyle.Regular),
                new Rectangle(Width - pad - Theme.S(14), 0, Theme.S(14), Height),
                Theme.TextSecondary,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.HorizontalCenter);
        }
    }

    /// <summary>年 / 月 / 日 / 时 / 分选择弹层。</summary>
    internal class DateTimeDropDown : Form
    {
        private readonly int firstYear;
        private readonly TimeColumn yearColumn;
        private readonly TimeColumn monthColumn;
        private readonly TimeColumn dayColumn;
        private readonly TimeColumn hourColumn;
        private readonly TimeColumn minuteColumn;
        private readonly Action<DateTime> onChanged;

        public DateTimeDropDown(DateTime value, Action<DateTime> onChanged)
        {
            this.onChanged = onChanged;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Card;
            DoubleBuffered = true;
            KeyPreview = true;
            ClientSize = new Size(Theme.S(294), Theme.S(254));

            int today = DateTime.Today.Year;
            firstYear = Math.Min(value.Year, today);
            int lastYear = Math.Max(value.Year, today + 10);
            string[] years = new string[lastYear - firstYear + 1];
            for (int i = 0; i < years.Length; i++) years[i] = (firstYear + i).ToString();

            yearColumn = new TimeColumn(years, value.Year - firstYear);
            monthColumn = new TimeColumn(MonthLabels(), value.Month - 1);
            dayColumn = new TimeColumn(DayLabels(value.Year, value.Month), value.Day - 1);
            hourColumn = new TimeColumn(24, value.Hour);
            minuteColumn = new TimeColumn(60, value.Minute);

            int y = Theme.S(26);
            int h = Theme.S(220);
            yearColumn.SetBounds(Theme.S(8), y, Theme.S(58), h);
            monthColumn.SetBounds(Theme.S(72), y, Theme.S(40), h);
            dayColumn.SetBounds(Theme.S(118), y, Theme.S(40), h);
            hourColumn.SetBounds(Theme.S(164), y, Theme.S(58), h);
            minuteColumn.SetBounds(Theme.S(228), y, Theme.S(58), h);

            Controls.Add(yearColumn);
            Controls.Add(monthColumn);
            Controls.Add(dayColumn);
            Controls.Add(hourColumn);
            Controls.Add(minuteColumn);

            yearColumn.SelectionChanged += delegate { UpdateDays(); };
            monthColumn.SelectionChanged += delegate { UpdateDays(); };
            dayColumn.SelectionChanged += delegate { NotifyChanged(); };
            hourColumn.SelectionChanged += delegate { NotifyChanged(); };
            minuteColumn.SelectionChanged += delegate { NotifyChanged(); };

            Deactivate += delegate { Close(); };
            UpdateRegion();
        }

        private int YearValue
        {
            get { return firstYear + yearColumn.SelectedIndex; }
        }

        private static string[] MonthLabels()
        {
            string[] labels = new string[12];
            for (int i = 0; i < 12; i++) labels[i] = (i + 1).ToString("00");
            return labels;
        }

        private static string[] DayLabels(int year, int month)
        {
            int days = DateTime.DaysInMonth(year, month);
            string[] labels = new string[days];
            for (int i = 0; i < days; i++) labels[i] = (i + 1).ToString("00");
            return labels;
        }

        private void UpdateDays()
        {
            int days = DateTime.DaysInMonth(YearValue, monthColumn.SelectedIndex + 1);
            int day = Math.Min(dayColumn.SelectedIndex, days - 1);
            dayColumn.SetItems(DayLabels(YearValue, monthColumn.SelectedIndex + 1), day);
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            if (onChanged == null) return;
            onChanged(new DateTime(YearValue, monthColumn.SelectedIndex + 1, dayColumn.SelectedIndex + 1,
                hourColumn.SelectedIndex, minuteColumn.SelectedIndex, 0));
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Point p = PointToClient(MousePosition);
            Control[] columns = { yearColumn, monthColumn, dayColumn, hourColumn, minuteColumn };
            for (int i = 0; i < columns.Length; i++)
            {
                if (columns[i].Bounds.Contains(p))
                {
                    ((TimeColumn)columns[i]).ScrollBy(e.Delta);
                    break;
                }
            }
        }

        public void ShowAt(Control anchor, Form owner)
        {
            Rectangle area = Screen.FromControl(anchor).WorkingArea;
            Point origin = anchor.PointToScreen(Point.Empty);
            int x = origin.X;
            int y = origin.Y + anchor.Height + Theme.S(4);
            if (y + Height > area.Bottom) y = origin.Y - Height - Theme.S(4);
            if (x + Width > area.Right) x = area.Right - Width;
            if (x < area.Left) x = area.Left;
            if (y < area.Top) y = area.Top;
            Location = new Point(x, y);
            if (owner != null) Show(owner);
            else Show();
            Activate();
        }

        private void UpdateRegion()
        {
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0, 0, Width, Height), Theme.S(10)))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Card);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Font captionFont = Theme.Ui(8.5f, FontStyle.Regular);
            try
            {
                string[] captions = { "年", "月", "日", "时", "分" };
                int[] xs = { 8, 72, 118, 164, 228 };
                int[] widths = { 58, 40, 40, 58, 58 };
                for (int i = 0; i < captions.Length; i++)
                {
                    TextRenderer.DrawText(g, captions[i], captionFont,
                        new Rectangle(Theme.S(xs[i]), Theme.S(6), Theme.S(widths[i]), Theme.S(18)),
                        Theme.TextSecondary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                }
            }
            finally
            {
                captionFont.Dispose();
            }
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
                Theme.S(10)))
            using (Pen pen = new Pen(Theme.Border))
            {
                g.DrawPath(pen, path);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                return;
            }
            base.OnKeyDown(e);
        }
    }

    /// <summary>无原生滚动条的滚动容器，右侧自绘细滚动条。</summary>
    internal class ScrollHost : Panel
    {
        public event EventHandler ScrollChanged;

        private int maxScroll;
        private int scrollY;
        private bool dragging;
        private int dragOffset;

        public ScrollHost()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        public int ScrollY
        {
            get { return scrollY; }
        }

        public void SetContentHeight(int height)
        {
            maxScroll = Math.Max(0, height - ClientSize.Height);
            if (scrollY > maxScroll)
            {
                scrollY = maxScroll;
                RaiseScroll();
            }
            Invalidate();
        }

        public void ScrollToBottom()
        {
            if (scrollY == maxScroll) return;
            scrollY = maxScroll;
            RaiseScroll();
        }

        public void ScrollBy(int delta)
        {
            ScrollTo(scrollY - delta / 120 * Theme.S(52));
        }

        private void RaiseScroll()
        {
            if (ScrollChanged != null) ScrollChanged(this, EventArgs.Empty);
            Invalidate();
        }

        private void ScrollTo(int y)
        {
            if (y < 0) y = 0;
            if (y > maxScroll) y = maxScroll;
            if (y == scrollY) return;
            scrollY = y;
            RaiseScroll();
        }

        private int BarWidth
        {
            get { return Theme.S(4); }
        }

        private int ThumbHeight()
        {
            int content = ClientSize.Height + maxScroll;
            if (content <= 0) return ClientSize.Height;
            int height = ClientSize.Height * ClientSize.Height / content;
            return Math.Max(Theme.S(20), height);
        }

        private Rectangle ThumbRect()
        {
            int height = ThumbHeight();
            int y = maxScroll <= 0 ? 0 : (ClientSize.Height - height) * scrollY / maxScroll;
            return new Rectangle(Width - BarWidth - Theme.S(1), y, BarWidth, height);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Bg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (maxScroll <= 0) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(Width - BarWidth - Theme.S(1), 0, BarWidth, Height);
            using (GraphicsPath path = Theme.RoundRect(track, BarWidth / 2f))
            using (SolidBrush brush = new SolidBrush(Theme.CardSoft))
            {
                g.FillPath(brush, path);
            }
            Rectangle thumb = ThumbRect();
            using (GraphicsPath path = Theme.RoundRect(thumb, BarWidth / 2f))
            using (SolidBrush brush = new SolidBrush(Theme.TextSecondary))
            {
                g.FillPath(brush, path);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || maxScroll <= 0) return;
            if (e.X < Width - Theme.S(12)) return;
            Rectangle thumb = ThumbRect();
            if (thumb.Contains(e.Location))
            {
                dragOffset = e.Y - thumb.Y;
            }
            else
            {
                dragOffset = thumb.Height / 2;
                ScrollTo(maxScroll * (e.Y - dragOffset) / Math.Max(1, Height - thumb.Height));
            }
            dragging = true;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            int height = ThumbHeight();
            int free = Math.Max(1, Height - height);
            ScrollTo(maxScroll * (e.Y - dragOffset) / free);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
            Capture = false;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ScrollBy(e.Delta);
        }
    }

    /// <summary>圆角按钮。</summary>
    internal class PillButton : Control
    {
        public Color FillColor = Theme.Green;
        public Color TextColor = Color.FromArgb(8, 20, 12);
        public Color BorderColor = Color.Transparent;
        private bool hover;
        private bool down;

        public PillButton(string text)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = text;
            Font = Theme.Ui(9.5f, FontStyle.Regular);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            Height = Theme.S(40);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            down = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            down = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            down = false;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill = FillColor;
            if (fill.A > 0)
            {
                if (hover) fill = Theme.Mix(fill, Color.White, 0.10);
                if (down) fill = Theme.Mix(fill, Color.Black, 0.10);
                using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    g.FillPath(brush, path);
                }
            }
            if (BorderColor.A > 0)
            {
                using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
                using (Pen pen = new Pen(hover ? Theme.Mix(BorderColor, Color.White, 0.2) : BorderColor, 1f))
                {
                    g.DrawPath(pen, path);
                }
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>深色开关。</summary>
    internal class ToggleSwitch : Control
    {
        private bool checkedState;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            Size = new Size(Theme.S(40), Theme.S(22));
        }

        public bool Checked
        {
            get { return checkedState; }
            set
            {
                if (checkedState == value) return;
                checkedState = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Checked = !Checked;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Height;
            int w = Width;
            RectangleF track = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
            using (GraphicsPath path = Theme.RoundRect(track, h / 2f))
            using (SolidBrush brush = new SolidBrush(checkedState ? Theme.Green : Theme.CardSoft))
            {
                g.FillPath(brush, path);
            }
            int knob = h - Theme.S(6);
            float x = checkedState ? w - knob - Theme.S(3) : Theme.S(3);
            Color knobColor = checkedState
                ? Color.FromArgb(10, 30, 16)
                : (Theme.IsLight ? Color.White : Color.FromArgb(200, 208, 216));
            using (SolidBrush brush = new SolidBrush(knobColor))
            {
                g.FillEllipse(brush, x, Theme.S(3), knob, knob);
            }
        }
    }

    /// <summary>快捷键输入卡片：点击后按下组合键即可设置。</summary>
    internal class HotkeyField : Panel
    {
        private readonly Font valueFont;
        private Hotkey hotkey = new Hotkey();
        private bool capturing;
        private bool hover;
        private string flash = "";

        public event EventHandler Changed;

        public HotkeyField(string text)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Theme.Bg;
            valueFont = Theme.Num(9.5f, FontStyle.Regular);
            Cursor = Cursors.Hand;
            hotkey = Hotkey.Parse(text);
        }

        public string Value
        {
            get { return hotkey.ConfigText; }
        }

        public bool IsCapturing
        {
            get { return capturing; }
        }

        public void SetValue(string text)
        {
            hotkey = Hotkey.Parse(text);
            Invalidate();
        }

        public void CancelCapture()
        {
            if (!capturing) return;
            capturing = false;
            flash = "";
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (capturing) return;
            capturing = true;
            flash = "";
            Focus();
            Invalidate();
        }

        protected override void OnLeave(EventArgs e)
        {
            base.OnLeave(e);
            CancelCapture();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (capturing)
            {
                HandleKey(keyData);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (capturing)
            {
                HandleKey(e.KeyData);
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        private void HandleKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            int modifiers = 0;
            if ((keyData & Keys.Control) != 0) modifiers |= Hotkey.Control;
            if ((keyData & Keys.Alt) != 0) modifiers |= Hotkey.Alt;
            if ((keyData & Keys.Shift) != 0) modifiers |= Hotkey.Shift;

            if (key == Keys.Escape)
            {
                CancelCapture();
                return;
            }
            if (key == Keys.Delete || key == Keys.Back)
            {
                hotkey = new Hotkey();
                capturing = false;
                flash = "";
                Invalidate();
                RaiseChanged();
                return;
            }
            if (Hotkey.IsModifierKey(key)) return;
            if (!Hotkey.IsValid(key, modifiers))
            {
                flash = "需搭配 Ctrl / Alt / Shift";
                Invalidate();
                return;
            }

            hotkey = new Hotkey(modifiers, (int)key);
            capturing = false;
            flash = "";
            Invalidate();
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
            using (SolidBrush brush = new SolidBrush(Theme.Card))
            {
                g.FillPath(brush, path);
            }

            Color border = capturing ? Theme.Green : (hover ? Theme.Mix(Theme.Border, Theme.Green, 0.5) : Theme.Border);
            using (GraphicsPath path = Theme.RoundRect(rect, Theme.S(9)))
            using (Pen pen = new Pen(border, capturing || hover ? 1.6f : 1f))
            {
                g.DrawPath(pen, path);
            }

            string text;
            Color color;
            if (capturing)
            {
                text = flash.Length > 0 ? flash : "请按下快捷键…";
                color = flash.Length > 0 ? Theme.Danger : Theme.Green;
            }
            else if (hotkey.IsEmpty)
            {
                text = "点击设置";
                color = Theme.TextSecondary;
            }
            else
            {
                text = hotkey.Display;
                color = Theme.TextPrimary;
            }

            int pad = Theme.S(12);
            TextRenderer.DrawText(g, text, valueFont,
                new Rectangle(pad, 0, Width - pad * 2, Height), color,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>倒计时一行：名称 + 目标时间 + 删除。</summary>
    internal class AccountRow : Panel
    {
        public DarkField NameField;
        public DateCard WhenField;
        public Label DeleteLabel;

        public event EventHandler DeleteRequested;

        public AccountRow(string name, string when)
        {
            BackColor = Theme.Bg;

            NameField = new DarkField(name, Theme.Ui(9.5f, FontStyle.Regular), Theme.S(44), 12);
            WhenField = new DateCard(when, Theme.Num(9.5f, FontStyle.Regular));

            DeleteLabel = new Label();
            DeleteLabel.Text = "×";
            DeleteLabel.Font = new Font("Segoe UI", 11f);
            DeleteLabel.ForeColor = Theme.TextSecondary;
            DeleteLabel.BackColor = Theme.Bg;
            DeleteLabel.TextAlign = ContentAlignment.MiddleCenter;
            DeleteLabel.Cursor = Cursors.Hand;
            DeleteLabel.MouseEnter += delegate { DeleteLabel.ForeColor = Theme.Danger; };
            DeleteLabel.MouseLeave += delegate { DeleteLabel.ForeColor = Theme.TextSecondary; };
            DeleteLabel.Click += delegate
            {
                if (DeleteRequested != null) DeleteRequested(this, EventArgs.Empty);
            };

            Controls.Add(NameField);
            Controls.Add(WhenField);
            Controls.Add(DeleteLabel);

            Height = Theme.S(44);
        }

        public string NameValue
        {
            get { return NameField.Value; }
        }

        public string WhenValue
        {
            get { return WhenField.ValueText; }
        }

        public void FocusName()
        {
            NameField.Box.Focus();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
        }

        private void LayoutChildren()
        {
            if (NameField == null || WhenField == null || DeleteLabel == null) return;
            int nameWidth = Theme.S(138);
            int deleteWidth = Theme.S(30);
            int gap = Theme.S(8);
            int whenWidth = Math.Max(Theme.S(80), Width - nameWidth - deleteWidth - gap * 2);
            NameField.SetBounds(0, 0, nameWidth, Height);
            WhenField.SetBounds(nameWidth + gap, 0, whenWidth, Height);
            DeleteLabel.SetBounds(Width - deleteWidth, (Height - deleteWidth) / 2, deleteWidth, deleteWidth);
        }
    }

    internal static class IconFactory
    {
        public static Icon Create(string text)
        {
            using (Bitmap bmp = new Bitmap(16, 16))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    // 托盘图标固定使用亮绿色，保证任务栏上清晰可见（不随主题变化）
                    using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, 15f, 15f), 4f))
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(62, 224, 122)))
                    {
                        g.FillPath(brush, path);
                    }
                    if (!string.IsNullOrEmpty(text))
                    {
                        using (Font font = new Font("Segoe UI", 8.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                        {
                            TextRenderer.DrawText(g, text, font, new Rectangle(0, 0, 16, 16),
                                Color.FromArgb(8, 24, 12),
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                        }
                    }
                }
                IntPtr handle = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(handle))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    Native.DestroyIcon(handle);
                }
            }
        }
    }
}
