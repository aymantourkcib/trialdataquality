using CIBDataQuality.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Application.Services
{
    public static class ScheduleCalculator
    {
        /// <summary>Next run time (UTC) strictly after <paramref name="afterUtc"/>, worked out in the schedule's local time zone.</summary>
        public static DateTime GetNextRunUtc(
            ScheduleFrequency frequency,
            DayOfWeek? dayOfWeek,
            int? dayOfMonth,
            TimeOnly runTime,
            DateTime afterUtc,
            TimeZoneInfo timeZone)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(afterUtc, DateTimeKind.Utc), timeZone);
            var time = runTime.ToTimeSpan();
            DateTime candidate;

            switch (frequency)
            {
                case ScheduleFrequency.Daily:
                    candidate = local.Date + time;
                    if (candidate <= local) candidate = candidate.AddDays(1);
                    break;

                case ScheduleFrequency.Weekly:
                    var target = dayOfWeek ?? throw new ArgumentException("Weekly schedules need a day of week.");
                    var daysAhead = ((int)target - (int)local.DayOfWeek + 7) % 7;
                    candidate = local.Date.AddDays(daysAhead) + time;
                    if (candidate <= local) candidate = candidate.AddDays(7);
                    break;

                case ScheduleFrequency.Monthly:
                    var day = dayOfMonth ?? throw new ArgumentException("Monthly schedules need a day of month.");
                    candidate = MonthlyCandidate(local.Year, local.Month, day, time);
                    if (candidate <= local)
                    {
                        var nextMonth = new DateTime(local.Year, local.Month, 1).AddMonths(1);
                        candidate = MonthlyCandidate(nextMonth.Year, nextMonth.Month, day, time);
                    }
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(frequency), frequency, null);
            }

            candidate = DateTime.SpecifyKind(candidate, DateTimeKind.Unspecified);

            // A clock time skipped by a daylight-saving change doesn't exist: move it one hour later.
            if (timeZone.IsInvalidTime(candidate)) candidate = candidate.AddHours(1);

            return TimeZoneInfo.ConvertTimeToUtc(candidate, timeZone);
        }

        /// <summary>Day 29-31 in a shorter month runs on that month's last day.</summary>
        private static DateTime MonthlyCandidate(int year, int month, int day, TimeSpan time) =>
            new DateTime(year, month, Math.Min(day, DateTime.DaysInMonth(year, month))) + time;
    }
}
