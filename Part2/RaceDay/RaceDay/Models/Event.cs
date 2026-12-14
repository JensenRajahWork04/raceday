namespace RaceDay.Models
{
    public class Event
    {
        /* The SQL script spells this column EventID (capital ID); AppDbContext maps it. */
        public int EventId { get; set; }
        public int OrganiserId { get; set; }
        public int EventTypeId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public decimal DistanceKm { get; set; }
        public string? BannerImageUrl { get; set; }

        /* Navigation properties */
        public AppUser Organiser { get; set; } = null!;
        public EventType EventType { get; set; } = null!;
        public ICollection<Category> Categories { get; set; } = new List<Category>();
        public ICollection<Enrolment> Enrolments { get; set; } = new List<Enrolment>();
        public ICollection<EventSponsor> EventSponsors { get; set; } = new List<EventSponsor>();
    }
}
