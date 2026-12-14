using System.ComponentModel.DataAnnotations;

namespace RaceDay.Web.Models
{
    public class ProfileForm
    {
        [Required, StringLength(150)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Phone number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Date of birth")]
        public DateOnly? DateOfBirth { get; set; }
    }

    public class EventForm
    {
        public int? EventId { get; set; }

        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required]
        [Display(Name = "Date and time")]
        public DateTime? EventDate { get; set; }

        [Required, StringLength(200)]
        public string Location { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 9999.99, ErrorMessage = "Distance must be between 0.01 and 9999.99 km.")]
        [Display(Name = "Distance (km)")]
        public decimal? DistanceKm { get; set; }

        [Required(ErrorMessage = "Please choose an event type.")]
        [Display(Name = "Event type")]
        public int? EventTypeId { get; set; }

        [Display(Name = "Banner image")]
        public IFormFile? Banner { get; set; }
    }

    public class CategoryForm : IValidatableObject
    {
        public int? CategoryId { get; set; }

        public int EventId { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, 120)]
        [Display(Name = "Minimum age")]
        public int? MinAge { get; set; }

        [Range(0, 120)]
        [Display(Name = "Maximum age")]
        public int? MaxAge { get; set; }

        [Range(0.01, 9999.99, ErrorMessage = "Distance must be between 0.01 and 9999.99 km.")]
        [Display(Name = "Distance (km)")]
        public decimal? DistanceKm { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (MinAge != null && MaxAge != null && MinAge > MaxAge)
            {
                yield return new ValidationResult("Minimum age cannot be higher than maximum age.", new[] { nameof(MinAge) });
            }
        }
    }
}
