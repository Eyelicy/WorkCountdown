using System;

namespace WorkCountdown
{
    internal sealed class SalaryEarnings
    {
        public decimal Today;
        public decimal Month;
        public decimal DailyWage;
    }

    internal static class SalaryCalculator
    {
        public static SalaryEarnings Compute(Config cfg, DateTime now, WorkState state)
        {
            SalaryEarnings result = new SalaryEarnings();
            if (cfg == null || !cfg.SalaryEnabled || cfg.SalaryMonthly <= 0m) return result;

            decimal progress = (decimal)state.Progress;
            if (progress < 0m) progress = 0m;
            if (progress > 1m) progress = 1m;

            if (cfg.SalaryByWorkday)
            {
                int workdaysInMonth = CountWeekdays(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
                if (workdaysInMonth <= 0) return result;
                result.DailyWage = cfg.SalaryMonthly / workdaysInMonth;
                int weekdaysBefore = CountWeekdays(now.Year, now.Month, now.Day - 1);
                bool todayIsWorkday = now.DayOfWeek != DayOfWeek.Saturday && now.DayOfWeek != DayOfWeek.Sunday;
                if (todayIsWorkday)
                {
                    result.Today = result.DailyWage * progress;
                    result.Month = result.DailyWage * (weekdaysBefore + progress);
                }
                else
                {
                    result.Today = 0m;
                    result.Month = result.DailyWage * weekdaysBefore;
                }
            }
            else
            {
                int daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
                result.DailyWage = cfg.SalaryMonthly / daysInMonth;
                result.Today = result.DailyWage * progress;
                result.Month = result.DailyWage * ((now.Day - 1) + progress);
            }

            if (result.Month > cfg.SalaryMonthly) result.Month = cfg.SalaryMonthly;
            if (result.Today > result.DailyWage) result.Today = result.DailyWage;
            return result;
        }

        private static int CountWeekdays(int year, int month, int lastDay)
        {
            if (lastDay <= 0) return 0;
            int max = DateTime.DaysInMonth(year, month);
            if (lastDay > max) lastDay = max;
            int count = 0;
            for (int day = 1; day <= lastDay; day++)
            {
                DayOfWeek d = new DateTime(year, month, day).DayOfWeek;
                if (d != DayOfWeek.Saturday && d != DayOfWeek.Sunday) count++;
            }
            return count;
        }
    }
}
