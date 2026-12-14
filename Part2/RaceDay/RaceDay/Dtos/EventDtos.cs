using System.ComponentModel.DataAnnotations;

namespace RaceDay.Dtos
{
    public class EventTypeResponse
    {
        public int EventTypeId { get; set; }
        public string TypeName { get; set; } = string.Empty;
    }

    /* Body for POST /api/events and PUT /api/events/{id}. */
    public class EventRequest
    {
        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public DateTime EventDate { get; set; }

        [Required, StringLength(200)]
        public string Location { get; set; } = string.Empty;

        [Range(0.01, 9999.99)]
        public decimal DistanceKm { get; set; }

        [Range(1, int.MaxValue)]
        public int EventTypeId { get; set; }
    }

    public class EventResponse
    {
        public int EventId { get; set; }
        public int OrganiserId { get; set; }
        public string OrganiserName { get; set; } = string.Empty;
        public int EventTypeId { get; set; }
        public string EventTypeName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public decimal DistanceKm { get; set; }
        public string? BannerImageUrl { get; set; }
    }

    /* Full detail for GET /api/events/{id}: the event plus its categories. */
    public class EventDetailResponse : EventResponse
    {
        public List<CategoryResponse> Categories { get; set; } = new();
    }
}
