using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal class SettingsForm : Form
    {
        private readonly Config cfg;
        private readonly Action<Config> onSaved;

        private readonly Font fontTitle;
        private readonly Font fontSection;
        private readonly Font fontHint;
        private readonly Font fontLabel;
        private readonly Font fontError;

        private TimeCard startCard;
        private TimeCard endCard;
        private TimeCard lunchStartCard;
        private TimeCard lunchEndCard;
        private TimeCard lunchStartBCard;
        private TimeCard lunchEndBCard;
        private ToggleSwitch lunchToggle;
        private ToggleSwitch rotateToggle;
        private Label rotateHintLabel;
        private ToggleSwitch salaryToggle;
        private DarkField salaryField;
        private PillButton salaryWorkdayButton;
        private PillButton salaryDailyButton;
        private ScrollHost rowsHost;
        private ToggleSwitch autoToggle;
        private HotkeyField hotkeyField;
        private ToolTip tips;
        private PillButton themeSystemButton;
        private PillButton themeDarkButton;
        private PillButton themeLightButton;
        private string themeMode;
        private string salaryMode;
        private Label errorLabel;
        private PillButton saveButton;
        private PillButton cancelButton;
        private Label updateStatusLabel;
        private PillButton updateButton;
        private readonly List<AccountRow> rows = new List<AccountRow>();
        private readonly Dictionary<Control, int> rotateShiftTops = new Dictionary<Control, int>();
        private bool layoutBusy;

        public event EventHandler UpdateCheckRequested;

        public SettingsForm(Config cfg, Action<Config> onSaved)
        {
            this.cfg = cfg;
            this.onSaved = onSaved;
            themeMode = Config.NormalizeTheme(cfg.ThemeMode);
            salaryMode = cfg.SalaryByWorkday ? "workdays" : "daily";

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            KeyPreview = true;
            Text = "设置";
            Font = Theme.Ui(9f, FontStyle.Regular);
            ClientSize = new Size(Theme.S(470), Theme.S(988));

            fontTitle = Theme.Ui(15f, FontStyle.Bold);
            fontSection = Theme.Ui(8.5f, FontStyle.Bold);
            fontHint = Theme.Ui(8.5f, FontStyle.Regular);
            fontLabel = Theme.Ui(9.5f, FontStyle.Regular);
            fontError = Theme.Ui(8.5f, FontStyle.Regular);

            BuildUi();
            UpdateRegion();
        }

        private void BuildUi()
        {
            Label title = MakeLabel("设置", fontTitle, Theme.TextPrimary,
                Theme.S(24), Theme.S(16), Theme.S(200), Theme.S(36), ContentAlignment.MiddleLeft);
            title.Cursor = Cursors.SizeAll;
            title.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) Native.DragWindow(this);
            };
            Controls.Add(title);

            Label close = MakeLabel("×", new Font("Segoe UI", 13f), Theme.TextSecondary,
                Theme.S(470) - Theme.S(54), Theme.S(14), Theme.S(34), Theme.S(34),
                ContentAlignment.MiddleCenter);
            close.Cursor = Cursors.Hand;
            close.MouseEnter += delegate { close.ForeColor = Theme.TextPrimary; };
            close.MouseLeave += delegate { close.ForeColor = Theme.TextSecondary; };
            close.Click += delegate { Close(); };
            Controls.Add(close);

            Controls.Add(MakeLabel("上下班时间", fontSection, Theme.TextSecondary,
                Theme.S(24), Theme.S(64), Theme.S(220), Theme.S(20), ContentAlignment.MiddleLeft));

            startCard = new TimeCard("上班时间", Config.FormatTime(cfg.Start), Theme.Num(15f, FontStyle.Bold));
            startCard.SetBounds(Theme.S(24), Theme.S(88), Theme.S(205), Theme.S(68));
            Controls.Add(startCard);

            endCard = new TimeCard("下班时间", Config.FormatTime(cfg.End), Theme.Num(15f, FontStyle.Bold));
            endCard.SetBounds(Theme.S(241), Theme.S(88), Theme.S(205), Theme.S(68));
            Controls.Add(endCard);

            Controls.Add(MakeLabel("24 小时制，支持跨天（例如 20:00 → 06:00）", fontHint, Theme.TextSecondary,
                Theme.S(24), Theme.S(162), Theme.S(422), Theme.S(18), ContentAlignment.MiddleLeft));

            Controls.Add(MakeLabel("午休时间", fontSection, Theme.TextSecondary,
                Theme.S(24), Theme.S(196), Theme.S(160), Theme.S(22), ContentAlignment.MiddleLeft));

            lunchToggle = new ToggleSwitch();
            lunchToggle.Checked = cfg.LunchEnabled;
            lunchToggle.SetBounds(Theme.S(406), Theme.S(197), Theme.S(40), Theme.S(22));
            Controls.Add(lunchToggle);

            Label lunchLabel = MakeLabel("启用午休", fontLabel, Theme.TextPrimary,
                Theme.S(310), Theme.S(193), Theme.S(92), Theme.S(26), ContentAlignment.MiddleRight);
            lunchLabel.Cursor = Cursors.Hand;
            lunchLabel.Click += delegate { lunchToggle.Checked = !lunchToggle.Checked; };
            Controls.Add(lunchLabel);

            rotateToggle = new ToggleSwitch();
            rotateToggle.Checked = cfg.LunchMonthlyRotate;
            rotateToggle.SetBounds(Theme.S(262), Theme.S(197), Theme.S(40), Theme.S(22));
            Controls.Add(rotateToggle);

            Label rotateLabel = MakeLabel("按月轮换", fontLabel, Theme.TextPrimary,
                Theme.S(176), Theme.S(193), Theme.S(80), Theme.S(26), ContentAlignment.MiddleRight);
            rotateLabel.Cursor = Cursors.Hand;
            rotateLabel.Click += delegate { rotateToggle.Checked = !rotateToggle.Checked; };
            Controls.Add(rotateLabel);

            lunchStartCard = new TimeCard("午休开始 A", Config.FormatTime(cfg.LunchStart), Theme.Num(15f, FontStyle.Bold));
            lunchStartCard.SetBounds(Theme.S(24), Theme.S(222), Theme.S(205), Theme.S(68));
            Controls.Add(lunchStartCard);

            lunchEndCard = new TimeCard("午休结束 A", Config.FormatTime(cfg.LunchEnd), Theme.Num(15f, FontStyle.Bold));
            lunchEndCard.SetBounds(Theme.S(241), Theme.S(222), Theme.S(205), Theme.S(68));
            Controls.Add(lunchEndCard);

            rotateHintLabel = MakeLabel("开启后：偶数月使用 A 方案，奇数月使用 B 方案",
                fontHint, Theme.TextSecondary,
                Theme.S(24), Theme.S(296), Theme.S(422), Theme.S(18), ContentAlignment.MiddleLeft);
            Controls.Add(rotateHintLabel);

            lunchStartBCard = new TimeCard("午休开始 B", Config.FormatTime(cfg.LunchStartB), Theme.Num(15f, FontStyle.Bold));
            lunchStartBCard.SetBounds(Theme.S(24), Theme.S(322), Theme.S(205), Theme.S(68));
            Controls.Add(lunchStartBCard);

            lunchEndBCard = new TimeCard("午休结束 B", Config.FormatTime(cfg.LunchEndB), Theme.Num(15f, FontStyle.Bold));
            lunchEndBCard.SetBounds(Theme.S(241), Theme.S(322), Theme.S(205), Theme.S(68));
            Controls.Add(lunchEndBCard);

            Label lunchHint = MakeLabel("午休时段不计入今日进度", fontHint, Theme.TextSecondary,
                Theme.S(24), Theme.S(396), Theme.S(422), Theme.S(18), ContentAlignment.MiddleLeft);
            Controls.Add(lunchHint);
            RegisterRotationShift(lunchHint);

            Label themeHeader = MakeLabel("外观主题", fontSection, Theme.TextSecondary,
                Theme.S(24), Theme.S(420), Theme.S(160), Theme.S(22), ContentAlignment.MiddleLeft);
            Controls.Add(themeHeader);
            RegisterRotationShift(themeHeader);

            themeSystemButton = MakeThemeButton("跟随系统", Theme.S(24), Theme.S(444), "system");
            themeDarkButton = MakeThemeButton("深色", Theme.S(168), Theme.S(444), "dark");
            themeLightButton = MakeThemeButton("浅色", Theme.S(312), Theme.S(444), "light");
            RegisterRotationShift(themeSystemButton);
            RegisterRotationShift(themeDarkButton);
            RegisterRotationShift(themeLightButton);

            Label themeHint = MakeLabel("跟随系统时，外观随 Windows 深浅色自动切换", fontHint, Theme.TextSecondary,
                Theme.S(24), Theme.S(484), Theme.S(422), Theme.S(18), ContentAlignment.MiddleLeft);
            Controls.Add(themeHint);
            RegisterRotationShift(themeHint);

            Label customHeader = MakeLabel("自定义倒计时", fontSection, Theme.TextSecondary,
                Theme.S(24), Theme.S(508), Theme.S(220), Theme.S(22), ContentAlignment.MiddleLeft);
            Controls.Add(customHeader);
            RegisterRotationShift(customHeader);

            Label add = MakeLabel("＋ 添加倒计时", fontLabel, Theme.Green,
                Theme.S(250), Theme.S(506), Theme.S(196), Theme.S(26), ContentAlignment.MiddleRight);
            add.Cursor = Cursors.Hand;
            add.MouseEnter += delegate { add.ForeColor = Theme.Mix(Theme.Green, Color.White, 0.25); };
            add.MouseLeave += delegate { add.ForeColor = Theme.Green; };
            add.Click += delegate
            {
                AccountRow row = AddRow("", "");
                RelayoutRows();
                rowsHost.ScrollToBottom();
                row.FocusName();
            };
            Controls.Add(add);
            RegisterRotationShift(add);

            rowsHost = new ScrollHost();
            rowsHost.SetBounds(Theme.S(24), Theme.S(538), Theme.S(422), Theme.S(112));
            rowsHost.Resize += delegate { RelayoutRows(); };
            rowsHost.ScrollChanged += delegate { RepositionRows(); };
            Controls.Add(rowsHost);
            RegisterRotationShift(rowsHost);

            for (int i = 0; i < cfg.Accounts.Count; i++)
            {
                AddRow(cfg.Accounts[i].Name, cfg.Accounts[i].Expiry.ToString("yyyy-MM-dd HH:mm"));
            }
            RelayoutRows();

            Label salaryHeader = MakeLabel("薪资", fontSection, Theme.TextSecondary,
                Theme.S(24), Theme.S(668), Theme.S(160), Theme.S(22), ContentAlignment.MiddleLeft);
            Controls.Add(salaryHeader);
            RegisterRotationShift(salaryHeader);

            salaryToggle = new ToggleSwitch();
            salaryToggle.Checked = cfg.SalaryEnabled;
            salaryToggle.SetBounds(Theme.S(406), Theme.S(668), Theme.S(40), Theme.S(22));
            Controls.Add(salaryToggle);
            RegisterRotationShift(salaryToggle);

            Label salaryLabel = MakeLabel("显示已赚", fontLabel, Theme.TextPrimary,
                Theme.S(310), Theme.S(664), Theme.S(92), Theme.S(26), ContentAlignment.MiddleRight);
            salaryLabel.Cursor = Cursors.Hand;
            salaryLabel.Click += delegate { salaryToggle.Checked = !salaryToggle.Checked; };
            Controls.Add(salaryLabel);
            RegisterRotationShift(salaryLabel);

            string salaryText = cfg.SalaryMonthly > 0m
                ? cfg.SalaryMonthly.ToString("0.##", CultureInfo.InvariantCulture)
                : "";
            salaryField = new DarkField(salaryText, Theme.Ui(10.5f, FontStyle.Bold), Theme.S(40), 12);
            salaryField.SetBounds(Theme.S(24), Theme.S(692), Theme.S(205), Theme.S(40));
            Controls.Add(salaryField);
            RegisterRotationShift(salaryField);

            salaryWorkdayButton = new PillButton("按工作日");
            salaryWorkdayButton.Font = Theme.Ui(9f, FontStyle.Bold);
            salaryWorkdayButton.SetBounds(Theme.S(241), Theme.S(692), Theme.S(98), Theme.S(40));
            salaryWorkdayButton.Click += delegate
            {
                salaryMode = "workdays";
                UpdateSalaryModeButtons();
            };
            Controls.Add(salaryWorkdayButton);
            RegisterRotationShift(salaryWorkdayButton);

            salaryDailyButton = new PillButton("按每日");
            salaryDailyButton.Font = Theme.Ui(9f, FontStyle.Bold);
            salaryDailyButton.SetBounds(Theme.S(347), Theme.S(692), Theme.S(99), Theme.S(40));
            salaryDailyButton.Click += delegate
            {
                salaryMode = "daily";
                UpdateSalaryModeButtons();
            };
            Controls.Add(salaryDailyButton);
            RegisterRotationShift(salaryDailyButton);

            Label salaryHint = MakeLabel("按工作日：扣除法定节假日并计入调休补班；按每日：÷ 当月自然日数",
                fontHint, Theme.TextSecondary,
                Theme.S(24), Theme.S(738), Theme.S(422), Theme.S(18), ContentAlignment.MiddleLeft);
            Controls.Add(salaryHint);
            RegisterRotationShift(salaryHint);

            autoToggle = new ToggleSwitch();
            autoToggle.Checked = cfg.AutoStart;
            autoToggle.SetBounds(Theme.S(24), Theme.S(770), Theme.S(40), Theme.S(22));
            Controls.Add(autoToggle);
            RegisterRotationShift(autoToggle);

            Label autoLabel = MakeLabel("开机自动启动", fontLabel, Theme.TextPrimary,
                Theme.S(74), Theme.S(764), Theme.S(220), Theme.S(34), ContentAlignment.MiddleLeft);
            autoLabel.Cursor = Cursors.Hand;
            autoLabel.Click += delegate { autoToggle.Checked = !autoToggle.Checked; };
            Controls.Add(autoLabel);
            RegisterRotationShift(autoLabel);

            Label hotkeyLabel = MakeLabel("显示 / 隐藏快捷键", fontLabel, Theme.TextPrimary,
                Theme.S(24), Theme.S(804), Theme.S(200), Theme.S(44), ContentAlignment.MiddleLeft);
            Controls.Add(hotkeyLabel);
            RegisterRotationShift(hotkeyLabel);

            hotkeyField = new HotkeyField(cfg.Hotkey);
            hotkeyField.SetBounds(Theme.S(248), Theme.S(804), Theme.S(198), Theme.S(44));
            Controls.Add(hotkeyField);
            RegisterRotationShift(hotkeyField);

            Label updateTitle = MakeLabel("更新检测", fontLabel, Theme.TextPrimary,
                Theme.S(24), Theme.S(856), Theme.S(80), Theme.S(40), ContentAlignment.MiddleLeft);
            Controls.Add(updateTitle);
            RegisterRotationShift(updateTitle);

            updateStatusLabel = MakeLabel("当前版本 v" + AppVersion.Current, fontHint, Theme.TextSecondary,
                Theme.S(104), Theme.S(856), Theme.S(222), Theme.S(40), ContentAlignment.MiddleLeft);
            Controls.Add(updateStatusLabel);
            RegisterRotationShift(updateStatusLabel);

            updateButton = new PillButton("检查更新");
            updateButton.FillColor = Theme.Card;
            updateButton.TextColor = Theme.TextPrimary;
            updateButton.BorderColor = Theme.Border;
            updateButton.Font = Theme.Ui(9f, FontStyle.Bold);
            updateButton.SetBounds(Theme.S(336), Theme.S(856), Theme.S(110), Theme.S(40));
            updateButton.Click += delegate
            {
                if (UpdateCheckRequested != null) UpdateCheckRequested(this, EventArgs.Empty);
            };
            Controls.Add(updateButton);
            RegisterRotationShift(updateButton);

            tips = new ToolTip();
            tips.SetToolTip(hotkeyField, "点击后按下组合键设置；按 Delete 清除，Esc 取消");

            errorLabel = MakeLabel("", fontError, Theme.Danger,
                Theme.S(24), Theme.S(904), Theme.S(422), Theme.S(22), ContentAlignment.MiddleLeft);
            Controls.Add(errorLabel);
            RegisterRotationShift(errorLabel);

            saveButton = new PillButton("保存");
            saveButton.FillColor = Theme.Green;
            saveButton.TextColor = Theme.IsLight ? Color.White : Color.FromArgb(8, 20, 12);
            saveButton.Font = Theme.Ui(9.5f, FontStyle.Bold);
            saveButton.SetBounds(Theme.S(336), Theme.S(932), Theme.S(110), Theme.S(40));
            saveButton.Click += delegate { SaveAndClose(); };
            Controls.Add(saveButton);
            RegisterRotationShift(saveButton);

            cancelButton = new PillButton("取消");
            cancelButton.FillColor = Theme.Card;
            cancelButton.TextColor = Theme.TextPrimary;
            cancelButton.BorderColor = Theme.Border;
            cancelButton.SetBounds(Theme.S(230), Theme.S(932), Theme.S(96), Theme.S(40));
            cancelButton.Click += delegate { Close(); };
            Controls.Add(cancelButton);
            RegisterRotationShift(cancelButton);

            UpdateThemeButtons();
            UpdateSalaryModeButtons();
            rotateToggle.CheckedChanged += delegate { ApplyRotateLayout(rotateToggle.Checked); };
            ApplyRotateLayout(rotateToggle.Checked);
        }

        public void SetUpdateStatus(string text, bool busy)
        {
            if (updateStatusLabel == null || updateStatusLabel.IsDisposed) return;
            updateStatusLabel.Text = text;
            updateStatusLabel.ForeColor = busy ? Theme.TextSecondary : Theme.TextPrimary;
            updateStatusLabel.Invalidate();
            if (updateButton != null && !updateButton.IsDisposed)
            {
                updateButton.Text = busy ? "请稍候" : "检查更新";
                updateButton.Invalidate();
            }
        }

        private PillButton MakeThemeButton(string text, int x, int y, string mode)
        {
            PillButton button = new PillButton(text);
            button.Font = Theme.Ui(9f, FontStyle.Bold);
            button.SetBounds(x, y, Theme.S(134), Theme.S(34));
            button.Click += delegate
            {
                themeMode = mode;
                UpdateThemeButtons();
            };
            Controls.Add(button);
            return button;
        }

        private void UpdateThemeButtons()
        {
            PillButton[] buttons = { themeSystemButton, themeDarkButton, themeLightButton };
            string[] modes = { "system", "dark", "light" };
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                bool selected = modes[i] == themeMode;
                buttons[i].FillColor = selected ? Theme.Green : Theme.CardSoft;
                buttons[i].TextColor = selected
                    ? (Theme.IsLight ? Color.White : Color.FromArgb(8, 20, 12))
                    : Theme.TextPrimary;
                buttons[i].BorderColor = selected ? Color.Transparent : Theme.Border;
                buttons[i].Invalidate();
            }
        }

        private void UpdateSalaryModeButtons()
        {
            PillButton[] buttons = { salaryWorkdayButton, salaryDailyButton };
            string[] modes = { "workdays", "daily" };
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                bool selected = modes[i] == salaryMode;
                buttons[i].FillColor = selected ? Theme.Green : Theme.CardSoft;
                buttons[i].TextColor = selected
                    ? (Theme.IsLight ? Color.White : Color.FromArgb(8, 20, 12))
                    : Theme.TextPrimary;
                buttons[i].BorderColor = selected ? Color.Transparent : Theme.Border;
                buttons[i].Invalidate();
            }
        }

        private void RegisterRotationShift(Control control)
        {
            if (control != null) rotateShiftTops[control] = control.Top;
        }

        private void ApplyRotateLayout(bool showB)
        {
            int delta = showB ? 0 : -Theme.S(88);
            foreach (KeyValuePair<Control, int> pair in rotateShiftTops)
            {
                pair.Key.Top = pair.Value + delta;
            }
            if (rotateHintLabel != null) rotateHintLabel.Visible = showB;
            if (lunchStartBCard != null) lunchStartBCard.Visible = showB;
            if (lunchEndBCard != null) lunchEndBCard.Visible = showB;

            int newHeight = Theme.S(showB ? 988 : 900);
            if (Visible)
            {
                Rectangle area = Screen.FromControl(this).WorkingArea;
                int newTop = Top;
                if (newTop + newHeight > area.Bottom) newTop = Math.Max(area.Top, area.Bottom - newHeight);
                ClientSize = new Size(Theme.S(470), newHeight);
                Top = newTop;
            }
            else
            {
                ClientSize = new Size(Theme.S(470), newHeight);
            }
            UpdateRegion();
        }

        private AccountRow AddRow(string name, string when)
        {
            AccountRow row = new AccountRow(name, when);
            row.DeleteRequested += delegate
            {
                rows.Remove(row);
                rowsHost.Controls.Remove(row);
                row.Dispose();
                RelayoutRows();
                errorLabel.Text = "";
            };
            rows.Add(row);
            rowsHost.Controls.Add(row);
            return row;
        }

        private void RelayoutRows()
        {
            if (layoutBusy) return;
            layoutBusy = true;
            try
            {
                rowsHost.SetContentHeight(RowsContentHeight());
                RepositionRows();
            }
            finally
            {
                layoutBusy = false;
            }
        }

        private int RowsContentHeight()
        {
            if (rows.Count == 0) return 0;
            return rows.Count * Theme.S(44) + (rows.Count - 1) * Theme.S(8);
        }

        private void RepositionRows()
        {
            int width = rowsHost.ClientSize.Width;
            if (RowsContentHeight() > rowsHost.ClientSize.Height) width -= Theme.S(12);
            width = Math.Max(Theme.S(240), width - 1);

            int y = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].SetBounds(0, y - rowsHost.ScrollY, width, Theme.S(44));
                y += Theme.S(44) + Theme.S(8);
            }
        }

        private Label MakeLabel(string text, Font font, Color color, int x, int y, int width, int height,
            ContentAlignment align)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = Theme.Bg;
            label.TextAlign = align;
            label.SetBounds(x, y, width, height);
            return label;
        }

        private void SaveAndClose()
        {
            TimeSpan start;
            TimeSpan end;
            if (!Config.TryParseTime(startCard.Value, out start))
            {
                ShowError("上班时间格式不正确，请使用 HH:mm，例如 09:30");
                return;
            }
            if (!Config.TryParseTime(endCard.Value, out end))
            {
                ShowError("下班时间格式不正确，请使用 HH:mm，例如 20:00");
                return;
            }
            if (start == end)
            {
                ShowError("上下班时间不能相同");
                return;
            }

            TimeSpan lunchStart = cfg.LunchStart;
            TimeSpan lunchEnd = cfg.LunchEnd;
            TimeSpan lunchStartB = cfg.LunchStartB;
            TimeSpan lunchEndB = cfg.LunchEndB;
            if (lunchToggle.Checked)
            {
                if (!Config.TryParseTime(lunchStartCard.Value, out lunchStart))
                {
                    ShowError("午休开始时间格式不正确，请使用 HH:mm，例如 12:00");
                    return;
                }
                if (!Config.TryParseTime(lunchEndCard.Value, out lunchEnd))
                {
                    ShowError("午休结束时间格式不正确，请使用 HH:mm，例如 13:00");
                    return;
                }
                if (lunchStart == lunchEnd)
                {
                    ShowError("午休开始和结束时间不能相同");
                    return;
                }
                if (!Config.TryParseTime(lunchStartBCard.Value, out lunchStartB))
                {
                    ShowError("午休开始 B 时间格式不正确，请使用 HH:mm，例如 11:40");
                    return;
                }
                if (!Config.TryParseTime(lunchEndBCard.Value, out lunchEndB))
                {
                    ShowError("午休结束 B 时间格式不正确，请使用 HH:mm，例如 13:00");
                    return;
                }
                if (lunchStartB == lunchEndB)
                {
                    ShowError("午休开始 B 和结束 B 时间不能相同");
                    return;
                }
            }

            List<Account> accounts = new List<Account>();
            for (int i = 0; i < rows.Count; i++)
            {
                AccountRow row = rows[i];
                string name = row.NameValue.Trim();
                string when = row.WhenValue.Trim();
                if (name.Length == 0 && when.Length == 0) continue;
                if (name.Length == 0)
                {
                    ShowError("第 " + (i + 1) + " 行倒计时缺少名称");
                    return;
                }
                DateTime expiry;
                if (!Config.TryParseWhen(when, out expiry))
                {
                    ShowError("第 " + (i + 1) + " 行倒计时的时间格式不正确，例如 2026-11-13 20:00");
                    return;
                }
                accounts.Add(new Account(name, expiry));
            }

            decimal salaryMonthly = cfg.SalaryMonthly;
            if (salaryToggle.Checked)
            {
                string salaryText = salaryField.Value.Trim()
                    .Replace(",", "").Replace("¥", "").Replace("￥", "");
                if (!decimal.TryParse(salaryText, NumberStyles.Number, CultureInfo.InvariantCulture, out salaryMonthly) ||
                    salaryMonthly <= 0m || salaryMonthly > 1000000000m)
                {
                    ShowError("请输入正确的月薪金额，例如 10000");
                    return;
                }
            }

            Config updated = new Config();
            updated.Start = start;
            updated.End = end;
            updated.LunchEnabled = lunchToggle.Checked;
            updated.LunchStart = lunchStart;
            updated.LunchEnd = lunchEnd;
            updated.LunchMonthlyRotate = rotateToggle.Checked;
            updated.LunchStartB = lunchStartB;
            updated.LunchEndB = lunchEndB;
            updated.AutoStart = autoToggle.Checked;
            updated.ThemeMode = themeMode;
            updated.Hotkey = hotkeyField.Value;
            updated.SalaryEnabled = salaryToggle.Checked;
            updated.SalaryMonthly = salaryMonthly;
            updated.SalaryByWorkday = salaryMode == "workdays";
            updated.HasPanelPosition = cfg.HasPanelPosition;
            updated.PanelX = cfg.PanelX;
            updated.PanelY = cfg.PanelY;
            updated.Accounts = accounts;
            updated.Save();
            Startup.Apply(updated.AutoStart);

            if (onSaved != null) onSaved(updated);
            Close();
        }

        private void ShowError(string message)
        {
            errorLabel.Text = message;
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

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Bg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (GraphicsPath path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Theme.S(14)))
            using (Pen pen = new Pen(Theme.Border))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawPath(pen, path);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) Native.DragWindow(this);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (hotkeyField != null && hotkeyField.IsCapturing) return;
                Close();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }
    }
}
