using System.ComponentModel.DataAnnotations;

namespace RaceDay.Dtos
{
    /* Body for POST /api/sponsors. */
    public class SponsorRequest
    {
        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [EmailAddress, StringLength(200)]
        public string? Email { get; set; }

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(500)]
        public string? LogoUrl { get; set; }

        [StringLength(50)]
        public string? TaxNumber { get; set; }
    }

    public class SponsorResponse
    {
        public int SponsorId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? LogoUrl { get; set; }
        public string? TaxNumber { get; set; }
    }

    /* Body for POST /api/events/{eventId}/sponsors. */
    public class EventSponsorRequest
    {
        [Range(1, int.MaxValue)]
        public int SponsorId { get; set; }

        [Range(0, 9999999999.99)]
        public decimal? Amount { get; set; }

        [StringLength(300)]
        public string? GearProvided { get; set; }
    }

    public class EventSponsorResponse
    {
        public int EventSponsorshipId { get; set; }
        public int EventId { get; set; }
        public int SponsorId { get; set; }
        public string SponsorName { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
        public string? GearProvided { get; set; }
    }
}
