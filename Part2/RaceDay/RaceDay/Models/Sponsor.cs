namespace RaceDay.Models
{
    public class Sponsor
    {
        public int SponsorId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? LogoUrl { get; set; }
        public string? TaxNumber { get; set; }

        public ICollection<EventSponsor> EventSponsors { get; set; } = new List<EventSponsor>();
    }
}
