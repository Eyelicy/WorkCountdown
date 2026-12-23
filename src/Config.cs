using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace WorkCountdown
{
    internal class Account
    {
        public string Name;
        public DateTime Expiry;

        public Account()
        {
            Name = "";
        }

        public Account(string name, DateTime expiry)
        {
            Name = name;
            Expiry = expiry;
        }
    }

    internal class Config
    {
        public TimeSpan Start;
        public TimeSpan End;
        public bool LunchEnabled;
        public TimeSpan LunchStart;
        public TimeSpan LunchEnd;
        public bool LunchMonthlyRotate;
        public TimeSpan LunchStartB;
        public TimeSpan LunchEndB;
        public bool AutoStart;
        public string ThemeMode;
        public string Hotkey;
        public bool SalaryEnabled;
        public decimal SalaryMonthly;
        public bool SalaryByWorkday;
        public bool HasPanelPosition;
        public int PanelX;
        public int PanelY;
        public List<Account> Accounts;

        public Config()
        {
            Start = new TimeSpan(9, 30, 0);
            End = new TimeSpan(20, 0, 0);
            LunchEnabled = false;
            LunchStart = new TimeSpan(12, 0, 0);
            LunchEnd = new TimeSpan(13, 0, 0);
            LunchMonthlyRotate = false;
            LunchStartB = new TimeSpan(12, 0, 0);
            LunchEndB = new TimeSpan(13, 0, 0);
            AutoStart = true;
            ThemeMode = "dark";
            Hotkey = "Ctrl+Shift+D";
            SalaryEnabled = false;
            SalaryMonthly = 0m;
            SalaryByWorkday = true;
            Accounts = new List<Account>();
        }

        public static string NormalizeTheme(string text)
        {
            if (text == null) return "dark";
            string value = text.Trim().ToLowerInvariant();
            if (value == "light" || value == "dark" || value == "system") return value;
            return "dark";
        }

        public static string DirPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WorkCountdown");
            }
        }

        public static string FilePath
        {
            get { return Path.Combine(DirPath, "config.ini"); }
        }

        public static Config CreateDefault()
        {
            Config c = new Config();
            c.Accounts.Add(new Account("1号Pro", DateTime.Today.AddDays(18).AddHours(20)));
            c.Accounts.Add(new Account("2号Pro", DateTime.Today.AddDays(1).AddHours(19)));
            return c;
        }

        public static Config Load()
        {
            try
            {
                Directory.CreateDirectory(DirPath);
                if (!File.Exists(FilePath))
                {
                    Config fresh = CreateDefault();
                    fresh.Save();
                    return fresh;
                }

                Config cfg = new Config();
                cfg.Accounts.Clear();
                bool hasPanelX = false;
                bool hasPanelY = false;
                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                string section = "";
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim().TrimStart('\uFEFF');
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        section = line.Substring(1, line.Length - 2).Trim().ToLowerInvariant();
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();

                    if (section == "settings")
                    {
                        string k = key.ToLowerInvariant();
                        if (k == "start")
                        {
                            TimeSpan t;
                            if (TryParseTime(value, out t)) cfg.Start = t;
                        }
                        else if (k == "end")
                        {
                            TimeSpan t;
                            if (TryParseTime(value, out t)) cfg.End = t;
                        }
                        else if (k == "autostart")
                        {
                            cfg.AutoStart = value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1";
                        }
                        else if (k == "lunch")
                        {
                            cfg.LunchEnabled = value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1";
                        }
                        else if (k == "lunch_start" || k == "lunchstart")
                        {
                            TimeSpan t;
                            if (TryParseTime(value, out t)) cfg.LunchStart = t;
                        }
                        else if (k == "lunch_end" || k == "lunchend")
                        {
                            TimeSpan t;
                            if (TryParseTime(value, out t)) cfg.LunchEnd = t;
                        }
                        else if (k == "lunch_rotate" || k == "lunchrotate")
                        {
                            cfg.LunchMonthlyRotate = value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1";
                        }
                        else if (k == "lunch_start_b" || k == "lunchstartb")
                        {
                            TimeSpan t;
                            if (TryParseTime(value, out t)) cfg.LunchStartB = t;
                        }
                        else if (k == "lunch_end_b" || k == "lunchendb")
                        {
                            TimeSpan t;
                            if (TryParseTime(value, out t)) cfg.LunchEndB = t;
                        }
                        else if (k == "theme" || k == "thememode")
                        {
                            cfg.ThemeMode = NormalizeTheme(value);
                        }
                        else if (k == "hotkey")
                        {
                            cfg.Hotkey = value;
                        }
                        else if (k == "salary_enabled" || k == "salaryenabled")
                        {
                            cfg.SalaryEnabled = value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1";
                        }
                        else if (k == "salary_monthly" || k == "salarymonthly")
                        {
                            decimal monthly;
                            if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out monthly) && monthly >= 0)
                            {
                                cfg.SalaryMonthly = monthly;
                            }
                        }
                        else if (k == "salary_mode" || k == "salarymode")
                        {
                            cfg.SalaryByWorkday = !value.Equals("daily", StringComparison.OrdinalIgnoreCase);
                        }
                        else if (k == "panel_x" || k == "panelx")
                        {
                            int x;
                            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out x))
                            {
                                cfg.PanelX = x;
                                hasPanelX = true;
                            }
                        }
                        else if (k == "panel_y" || k == "panely")
                        {
                            int y;
                            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
                            {
                                cfg.PanelY = y;
                                hasPanelY = true;
                            }
                        }
                    }
                    else if (section == "accounts")
                    {
                        DateTime when;
                        if (key.Length > 0 && TryParseWhen(value, out when))
                        {
                            cfg.Accounts.Add(new Account(key, when));
                        }
                    }
                }
                if (hasPanelX && hasPanelY) cfg.HasPanelPosition = true;
                return cfg;
            }
            catch
            {
                return CreateDefault();
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DirPath);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# 下班倒计时 配置文件");
                sb.AppendLine("# 也可以直接编辑本文件，保存后重启程序生效");
                sb.AppendLine();
                sb.AppendLine("[settings]");
                sb.AppendLine("# 上下班时间，24 小时制，支持跨天（例如 20:00 -> 06:00）");
                sb.AppendLine("start=" + FormatTime(Start));
                sb.AppendLine("end=" + FormatTime(End));
                sb.AppendLine();
                sb.AppendLine("# 午休时间：启用后不计入今日进度");
                sb.AppendLine("lunch=" + (LunchEnabled ? "true" : "false"));
                sb.AppendLine("lunch_start=" + FormatTime(LunchStart));
                sb.AppendLine("lunch_end=" + FormatTime(LunchEnd));
                sb.AppendLine("# 按月轮换午休：true 时偶数月使用 A，奇数月使用 B");
                sb.AppendLine("lunch_rotate=" + (LunchMonthlyRotate ? "true" : "false"));
                sb.AppendLine("lunch_start_b=" + FormatTime(LunchStartB));
                sb.AppendLine("lunch_end_b=" + FormatTime(LunchEndB));
                sb.AppendLine();
                sb.AppendLine("# 开机自动启动：true / false");
                sb.AppendLine("autostart=" + (AutoStart ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# 外观主题：system 跟随系统 / dark 深色 / light 浅色");
                sb.AppendLine("theme=" + NormalizeTheme(ThemeMode));
                sb.AppendLine();
                sb.AppendLine("# 显示 / 隐藏面板的全局快捷键，例如 Ctrl+Alt+D，留空表示禁用");
                sb.AppendLine("hotkey=" + (Hotkey == null ? "" : Hotkey.Trim()));
                sb.AppendLine();
                sb.AppendLine("# 薪资：是否展示已赚金额、月薪、计算方式（workdays 按工作日 / daily 按每日）");
                sb.AppendLine("salary_enabled=" + (SalaryEnabled ? "true" : "false"));
                sb.AppendLine("salary_monthly=" + SalaryMonthly.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("salary_mode=" + (SalaryByWorkday ? "workdays" : "daily"));
                sb.AppendLine();
                sb.AppendLine("# 面板位置（首次拖动面板后自动保存）");
                if (HasPanelPosition)
                {
                    sb.AppendLine("panel_x=" + PanelX.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("panel_y=" + PanelY.ToString(CultureInfo.InvariantCulture));
                }
                sb.AppendLine();
                sb.AppendLine("[accounts]");
                sb.AppendLine("# 自定义倒计时：名称=目标时间（yyyy-MM-dd HH:mm），可留空表示不显示");
                for (int i = 0; i < Accounts.Count; i++)
                {
                    Account a = Accounts[i];
                    sb.AppendLine(a.Name + "=" + a.Expiry.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                }
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static string FormatTime(TimeSpan t)
        {
            int h = (int)Math.Floor(t.TotalHours);
            if (h < 0) h = 0;
            if (h > 23) h = 23;
            return h.ToString("00") + ":" + t.Minutes.ToString("00");
        }

        public static bool TryParseTime(string text, out TimeSpan value)
        {
            value = TimeSpan.Zero;
            if (text == null) return false;
            text = text.Trim().Replace("：", ":").Replace(" ", "");
            string[] formats = { "hh\\:mm", "h\\:mm", "hh\\:mm\\:ss", "h\\:mm\\:ss" };
            TimeSpan ts;
            if (TimeSpan.TryParseExact(text, formats, CultureInfo.InvariantCulture, out ts))
            {
                if (ts >= TimeSpan.Zero && ts < TimeSpan.FromDays(1))
                {
                    value = ts;
                    return true;
                }
            }
            return false;
        }

        public static bool TryParseWhen(string text, out DateTime value)
        {
            value = DateTime.MinValue;
            if (string.IsNullOrEmpty(text)) return false;
            text = text.Trim();
            string[] formats =
            {
                "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd H:mm",
                "yyyy-M-d HH:mm", "yyyy-M-d H:mm",
                "yyyy/M/d HH:mm", "yyyy/M/d H:mm", "yyyy/M/d HH:mm:ss",
                "yyyy-MM-dd", "yyyy/M/d"
            };
            if (DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                return true;
            }
            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out value))
            {
                return true;
            }
            return false;
        }
    }
}
