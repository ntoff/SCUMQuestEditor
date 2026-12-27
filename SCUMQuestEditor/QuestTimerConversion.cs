using System;
using System.Globalization;
using System.Windows.Controls;

namespace SCUMQuestEditor
{
    /// <summary>
    /// Pure conversion helpers for the quest timer window
    /// (TimeLimitHours vs absolute UTC start/end timestamps).
    /// Shared by the main window and the quest wizard.
    /// </summary>
    public static class QuestTimerConversion
    {
        /// <summary>The format the game parser expects (verified against SCUMServer.exe: "%Y-%m-%dT%H:%M:%S").</summary>
        public const string UtcFormat = "yyyy-MM-dd'T'HH:mm:ss";

        /// <summary>Populates 00-23 / 00-59 time dropdowns once.</summary>
        public static void EnsureTimeCombos(ComboBox? hourCb, ComboBox? minuteCb)
        {
            if (hourCb == null || minuteCb == null) return;
            if (hourCb.Items.Count > 0) return;

            for (int h = 0; h < 24; h++) hourCb.Items.Add(h.ToString("00"));
            for (int m = 0; m < 60; m++) minuteCb.Items.Add(m.ToString("00"));
        }

        /// <summary>Combines a DatePicker date with hour/minute dropdowns into a local DateTime, or null if incomplete.</summary>
        public static DateTime? ReadLocalPickerTime(DateTime? date, ComboBox? hourCb, ComboBox? minuteCb)
        {
            if (date == null || hourCb?.SelectedItem == null || minuteCb?.SelectedItem == null) return null;
            if (!int.TryParse(hourCb.SelectedItem.ToString(), out int hour)) return null;
            if (!int.TryParse(minuteCb.SelectedItem.ToString(), out int minute)) return null;
            return date.Value.Date.AddHours(hour).AddMinutes(minute);
        }

        /// <summary>Converts a local DateTime to the game's UTC timestamp string.</summary>
        public static string ToQuestUtcString(DateTime local)
        {
            DateTime unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            DateTime utc = TimeZoneInfo.ConvertTimeToUtc(unspecified, TimeZoneInfo.Local);
            return utc.ToString(UtcFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>Parses a game UTC timestamp string back to local time for display, or null if absent/invalid.</summary>
        public static DateTime? FromQuestUtcString(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (!DateTime.TryParseExact(value, UtcFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime parsed))
                return null;
            return DateTime.SpecifyKind(parsed, DateTimeKind.Utc).ToLocalTime();
        }
    }
}
