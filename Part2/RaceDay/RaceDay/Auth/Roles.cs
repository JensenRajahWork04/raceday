namespace RaceDay.Auth
{
    /* The two roles in RaceDay. These exact strings are what gets stored in
       Users.Role (which has a CHECK constraint on them) and in the session. */
    public static class Roles
    {
        public const string Organiser = "Organiser";
        public const string Participant = "Participant";
    }
}
