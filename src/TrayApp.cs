using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal class TrayApp : ApplicationContext
    {
        private const int HotkeyId = 0x4B1D;

        private Config cfg;
        private PanelForm panel;
        private NotifyIcon tray;
        private ContextMenuStrip menu;
        private Timer timer;
        private SettingsForm settings;
        private HotkeyForm hotkeyWindow;
        private Hotkey activeHotkey = new Hotkey();
        private string lastTip = "";
        private string lastIconText = "";
        private bool suppressMouseUp;

        private SpecMenuItem statusItem;
        private SpecMenuItem showItem;
        private List<SpecMenuItem> accountItems = new List<SpecMenuItem>();
        private SpecMenuItem autoItem;
        private int builtAccountCount = -1;

        public TrayApp(Config cfg, bool showPanel)
        {
            this.cfg = cfg;
            Theme.Apply(cfg.ThemeMode);
            Startup.Apply(cfg.AutoStart);
            try
            {
                Microsoft.Win32.SystemEvents.UserPreferenceChanged += SystemThemeChanged;
            }
            catch
            {
            }

            panel = new PanelForm(cfg);
            panel.SettingsRequested += delegate { ShowSettings(); };
            panel.ExitRequested += delegate { ExitApp(); };

            menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            menu.Font = Theme.Ui(9.5f, FontStyle.Regular);
            menu.Renderer = new FlatMenuRenderer();
            menu.Opening += delegate { RefreshMenuData(); };

            BuildMenuStructure();
            RefreshMenuData();

            tray = new NotifyIcon();
            tray.ContextMenuStrip = menu;
            tray.Icon = IconFactory.Create("0");
            tray.Text = "下班倒计时";
            tray.MouseUp += TrayMouseUp;
            tray.MouseDoubleClick += TrayMouseDoubleClick;
            tray.Visible = true;
            lastIconText = "0";

            hotkeyWindow = new HotkeyForm();
            hotkeyWindow.HotkeyPressed += delegate { TogglePanel(); };
            ApplyHotkey(false);

            timer = new Timer();
            timer.Interval = 500;
            timer.Tick += delegate { Tick(); };
            timer.Start();
            Tick();

            if (showPanel) panel.ShowNearTray();
        }

        private void Tick()
        {
            try
            {
                TickCore();
            }
            catch
            {
            }
        }

        private void TickCore()
        {
            DateTime now = DateTime.Now;
            WorkState state = WorkClock.Compute(cfg, now);
            panel.RefreshState(now, state);
            if (!menu.Visible) RefreshMenuData(now, state);

            string percent = WorkClock.Percent(state.Progress);
            string tip;
            if (state.OffWork)
            {
                tip = "已下班 · 今日 " + percent;
            }
            else if (state.NotStarted)
            {
                tip = "距上班 " + WorkClock.FormatCountdown(state.Remaining) + " · 今日 " + percent;
            }
            else
            {
                tip = "距下班 " + WorkClock.FormatCountdown(state.Remaining) + " · 今日 " + percent;
            }
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            if (tip != lastTip)
            {
                tray.Text = tip;
                lastTip = tip;
            }

            string iconText;
            if (state.OffWork)
            {
                iconText = "0";
            }
            else
            {
                int hours = (int)Math.Floor(state.Remaining.TotalHours);
                if (hours > 99) hours = 99;
                iconText = hours.ToString();
            }
            if (iconText != lastIconText)
            {
                Icon old = tray.Icon;
                tray.Icon = IconFactory.Create(iconText);
                lastIconText = iconText;
                if (old != null) old.Dispose();
            }
        }

        private static MenuSpec Simple(string text, bool bold)
        {
            MenuSpec spec = new MenuSpec();
            spec.Left = text;
            spec.Bold = bold;
            return spec;
        }

        private void BuildMenuStructure()
        {
            menu.SuspendLayout();
            while (menu.Items.Count > 0)
            {
                ToolStripItem item = menu.Items[0];
                menu.Items.RemoveAt(0);
                item.Dispose();
            }

            statusItem = new SpecMenuItem(new MenuSpec());
            statusItem.Enabled = false;
            menu.Items.Add(statusItem);

            accountItems.Clear();
            for (int i = 0; i < cfg.Accounts.Count; i++)
            {
                SpecMenuItem item = new SpecMenuItem(new MenuSpec());
                item.Enabled = false;
                menu.Items.Add(item);
                accountItems.Add(item);
            }

            menu.Items.Add(new ToolStripSeparator());

            showItem = new SpecMenuItem(Simple("显示面板", true));
            showItem.Click += delegate { TogglePanel(); };
            menu.Items.Add(showItem);

            SpecMenuItem settingsItem = new SpecMenuItem(Simple("设置上下班时间 / 自定义倒计时...", false));
            settingsItem.Click += delegate { ShowSettings(); };
            menu.Items.Add(settingsItem);

            autoItem = new SpecMenuItem(Simple("开机自动启动", false));
            autoItem.Click += delegate { ToggleAutoStart(); };
            menu.Items.Add(autoItem);

            SpecMenuItem dirItem = new SpecMenuItem(Simple("打开配置目录", false));
            dirItem.Click += delegate { OpenConfigDir(); };
            menu.Items.Add(dirItem);

            menu.Items.Add(new ToolStripSeparator());

            SpecMenuItem exitItem = new SpecMenuItem(Simple("退出", false));
            exitItem.Click += delegate { ExitApp(); };
            menu.Items.Add(exitItem);

            builtAccountCount = cfg.Accounts.Count;
            menu.ResumeLayout();

            int height = 4;
            for (int i = 0; i < menu.Items.Count; i++) height += menu.Items[i].Height;
            menu.AutoSize = false;
            menu.Size = new Size(Theme.S(304), height);
        }

        private void RefreshMenuData()
        {
            DateTime now = DateTime.Now;
            RefreshMenuData(now, WorkClock.Compute(cfg, now));
        }

        private void RefreshMenuData(DateTime now, WorkState state)
        {
            if (builtAccountCount != cfg.Accounts.Count) BuildMenuStructure();

            string title;
            if (state.OffWork) title = "已下班";
            else if (state.NotStarted) title = "距上班";
            else title = "距下班";

            MenuSpec status = new MenuSpec();
            status.Left = title;
            if (state.OffWork)
            {
                status.Right = new string[] { "今日 " + WorkClock.Percent(state.Progress) };
                status.RightColors = new Color[] { Theme.GreenDeep };
            }
            else
            {
                status.Right = new string[]
                {
                    WorkClock.FormatCountdown(state.Remaining),
                    "今日 " + WorkClock.Percent(state.Progress)
                };
                status.RightColors = new Color[] { Theme.GreenDeep, Theme.GreenDeep };
            }
            statusItem.SetSpec(status);

            for (int i = 0; i < accountItems.Count && i < cfg.Accounts.Count; i++)
            {
                Account account = cfg.Accounts[i];
                MenuSpec spec = new MenuSpec();
                spec.Left = account.Name;
                spec.Right = new string[] { WorkClock.FormatAccount(account.Expiry, now) };
                spec.RightColors = new Color[]
                {
                    account.Expiry <= now ? Theme.Danger : Theme.GreenDeep
                };
                accountItems[i].SetSpec(spec);
            }

            MenuSpec auto = new MenuSpec();
            auto.Left = "开机自动启动";
            auto.ShowCheck = cfg.AutoStart;
            autoItem.SetSpec(auto);

            MenuSpec show = new MenuSpec();
            show.Left = panel.Visible ? "隐藏面板" : "显示面板";
            show.Bold = true;
            if (!activeHotkey.IsEmpty)
            {
                show.Right = new string[] { activeHotkey.Display };
                show.RightColors = new Color[] { Color.FromArgb(128, 136, 146) };
            }
            showItem.SetSpec(show);
        }

        private void TogglePanel()
        {
            if (panel.Visible) panel.Hide();
            else panel.ShowNearTray();
        }

        private void ApplyHotkey(bool notify)
        {
            activeHotkey = new Hotkey();
            if (hotkeyWindow == null) return;
            Native.UnregisterHotKey(hotkeyWindow.Handle, HotkeyId);

            Hotkey hotkey = Hotkey.Parse(cfg.Hotkey);
            if (hotkey.IsEmpty) return;
            if (Native.RegisterHotKey(hotkeyWindow.Handle, HotkeyId,
                hotkey.Modifiers | Hotkey.NoRepeat, hotkey.Key))
            {
                activeHotkey = hotkey;
                return;
            }
            if (notify && tray != null)
            {
                tray.ShowBalloonTip(3000, "快捷键注册失败",
                    "无法注册 " + hotkey.Display + "，可能已被其他程序占用。",
                    ToolTipIcon.Warning);
            }
        }

        private void TrayMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            // 双击时第二次 MouseUp 会跟在 MouseDoubleClick 之后，吞掉它避免把刚打开的面板又切回隐藏
            if (suppressMouseUp)
            {
                suppressMouseUp = false;
                return;
            }
            if (panel.Visible) panel.Hide();
            else panel.ShowNearTray();
        }

        private void TrayMouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            suppressMouseUp = true;
            panel.ShowNearTray();
        }

        private void SystemThemeChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
        {
            if (cfg == null || cfg.ThemeMode != "system") return;
            Theme.Apply("system");
            if (panel != null)
            {
                panel.ApplyTheme();
                panel.SetConfig(cfg);
            }
        }

        private void ShowSettings()
        {
            if (settings != null && !settings.IsDisposed)
            {
                settings.Activate();
                return;
            }
            settings = new SettingsForm(cfg, delegate(Config updated)
            {
                cfg = updated;
                Theme.Apply(updated.ThemeMode);
                panel.ApplyTheme();
                panel.SetConfig(updated);
                ApplyHotkey(true);
                RefreshMenuData();
            });
            settings.FormClosed += delegate { settings = null; };
            settings.Show();
            settings.Activate();
        }

        private void ToggleAutoStart()
        {
            cfg.AutoStart = !cfg.AutoStart;
            cfg.Save();
            Startup.Apply(cfg.AutoStart);
            RefreshMenuData();
        }

        private void OpenConfigDir()
        {
            try
            {
                Directory.CreateDirectory(Config.DirPath);
                Process.Start("explorer.exe", "\"" + Config.DirPath + "\"");
            }
            catch
            {
            }
        }

        private void ExitApp()
        {
            if (timer != null) timer.Stop();
            if (hotkeyWindow != null)
            {
                Native.UnregisterHotKey(hotkeyWindow.Handle, HotkeyId);
                hotkeyWindow.Dispose();
                hotkeyWindow = null;
            }
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
                tray = null;
            }
            if (settings != null && !settings.IsDisposed) settings.Close();
            if (panel != null)
            {
                panel.ExitAllowed = true;
                panel.Close();
            }
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    Microsoft.Win32.SystemEvents.UserPreferenceChanged -= SystemThemeChanged;
                }
                catch
                {
                }
                if (timer != null) timer.Dispose();
                if (hotkeyWindow != null)
                {
                    Native.UnregisterHotKey(hotkeyWindow.Handle, HotkeyId);
                    hotkeyWindow.Dispose();
                }
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                }
                if (menu != null) menu.Dispose();
                if (panel != null) panel.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
