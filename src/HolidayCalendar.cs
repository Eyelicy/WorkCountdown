using System;
using System.Collections.Generic;

namespace WorkCountdown
{
    /// <summary>
    /// 中国法定节假日与调休补班日历（依据国务院办公厅 2025-2027 年放假安排）。
    /// 未收录的年份按周一至周五计算。
    /// </summary>
    internal static class HolidayCalendar
    {
        private static readonly Dictionary<int, HashSet<DateTime>> OffDays =
            new Dictionary<int, HashSet<DateTime>>();
        private static readonly Dictionary<int, HashSet<DateTime>> MakeupWorkdays =
            new Dictionary<int, HashSet<DateTime>>();

        static HolidayCalendar()
        {
            HashSet<DateTime> off = new HashSet<DateTime>();
            HashSet<DateTime> work = new HashSet<DateTime>();

            // 2025 年
            off = new HashSet<DateTime>();
            work = new HashSet<DateTime>();
            AddRange(off, 2025, 1, 1, 2025, 1, 1);
            AddRange(off, 2025, 1, 28, 2025, 2, 4);
            AddRange(off, 2025, 4, 4, 2025, 4, 6);
            AddRange(off, 2025, 5, 1, 2025, 5, 5);
            AddRange(off, 2025, 5, 31, 2025, 6, 2);
            AddRange(off, 2025, 10, 1, 2025, 10, 8);
            AddDates(work, 2025, 1, 26, 2025, 2, 8, 2025, 4, 27, 2025, 9, 28, 2025, 10, 11);
            OffDays[2025] = off;
            MakeupWorkdays[2025] = work;

            // 2026 年
            off = new HashSet<DateTime>();
            work = new HashSet<DateTime>();
            AddRange(off, 2026, 1, 1, 2026, 1, 3);
            AddRange(off, 2026, 2, 15, 2026, 2, 23);
            AddRange(off, 2026, 4, 4, 2026, 4, 6);
            AddRange(off, 2026, 5, 1, 2026, 5, 5);
            AddRange(off, 2026, 6, 19, 2026, 6, 21);
            AddRange(off, 2026, 9, 25, 2026, 9, 27);
            AddRange(off, 2026, 10, 1, 2026, 10, 7);
            AddDates(work, 2026, 1, 4, 2026, 2, 14, 2026, 2, 28, 2026, 5, 9, 2026, 9, 20, 2026, 10, 10);
            OffDays[2026] = off;
            MakeupWorkdays[2026] = work;

            // 2027 年
            off = new HashSet<DateTime>();
            work = new HashSet<DateTime>();
            AddRange(off, 2027, 1, 1, 2027, 1, 3);
            AddRange(off, 2027, 2, 5, 2027, 2, 13);
            AddRange(off, 2027, 4, 3, 2027, 4, 5);
            AddRange(off, 2027, 5, 1, 2027, 5, 5);
            AddRange(off, 2027, 6, 9, 2027, 6, 9);
            AddRange(off, 2027, 9, 15, 2027, 9, 15);
            AddRange(off, 2027, 10, 1, 2027, 10, 7);
            AddDates(work, 2027, 1, 31, 2027, 2, 14, 2027, 5, 8, 2027, 9, 26, 2027, 10, 9);
            OffDays[2027] = off;
            MakeupWorkdays[2027] = work;
        }

        public static bool IsWorkday(DateTime date)
        {
            DateTime day = date.Date;
            HashSet<DateTime> work;
            if (MakeupWorkdays.TryGetValue(day.Year, out work) && work.Contains(day)) return true;
            HashSet<DateTime> off;
            if (OffDays.TryGetValue(day.Year, out off) && off.Contains(day)) return false;
            return day.DayOfWeek != DayOfWeek.Saturday && day.DayOfWeek != DayOfWeek.Sunday;
        }

        private static void AddRange(HashSet<DateTime> set, int y1, int m1, int d1, int y2, int m2, int d2)
        {
            DateTime end = new DateTime(y2, m2, d2);
            for (DateTime day = new DateTime(y1, m1, d1); day <= end; day = day.AddDays(1))
            {
                set.Add(day);
            }
        }

        private static void AddDates(HashSet<DateTime> set, params int[] values)
        {
            for (int i = 0; i + 2 < values.Length; i += 3)
            {
                set.Add(new DateTime(values[i], values[i + 1], values[i + 2]));
            }
        }
    }
}
