namespace RaceDay.Models
{
    /* Associative entity: one sponsorship deal between one Event and one Sponsor,
       carrying the deal's own data (amount, gear provided).
       Resolves the many-to-many relationship between Events and Sponsors. */
    public class EventSponsor
    {
        public int EventSponsorshipId { get; set; }
        public int EventId { get; set; }
        public int SponsorId { get; set; }
        public decimal? Amount { get; set; }
        public string? GearProvided { get; set; }

        public Event Event { get; set; } = null!;
        public Sponsor Sponsor { get; set; } = null!;
    }
}
