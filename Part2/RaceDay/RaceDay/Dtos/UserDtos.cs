using System.ComponentModel.DataAnnotations;

namespace RaceDay.Dtos
{
    /* A user's own profile. Never includes the password hash */
    public class UserProfileResponse
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /* Body for PUT /api/users/me */
    public class UpdateProfileRequest
    {
        [Required, StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        public DateOnly? DateOfBirth { get; set; }
    }

    /* Returned after a profile picture upload */
    public class ImageUrlResponse
    {
        public string Url { get; set; } = string.Empty;
    }
}
