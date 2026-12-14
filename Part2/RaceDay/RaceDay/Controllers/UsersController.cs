using Microsoft.AspNetCore.Mvc;
using RaceDay.Auth;
using RaceDay.Data;
using RaceDay.Dtos;
using RaceDay.Models;
using RaceDay.Services;

namespace RaceDay.Controllers
{
    /* The logged-in user's own profile (both roles). */
    [ApiController]
    [Route("api/users/me")]
    [SessionAuthorize]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IImageStore _images;

        public UsersController(AppDbContext db, IImageStore images)
        {
            _db = db;
            _images = images;
        }

        /** <summary>Returns the logged-in user's own profile</summary> */
        [HttpGet]
        [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetMyProfile()
        {
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
            {
                return Unauthorized();
            }
            return Ok(ToProfile(user));
        }

        /** <summary>Updates the logged-in user's own profile fields</summary> */
        [HttpPut]
        [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request)
        {
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
            {
                return Unauthorized();
            }

            user.FullName = request.FullName;
            user.PhoneNumber = request.PhoneNumber;
            user.DateOfBirth = request.DateOfBirth;
            await _db.SaveChangesAsync();
            return Ok(ToProfile(user));
        }

        /** <summary>Uploads or replaces the profile picture (Azure Blob Storage is added in Part 3)</summary> */
        [HttpPost("profile-picture")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ImageUrlResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> UploadProfilePicture(IFormFile file)
        {
            int userId = HttpContext.Session.GetInt32(SessionKeys.UserId)!.Value;
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
            {
                return Unauthorized();
            }

            var (url, error) = await _images.SaveAsync(file, "profiles");
            if (error != null)
            {
                return BadRequest(new { message = error });
            }

            user.ProfilePictureUrl = url;
            await _db.SaveChangesAsync();
            return Ok(new ImageUrlResponse { Url = url! });
        }

        private static UserProfileResponse ToProfile(AppUser u) => new UserProfileResponse
        {
            UserId = u.UserId,
            FullName = u.FullName,
            DateOfBirth = u.DateOfBirth,
            Email = u.Email,
            Role = u.Role,
            PhoneNumber = u.PhoneNumber,
            ProfilePictureUrl = u.ProfilePictureUrl,
            CreatedAt = u.CreatedAt
        };
    }
}
