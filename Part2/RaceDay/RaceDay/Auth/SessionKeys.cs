namespace RaceDay.Auth
{
    /* The keys used to store values in the server-side session.
       Defined once here so a typo can never silently create a second key. */
    public static class SessionKeys
    {
        public const string UserId = "UserId";
        public const string Role = "Role";
    }
}
