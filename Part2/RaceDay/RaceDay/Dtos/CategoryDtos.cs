using System.ComponentModel.DataAnnotations;

namespace RaceDay.Dtos
{
    /* Body for POST /api/events/{eventId}/categories and PUT /api/categories/{id}. */
    public class CategoryRequest
    {
        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, 120)]
        public int? MinAge { get; set; }

        [Range(0, 120)]
        public int? MaxAge { get; set; }

        [Range(0.01, 9999.99)]
        public decimal? DistanceKm { get; set; }
    }

    public class CategoryResponse
    {
        public int CategoryId { get; set; }
        public int EventId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int? MinAge { get; set; }
        public int? MaxAge { get; set; }
        public decimal? DistanceKm { get; set; }
    }
}
