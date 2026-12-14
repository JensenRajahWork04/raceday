namespace RaceDay.Models
{
    /* One row of the Users table. Organisers and Participants share this table and
       are told apart by the Role column (see Roles). Named AppUser rather than User
       because ControllerBase already has a property called User. */
    public class AppUser
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public DateTime CreatedAt { get; set; }

        /* Navigation properties (the "many" sides of this user's relationships) */
        public ICollection<Event> OrganisedEvents { get; set; } = new List<Event>();
        public ICollection<Enrolment> Enrolments { get; set; } = new List<Enrolment>();
        public ICollection<Result> CapturedResults { get; set; } = new List<Result>();
    }
}
