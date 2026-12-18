using System;

namespace EventManagementSystem.Services
{
    // Time source for the service layer
    // Stored timestamps use UTC; displayed times and event dates use Mauritius local time
    // Tests can create a subclass that overrides GetUtcNow to fix the time
    internal class Clock
    {
        // Mauritius is always UTC+4 (no daylight saving), so a fixed offset is used
        // instead of an operating-system time zone
        private static readonly TimeSpan MauritiusOffset = TimeSpan.FromHours(4);

        // Current time in UTC
        public virtual DateTime GetUtcNow()
        {
            return DateTime.UtcNow;
        }

        // Current date and time in Mauritius
        public DateTime GetMauritiusNow()
        {
            return ToMauritiusTime(GetUtcNow());
        }

        // Today's calendar date in Mauritius (time part is midnight)
        public DateTime GetMauritiusToday()
        {
            return GetMauritiusNow().Date;
        }

        // Convert a UTC time to Mauritius local time for display
        public DateTime ToMauritiusTime(DateTime utcTime)
        {
            // A local time would be converted wrongly, so it is rejected
            if (utcTime.Kind == DateTimeKind.Local)
            {
                throw new ArgumentException("A UTC time is required.", nameof(utcTime));
            }

            // Values read from SQL Server have no kind; stored timestamps are UTC
            DateTime mauritiusTime = utcTime.Add(MauritiusOffset);

            return DateTime.SpecifyKind(mauritiusTime, DateTimeKind.Unspecified);
        }
    }
}
