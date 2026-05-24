// NumberFormatter.cs
// Human-readable money formatting.
// Internal representation: double (never float for money).

namespace OxDev
{
    public static class NumberFormatter
    {
        /// <summary>
        /// Formats a money value as a compact string with dollar sign.
        ///   < 1,000          → "$123"
        ///   < 1,000,000      → "$12.3K"
        ///   < 1,000,000,000  → "$12.3M"
        ///  >= 1,000,000,000  → "$1.2B"
        /// </summary>
        public static string FormatMoney(double value)
        {
            if (value < 0) return "$0";

            if (value < 1_000)
                return "$" + ((long)value).ToString();

            if (value < 1_000_000)
                return "$" + (value / 1_000.0).ToString("F1") + "K";

            if (value < 1_000_000_000)
                return "$" + (value / 1_000_000.0).ToString("F1") + "M";

            return "$" + (value / 1_000_000_000.0).ToString("F1") + "B";
        }

        /// <summary>
        /// Formats a raw number (no dollar sign) for display (e.g. lines, tickets).
        /// </summary>
        public static string FormatNumber(double value)
        {
            if (value < 1_000)
                return ((long)value).ToString();

            if (value < 1_000_000)
                return (value / 1_000.0).ToString("F1") + "K";

            if (value < 1_000_000_000)
                return (value / 1_000_000.0).ToString("F1") + "M";

            return (value / 1_000_000_000.0).ToString("F1") + "B";
        }

        /// <summary>
        /// Formats seconds into mm:ss display.
        /// </summary>
        public static string FormatTime(float seconds)
        {
            int total   = (int)seconds;
            int minutes = total / 60;
            int secs    = total % 60;
            return string.Format("{0:D2}:{1:D2}", minutes, secs);
        }
    }
}
