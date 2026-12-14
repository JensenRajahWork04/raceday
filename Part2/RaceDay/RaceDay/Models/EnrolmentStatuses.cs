namespace RaceDay.Models
{
    /* Allowed values for Enrolments.Status (matches the CHECK constraint in the SQL script). */
    public static class EnrolmentStatuses
    {
        public const string Pending = "Pending";
        public const string Confirmed = "Confirmed";
        public const string Cancelled = "Cancelled";

        public static bool IsValid(string? status)
        {
            return status == Pending || status == Confirmed || status == Cancelled;
        }
    }
}
