using System;

namespace WorkCountdown
{
    internal class WorkState
    {
        public DateTime Start;
        public DateTime End;
        public TimeSpan Remaining;
        public double Progress;
        public bool NotStarted;
        public bool OffWork;
        public bool HasLunch;
        public DateTime LunchStart;
        public DateTime LunchEnd;
    }

    internal static class WorkClock
    {
        public static WorkState Compute(Config cfg, DateTime now)
        {
            TimeSpan s = cfg.Start;
            TimeSpan e = cfg.End;

            DateTime start = now.Date + s;
            DateTime end = now.Date + e;
            if (end <= start) end = end.AddDays(1);

            // 跨天班次：当前时间可能落在“昨天上班、今天下班”的那一班里
            DateTime prevStart = start.AddDays(-1);
            DateTime prevEnd = end.AddDays(-1);
            if (now < start && now >= prevStart && now < prevEnd)
            {
                start = prevStart;
                end = prevEnd;
            }

            WorkState st = new WorkState();
            st.Start = start;
            st.End = end;

            DateTime lunchStart;
            DateTime lunchEnd;
            bool hasLunch = TryLunchWindow(cfg, start, end, out lunchStart, out lunchEnd);
            double lunchSeconds = hasLunch ? (lunchEnd - lunchStart).TotalSeconds : 0;

            st.HasLunch = hasLunch;
            st.LunchStart = lunchStart;
            st.LunchEnd = lunchEnd;

            if (now >= end)
            {
                st.OffWork = true;
                st.Progress = 1.0;
                st.Remaining = TimeSpan.Zero;
            }
            else if (now < start)
            {
                st.NotStarted = true;
                st.Progress = 0.0;
                st.Remaining = start - now;
            }
            else
            {
                st.Remaining = end - now;
                double total = (end - start).TotalSeconds - lunchSeconds;
                double elapsed = (now - start).TotalSeconds;
                if (hasLunch)
                {
                    DateTime upto = now < lunchStart ? now : (now > lunchEnd ? lunchEnd : now);
                    TimeSpan overlap = upto - lunchStart;
                    if (overlap > TimeSpan.Zero)
                    {
                        elapsed -= Math.Min(overlap.TotalSeconds, lunchSeconds);
                    }
                }
                if (elapsed < 0) elapsed = 0;
                st.Progress = total <= 0 ? 0 : elapsed / total;
                if (st.Progress < 0) st.Progress = 0;
                if (st.Progress > 1) st.Progress = 1;
            }
            return st;
        }

        private static bool TryLunchWindow(Config cfg, DateTime start, DateTime end,
            out DateTime lunchStart, out DateTime lunchEnd)
        {
            lunchStart = DateTime.MinValue;
            lunchEnd = DateTime.MinValue;
            if (!cfg.LunchEnabled) return false;

            // 按月轮换：偶数月使用 A 方案，奇数月使用 B 方案
            TimeSpan lunchStartTime = cfg.LunchStart;
            TimeSpan lunchEndTime = cfg.LunchEnd;
            if (cfg.LunchMonthlyRotate && (start.Month % 2 != 0))
            {
                lunchStartTime = cfg.LunchStartB;
                lunchEndTime = cfg.LunchEndB;
            }

            DateTime ls = start.Date + lunchStartTime;
            if (ls < start) ls = ls.AddDays(1);
            DateTime le = ls.Date + lunchEndTime;
            if (le <= ls) le = le.AddDays(1);

            if (ls < start || le > end || le <= ls) return false;
            lunchStart = ls;
            lunchEnd = le;
            return true;
        }

        public static string FormatCountdown(TimeSpan ts)
        {
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
            int h = (int)Math.Floor(ts.TotalHours);
            if (h > 99) h = 99;
            return h.ToString("00") + ":" + ts.Minutes.ToString("00") + ":" + ts.Seconds.ToString("00");
        }

        public static string Percent(double progress)
        {
            // 向下取整：未真正到下班时间之前不显示 100%
            int p = (int)Math.Floor(progress * 100);
            if (p < 0) p = 0;
            if (p > 100) p = 100;
            return p + "%";
        }

        public static string FormatAccount(DateTime expiry, DateTime now)
        {
            TimeSpan ts = expiry - now;
            if (ts.TotalSeconds <= 0) return "已结束";
            int days = (int)Math.Floor(ts.TotalDays);
            return days + "天" + ts.Hours.ToString("00") + "时" + ts.Minutes.ToString("00") + "分" + ts.Seconds.ToString("00") + "秒";
        }

        public static string DateLabel(DateTime now)
        {
            char[] week = { '日', '一', '二', '三', '四', '五', '六' };
            return now.Month + "月" + now.Day + "日 周" + week[(int)now.DayOfWeek];
        }
    }
}
