namespace RaceDay.Web.Services
{
    /* Display helpers only: turn raw API values into text for the views. */
    public static class Format
    {
        public static string Time(int? seconds)
        {
            if (seconds == null)
            {
                return "-";
            }

            var t = TimeSpan.FromSeconds(seconds.Value);
            return t.TotalHours >= 1
                ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
                : $"{t.Minutes}:{t.Seconds:00}";
        }

        public static string Ordinal(int n)
        {
            var lastTwo = n % 100;
            if (lastTwo is >= 11 and <= 13)
            {
                return n + "th";
            }

            return (n % 10) switch
            {
                1 => n + "st",
                2 => n + "nd",
                3 => n + "rd",
                _ => n + "th"
            };
        }

        public static string Position(int? position, int? total)
        {
            if (position == null)
            {
                return "-";
            }

            return total == null ? Ordinal(position.Value) : $"{Ordinal(position.Value)} out of {total}";
        }

        public static string StatusClass(string? status)
        {
            return "status-" + (status ?? "pending").ToLowerInvariant();
        }

        /* Accepts h:mm:ss or mm:ss typed by the organiser and returns the total seconds. */
        public static bool TryParseDuration(string? text, out int seconds)
        {
            seconds = 0;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var parts = text.Trim().Split(':');
            if (parts.Length < 2 || parts.Length > 3)
            {
                return false;
            }

            var numbers = new int[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], out numbers[i]) || numbers[i] < 0)
                {
                    return false;
                }
            }

            var hours = parts.Length == 3 ? numbers[0] : 0;
            var minutes = numbers[parts.Length - 2];
            var secs = numbers[parts.Length - 1];
            if (minutes > 59 || secs > 59)
            {
                return false;
            }

            seconds = hours * 3600 + minutes * 60 + secs;
            return seconds > 0;
        }
    }
}
