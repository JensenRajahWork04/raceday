using System.ComponentModel.DataAnnotations;

namespace RaceDay.Web.Models
{
    public class LoginForm
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterForm
    {
        [Required, StringLength(150), Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Date of birth")]
        public DateOnly? DateOfBirth { get; set; }

        [Required, EmailAddress, StringLength(200)]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Phone number"), StringLength(20)]
        public string? PhoneNumber { get; set; }

        [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required, RegularExpression("^(Organiser|Participant)$", ErrorMessage = "Choose Organiser or Participant.")]
        public string Role { get; set; } = "Participant";
    }
}
